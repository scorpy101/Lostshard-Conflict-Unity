using System.IO;

using System.Net.Sockets;

using System.Windows.Media.Media3D;

using Lostshard.Protocol;



namespace Lostshard.Preview;



internal sealed partial class Preview

{

    private Guid localPlayerId = Guid.NewGuid();

    private readonly Guid capturePlayerId = Guid.NewGuid();

    private readonly Dictionary<Guid, RemoteCharacter> remoteCharacters = [];

    private bool sendingPresence;
    private PresenceChannel? presenceChannel;
    private CancellationTokenSource? presenceLifetime;

    private long nextPresence;

    private int localOutfitCode;



    private PlayerPose LocalPose()

    {

        byte flags = 0;

        if (gait > 0.10)

            flags |= PlayerPose.Walking;

        if (gait > 1.08)

            flags |= PlayerPose.Sprinting;

        if (swimming)
            flags |= PlayerPose.Swimming;
        else if (!grounded)
            flags |= PlayerPose.Airborne;

        if (crouching)

            flags |= PlayerPose.Crouching;



        var held = HeldAppearance();
        var extended = held > EquipmentLook.Campfire;
        return new PlayerPose(localPlayerId, (float)position.X, (float)position.Y, (float)position.Z,

            (float)Math.IEEERemainder(yaw, 2 * Math.PI), flags, localOutfitCode, (float)pitch,
            (byte)((extended ? 0 : (byte)held) | strikeSequence << 4), Gear: extended ? held : EquipmentLook.Empty);

    }



    private void PollPresence()

    {

        if (networked && !sendingPresence && Environment.TickCount64 >= nextPresence)

            _ = PublishPresence();

    }



    private async Task PublishPresence()

    {

        var epoch = networkEpoch;

        sendingPresence = true;

        try

        {

            var intent = pendingCombatIntent;

            pendingCombatIntent = CombatIntent.None;

            var text = pendingCombatText;

            pendingCombatText = "";

            var token = (presenceLifetime ??= new CancellationTokenSource()).Token;
            if (presenceChannel is null)
            {
                var opened = await PresenceWire.OpenChannelAsync(sessionServer, token);
                if (epoch != networkEpoch || token.IsCancellationRequested)
                {
                    opened.Dispose();
                    return;
                }
                presenceChannel = opened;
            }
            var update = await presenceChannel.ExchangeAsync(LocalPose(), intent,
                intent == CombatIntent.None ? clanAlias : text, token);

            if (epoch == networkEpoch)

            {

                SetRemotePlayers(update.Players);

                SetWildlife(update.Creatures);
                skyPhase = update.SkyPhase;
                PresentTrees(update.Trees);
                PresentLootPiles(update.LootPiles);

                PresentSparring(update.Combat);

            }

        }

        catch (Exception error) when (error is IOException or SocketException or OperationCanceledException or ObjectDisposedException)

        {

            if (epoch == networkEpoch)

            {

                ClosePresenceChannel();
                SetRemotePlayers([]);

                SetWildlife([]);
                PresentLootPiles([]);

            }

        }

        finally

        {

            if (epoch == networkEpoch)

            {

                nextPresence = pendingCombatIntent == CombatIntent.None ? Environment.TickCount64 + 125 : 0;

                sendingPresence = false;

            }

        }

    }



    private void SetRemotePlayers(PlayerPose[] actors)

    {

        var active = new HashSet<Guid>();

        foreach (var pose in actors)

        {

            if (!pose.IsValid || pose.Id == PlayerIdentity.PublicId(localPlayerId))

                continue;

            active.Add(pose.Id);

            if (!remoteCharacters.TryGetValue(pose.Id, out var remote) || remote.Species != OutfitSpecies(pose.Outfit))

            {

                if (remote is not null)

                    viewport.Children.Remove(remote.Visual);

                var variant = OutfitSpecies(pose.Outfit);
                remote = new RemoteCharacter(Character(variant, detail: 18,
                    speciesParticles: variant == AdventurerSpecies.FlameSkull), pose);

                remoteCharacters[pose.Id] = remote;

                viewport.Children.Add(remote.Visual);

            }

            remote.SetTarget(pose, ModelForEquipment(pose.Held));

        }



        foreach (var id in remoteCharacters.Keys.Where(id => !active.Contains(id)).ToArray())

        {

            viewport.Children.Remove(remoteCharacters[id].Visual);

            remoteCharacters.Remove(id);

        }

    }



    private void ClosePresenceChannel()
    {
        presenceLifetime?.Cancel();
        presenceLifetime?.Dispose();
        presenceLifetime = null;
        presenceChannel?.Dispose();
        presenceChannel = null;
    }

    private void ClearRemotePlayers()

    {
        ClosePresenceChannel();

        SetRemotePlayers([]);

        nextPresence = 0;

        sendingPresence = false;

    }



    private void AnimateRemotePlayers(double seconds)

    {

        foreach (var remote in remoteCharacters.Values)

            remote.Update(seconds);

    }



    private void CaptureRemotePlayer(int frame)

    {

        var x = 1.6 - (frame - 59) * 0.062;

        var z = 5.2 + (frame - 59) * 0.096;

        var target = new PlayerPose(capturePlayerId, (float)x, (float)GroundAt(x, z), (float)z,

            -0.6f, PlayerPose.Walking, 711);

        var actors = Task.Run(async () =>

        {

            await PresenceWire.ExchangeAsync(target);

            return await PresenceWire.ExchangeAsync(LocalPose());

        }).GetAwaiter().GetResult();

        if (!actors.Players.Any(pose => pose.Id == PlayerIdentity.PublicId(capturePlayerId)))

            throw new InvalidOperationException("The local server did not publish the second avatar.");

        SetRemotePlayers(actors.Players);

        AnimateRemotePlayers(0.125);

    }



    private sealed class RemoteCharacter

    {

        private readonly CharacterRig rig;
        private readonly ModelVisual3D lightAura = new();
        private readonly ModelVisual3D screech = new();
        private double screechStarted;

        private readonly ScaleTransform3D scale = new(PlayerPose.AvatarScale, PlayerPose.AvatarScale, PlayerPose.AvatarScale);

        private readonly AxisAngleRotation3D rotation = new(new Vector3D(0, 1, 0), 0);
        private readonly AxisAngleRotation3D fall = new(new Vector3D(0, 0, 1), 0);

        private readonly TranslateTransform3D translation;

        private double elapsed;

        private double phase;
        private double gait;
        private Vector3D travel = new(0, 0, 1);
        private double swingTime;
        private double hurtTime;
        private double fallTime;
        private const double FallTime = 0.46;



        public AdventurerSpecies Species { get; }

        public ModelVisual3D Visual { get; }

        internal PlayerPose Target { get; private set; }
        internal bool Reacting => hurtTime > 0;
        internal bool Falling => Target.Down && fallTime > 0;



        public RemoteCharacter(CharacterRig rig, PlayerPose pose)

        {

            this.rig = rig;

            Target = pose;

            Species = OutfitSpecies(pose.Outfit);

            translation = new TranslateTransform3D(pose.X, pose.Y, pose.Z);

            rotation.Angle = pose.Yaw * 180 / Math.PI;

            var transform = new Transform3DGroup();

            transform.Children.Add(scale);
            transform.Children.Add(new RotateTransform3D(fall));

            transform.Children.Add(new RotateTransform3D(rotation));

            transform.Children.Add(translation);

            Visual = new ModelVisual3D { Content = pose.Down ? null : rig.Model, Transform = transform };
            Visual.Children.Add(lightAura);
            Visual.Children.Add(screech);

        }



        public void SetTarget(PlayerPose pose, Model3D? held)
        {
            if (pose.ImpactSequence != Target.ImpactSequence)
                hurtTime = HurtDuration;
            if (pose.Down && !Target.Down)
            {
                fallTime = FallTime;
                swingTime = 0;
            }
            if (pose.Down)
                pose = pose with { X = Target.X, Y = Target.Y, Z = Target.Z, Yaw = Target.Yaw };
            else if (Target.Down)
            {
                fallTime = hurtTime = 0;
                fall.Angle = 0;
                translation.OffsetX = pose.X;
                translation.OffsetY = pose.Y;
                translation.OffsetZ = pose.Z;
                Visual.Content = rig.Model;
            }
            if (pose.Strike != Target.Strike)
                swingTime = 0.46;
            if ((pose.Flags & PlayerPose.Screeching) != 0 && (Target.Flags & PlayerPose.Screeching) == 0)
                screechStarted = elapsed;
            Target = pose;
            rig.Hold(held);
        }

        public void Update(double seconds)

        {
            if (Target.Down)
            {
                fallTime = Math.Max(0, fallTime - seconds);
                var progress = 1 - fallTime / FallTime;
                fall.Angle = 84 * progress * progress * (3 - 2 * progress);
                lightAura.Content = screech.Content = null;
                if (fallTime == 0)
                    Visual.Content = null;
                return;
            }

            var blend = 1 - Math.Exp(-12 * seconds);

            var dx = (Target.X - translation.OffsetX) * blend;

            var dz = (Target.Z - translation.OffsetZ) * blend;

            translation.OffsetX += dx;

            translation.OffsetY += (Target.Y - translation.OffsetY) * blend;

            translation.OffsetZ += dz;

            rotation.Angle += Math.IEEERemainder(Target.Yaw * 180 / Math.PI - rotation.Angle, 360) * blend;

            var crouched = (Target.Flags & PlayerPose.Crouching) != 0;
            scale.ScaleY = crouched ? PlayerPose.CrouchingAvatarScale : PlayerPose.AvatarScale;



            elapsed += seconds;

            var travelled = Math.Sqrt(dx * dx + dz * dz);
            var targetGait = Math.Clamp(travelled / (Math.Max(0.001, seconds) * 3.7), 0, 1.6);
            gait += (targetGait - gait) * (1 - Math.Exp(-12 * seconds));
            phase += travelled * CharacterRig.StrideRate(crouched);
            if (travelled > 0.001)
            {
                var yaw = rotation.Angle * Math.PI / 180;
                travel = new Vector3D((dx * Math.Cos(yaw) - dz * Math.Sin(yaw)) / travelled, 0,
                    (dx * Math.Sin(yaw) + dz * Math.Cos(yaw)) / travelled);
            }

            lightAura.Content = Target.HasLight ? spiritLightModel : null;
            if (Target.HasLight)
                lightAura.Transform = Located(SpiritLightOffset(elapsed), elapsed * 90);
            AnimateScreechPulse(screech, (Target.Flags & PlayerPose.Screeching) != 0, elapsed - screechStarted, new Point3D());
            swingTime = Math.Max(0, swingTime - seconds);
            hurtTime = Math.Max(0, hurtTime - seconds);
            var sword = IsSword(Target.Held);
            StrikePose? strike = swingTime > 0 && (sword || Target.Held == EquipmentLook.Empty)
                ? StrikePose.Sample(1 - swingTime / MeleeSwingDuration, sword) : null;
            rig.Pose(elapsed, gait, (Target.Flags & PlayerPose.Airborne) != 0, phase,
                Math.Sin(swingTime / MeleeSwingDuration * Math.PI) * (Target.Held == EquipmentLook.Bow ? 0.13 : 1),
                (Target.Flags & PlayerPose.Swimming) != 0,
                strike,
                travel, crouched, hurt: Flinch(hurtTime));

        }

    }

}
