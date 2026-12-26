using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly ModelVisual3D wildlifeVisual = new();
    private readonly Dictionary<byte, WildVisual> wildActors = [];
    private readonly Model3D wisp = WispModel(false);
    private readonly Model3D glowingWisp = WispModel(true);
    private readonly Model3D hare = HareModel();
    private readonly Model3D fieldhen = FieldhenModel();
    private readonly Model3D cragwolf = CragwolfModel(windup: false);
    private readonly Model3D lungingWolf = CragwolfModel(windup: true);
    private readonly Model3D strikingWisp = WispStrike();
    private readonly TextBlock huntHud = new()
    {
        HorizontalAlignment = HorizontalAlignment.Right,
        VerticalAlignment = VerticalAlignment.Bottom,
        Margin = new Thickness(17, 0, 17, 130),
        Padding = new Thickness(8, 5, 8, 5),
        Background = Brush("#D017262B"),
        Foreground = Brush("#E8F3EF"),
        TextAlignment = TextAlignment.Right,
        IsHitTestVisible = false,
        Visibility = Visibility.Collapsed
    };
    private HuntStatus huntStatus;
    private static readonly MapLandmark BriarbackWaypoint =
        new("Briarback hunting grounds", HuntRules.MeadowBriarX, HuntRules.MeadowBriarZ, "#F9D69B");
    private static readonly TownGate HuntGate = TownGates.Order.ToArray().Single(gate => gate.Direction == "North");
    private static readonly MapLandmark HuntExitWaypoint =
        new("Hunt route · North Gate", HuntGate.X, HuntGate.Z - 4.0, "#F9D69B");
    private static readonly MapLandmark HuntReturnWaypoint =
        new("Return route · North Gate", HuntGate.X, HuntGate.Z + 4.0, "#F9D69B");

    private MapLandmark HuntRouteWaypoint(MapLandmark destination)
    {
        if (NearChaosInterior)
            return destination;
        if (destination == BriarbackWaypoint && huntStatus.Contract == HuntContractStage.Hunting &&
            TownLayout.InBlue(position.X, position.Z) && position.Z > HuntExitWaypoint.Z + 0.25)
            return HuntExitWaypoint;
        if (destination.Name == "Chuck · contract turn-in" && huntStatus.Contract == HuntContractStage.ReadyToTurnIn &&
            position.Z < HuntReturnWaypoint.Z - 0.25)
            return HuntReturnWaypoint;
        return destination;
    }

    private void ClearWildlife()
    {
        SetWildlife([]);
        huntStatus = default;
        huntHud.Visibility = Visibility.Collapsed;
    }

    private void PresentHunt(HuntStatus status)
    {
        var hotbarChanged = status.Feathers != huntStatus.Feathers || status.Petals != huntStatus.Petals;
        var refresh = status.MendScrolls != huntStatus.MendScrolls || status.KnowsMend != huntStatus.KnowsMend ||
            status.LightScrolls != huntStatus.LightScrolls || status.KnowsLight != huntStatus.KnowsLight ||
            status.ScreechScrolls != huntStatus.ScreechScrolls || status.KnowsScreech != huntStatus.KnowsScreech ||
            status.GateScrolls != huntStatus.GateScrolls || status.KnowsGate != huntStatus.KnowsGate;
        var priorContract = huntStatus.Contract;
        huntStatus = status;
        if (priorContract != status.Contract)
        {
            if (status.Contract == HuntContractStage.Hunting && starterGuideEnabled && markedDestination is null)
                markedDestination = BriarbackWaypoint;
            else if (status.Contract == HuntContractStage.ReadyToTurnIn && markedDestination == BriarbackWaypoint)
            {
                foreach (var vendor in OrderVendors.All)
                    if (vendor.Trade == OrderTrade.Equipment)
                        markedDestination = new MapLandmark("Chuck · contract turn-in", vendor.X, vendor.Z, "#F9D69B");
            }
            else if (status.Contract == HuntContractStage.Available && markedDestination?.Name == "Chuck · contract turn-in")
                markedDestination = null;
            RefreshWaypoint();
        }
        if (refresh || hotbarChanged)
            RefreshHotbar();
        if ((refresh || hotbarChanged) && travelMenu && spellbookPage)
            DrawSpellbook();
        if (refresh || hotbarChanged)
            RefreshOpenPack();
    }

    private void SetWildlife(CreaturePose[] creatures)
    {
        foreach (var pose in creatures)
        {
            if (!wildActors.TryGetValue(pose.Id, out var actor))
            {
                actor = new WildVisual(pose);
                wildActors.Add(pose.Id, actor);
                wildlifeVisual.Children.Add(actor.Visual);
            }
            actor.Present(pose);
        }

        foreach (var id in wildActors.Keys.Where(id => !creatures.Any(pose => pose.Id == id)).ToArray())
        {
            wildlifeVisual.Children.Remove(wildActors[id].Visual);
            wildActors.Remove(id);
        }
    }

    private bool ToolAimsAtCreature()
    {
        var pose = LocalPose();
        var origin = CombatAim.Eye(pose);
        var direction = CombatAim.Forward(pose);
        var eye = new Point3D(origin.X, origin.Y, origin.Z);
        var look = new Vector3D(direction.X, direction.Y, direction.Z);
        foreach (var actor in wildActors.Values)
        {
            var target = actor.State;
            if (target.Health == 0 || target.Mode is CreatureMode.Companion or CreatureMode.Following)
                continue;
            var center = new System.Numerics.Vector3(target.X, target.Y + HuntRules.AimHeight(target.Kind), target.Z);
            var along = CombatAim.HitSphere(origin, direction, center, CombatAim.WildlifeRadius(target.Kind, CombatAim.ToolRadius));
            if (along < CombatAim.ToolReach && GatheringSightClear(eye, look, along))
                return true;
        }
        return false;
    }

    private void UpdateHuntHud()
    {
        if (!networked)
            return;
        if (outdoors.Fishing != FishingPhase.None)
        {
            huntHud.Text = outdoors.Fishing == FishingPhase.Bite ? "Bite!  Right-click to reel in" : "Waiting for a bite";
            huntHud.Foreground = Brush(outdoors.Fishing == FishingPhase.Bite ? "#FFE5AA" : "#E8F3EF");
            huntHud.Visibility = Visibility.Visible;
            return;
        }
        huntHud.Foreground = Brush("#E8F3EF");
        var target = wildActors.Values
            .Select(actor => (actor.State, Distance: DistanceToCreature(actor.State)))
            .Where(pair => pair.Distance <= 11.0 && pair.State.Mode != CreatureMode.Dropped)
            .OrderBy(pair => pair.Distance).FirstOrDefault();
        var spell = huntStatus.KnowsMend ? $"Mend petals {huntStatus.Petals} • /spells" : "Firebolt • /cast or bind to a stick";
        var service = CanOfferBerries() ? "E  Offer berries" : ChaosPrompt() ??
            (bankStatus.AtBank ? "E  Open bank" : marketStatus.Kind == MarketKind.Hub ? "E  Browse market" : null) ??
            (!huntStatus.LootInReach && !TimberInReach && bankStatus.Purse is null ? RuinRelicPrompt() : null);
        var interaction = service ?? (huntStatus.LootInReach ? "E Loot creature" :
            target.State.Health == 0 ? spell :
            $"{CreatureName(target.State.Kind)}  {target.State.Health}/{HuntRules.MaxHealth(target.State.Kind)}" +
            (target.State.Mode == CreatureMode.Windup ? "  •  Windup" : "") + $"\n{spell}");
        var contract = huntStatus.Contract switch
        {
            HuntContractStage.Hunting => "Contract · Recover Briarback loot",
            HuntContractStage.ReadyToTurnIn => "Contract · Return to Chuck in Order",
            _ => null
        };
        var showInteraction = service is not null || huntStatus.LootInReach || target.State.Mode == CreatureMode.Windup;
        huntHud.Text = contract is null ? interaction : showInteraction ? $"{interaction}\n{contract}" : contract;
        huntHud.Visibility = showInteraction || contract is not null
            ? Visibility.Visible : Visibility.Collapsed;
    }

    private double DistanceToCreature(CreaturePose pose) =>
        (position - new Point3D(pose.X, pose.Y, pose.Z)).Length;

    private static string CreatureName(CreatureKind kind) => HuntRules.Name(kind);

    private void AnimateWildlife(double dt)
    {
        foreach (var animal in wildActors.Values)
        {
            var state = animal.State;
            Model3D model = state.Kind switch
            {
                CreatureKind.Briarback => state.Mode == CreatureMode.Windup ? chargingBeast : beast,
                CreatureKind.Emberwisp => state.Mode switch
                {
                    CreatureMode.Windup => glowingWisp, CreatureMode.Strike => strikingWisp, _ => wisp
                },
                CreatureKind.Fieldhen => fieldhen,
                CreatureKind.Cragwolf => state.Mode is CreatureMode.Windup or CreatureMode.Strike ? lungingWolf : cragwolf,
                _ => hare
            };
            animal.Update(dt, model);
        }
    }

    private static Model3D WispModel(bool bright)
    {
        var shapes = new Shapes();
        shapes.Form(0, 0.57, 0.01, 0.38, 0.98, 0.40, bright ? "#FFF0A7" : "#F4BB68", 8);
        shapes.Form(0, 0.34, 0, 0.23, 0.79, 0.21, "#BD604A", 6);
        foreach (var side in new[] { -1, 1 })
        {
            shapes.Form(side * 0.42, 0.68, -0.02, 0.26, bright ? 0.77 : 0.52, 0.25, "#CB6550", 6);
            shapes.Form(side * 0.15, 0.95, 0.36, 0.065, 0.12, 0.035, "#5C354E", 5);
        }
        shapes.Form(0, 1.40, -0.07, 0.12, bright ? 0.44 : 0.24, 0.13, "#FFD67D", 6);
        return shapes.Build();
    }

    private static Model3D WispStrike()
    {
        var forms = new Shapes();
        for (var i = 0; i < 4; i++)
            forms.Form(0, 1.0, 0.72 + i * 0.55, 0.20 - i * 0.033, 0.36 - i * 0.047, 0.47,
                i % 2 == 0 ? "#FFD580" : "#E57953", 6);
        var strike = new Model3DGroup { Children = { WispModel(true), forms.Build() } };
        strike.Freeze();
        return strike;
    }

    private static Model3D HareModel()
    {
        var shapes = new Shapes();
        shapes.Form(0, 0.10, -0.13, 0.27, 0.39, 0.37, "#9D7763", 8);
        shapes.Form(0, 0.24, 0.18, 0.20, 0.32, 0.23, "#AF8872", 7);
        shapes.Form(0, 0.10, -0.43, 0.13, 0.22, 0.16, "#CBB8A2", 6);
        foreach (var side in new[] { -1, 1 })
        {
            shapes.Form(side * 0.11, 0.46, 0.12, 0.075, 0.38, 0.072, "#A57E6C", 6);
            shapes.Form(side * 0.12, 0.50, 0.18, 0.039, 0.22, 0.027, "#D49788", 6);
            shapes.Form(side * 0.17, 0.35, 0.29, 0.057, 0.07, 0.043, "#3B343D", 5);
            shapes.Form(side * 0.16, 0, -0.03, 0.10, 0.17, 0.17, "#775D54", 6);
        }
        return shapes.Build();
    }

    private sealed class WildVisual
    {
        private readonly TranslateTransform3D offset;
        private readonly AxisAngleRotation3D turn = new(new Vector3D(0, 1, 0), 0);
        private readonly AxisAngleRotation3D tilt = new(new Vector3D(1, 0, 0), 0);
        private readonly AxisAngleRotation3D tumble = new(new Vector3D(0, 0, 1), 0);
        private readonly ModelVisual3D impact = new();
        private Point3D feet;
        private double time;
        private double recoil;
        private double fallRemaining;
        private const double FallDuration = 0.34;
        private readonly ScaleTransform3D bodyScale = new();
        private readonly Model3DGroup body = new();
        private LootPileVisual? loot;
        public CreaturePose State { get; private set; }
        public ModelVisual3D Visual { get; }
        internal bool Falling => State.Mode == CreatureMode.Dropped && fallRemaining > 0;
        internal bool ShowingLoot => loot is not null && body.Children.Count > 0 && ReferenceEquals(body.Children[0], loot.Model);

        public WildVisual(CreaturePose first)
        {
            State = first;
            feet = new Point3D(first.X, first.Y, first.Z);
            offset = new TranslateTransform3D(first.X, first.Y, first.Z);
            var transform = new Transform3DGroup();
            transform.Children.Add(new RotateTransform3D(tilt));
            transform.Children.Add(new RotateTransform3D(tumble));
            transform.Children.Add(new RotateTransform3D(turn));
            transform.Children.Add(offset);
            body.Transform = bodyScale;
            Visual = new ModelVisual3D { Transform = transform, Content = body };
            Visual.Children.Add(impact);
        }

        public void Present(CreaturePose pose)
        {
            if (pose.Mode == CreatureMode.Dropped && State.Mode != CreatureMode.Dropped)
            {
                loot = new LootPileVisual(pose, scatter: true);
                fallRemaining = State.Health > 0 ? FallDuration : 0;
            }
            else if (pose.Mode != CreatureMode.Dropped)
            {
                loot = null;
                fallRemaining = 0;
            }
            if (pose.Health < State.Health && State.Health > 0)
                recoil = 0.34;
            State = pose;
        }

        public void Update(double dt, Model3D mesh)
        {
            if (State.Mode == CreatureMode.Dropped)
            {
                fallRemaining = Math.Max(0, fallRemaining - dt);
                if (Falling)
                    PresentFall(mesh);
                else
                    PresentLoot(dt);
                return;
            }
            time += dt;
            var desired = new Point3D(State.X, State.Y, State.Z);
            var blend = 1 - Math.Exp(-13 * dt);
            feet += (desired - feet) * blend;
            var heading = State.Yaw * 180 / Math.PI;
            turn.Angle += Math.IEEERemainder(heading - turn.Angle, 360) * blend;
            var wisp = State.Kind == CreatureKind.Emberwisp;
            var leap = State.Kind == CreatureKind.MeadowHare ? 0.23 : 0.07;
            var hopping = State.Mode is CreatureMode.Moving or CreatureMode.Following ? Math.Abs(Math.Sin(time * 10)) * leap : 0.0;
            var vertical = wisp ? Math.Sin(time * 5) * 0.15 : hopping;
            tilt.Angle = State.Mode == CreatureMode.Windup ? -12 + Math.Sin(time * 20) * 4 :
                State.Mode == CreatureMode.Strike ? 12 : Math.Sin(time * 6) * 2;
            recoil = Math.Max(0, recoil - dt);
            var jolt = Math.Sin(recoil / 0.34 * Math.PI);
            tilt.Angle -= jolt * 23;
            tumble.Angle = jolt * ((State.Id & 1) == 0 ? -12 : 12);
            impact.Content = recoil > 0 ? impactShards : null;
            if (recoil > 0)
            {
                var spread = 1 + (0.34 - recoil) * 1.8;
                impact.Transform = new Transform3DGroup
                {
                    Children = { new ScaleTransform3D(spread, spread, spread),
                        new TranslateTransform3D(0, HuntRules.AimHeight(State.Kind) + 0.22, 0.12) }
                };
            }
            offset.OffsetX = feet.X;
            offset.OffsetY = feet.Y + vertical + jolt * 0.17;
            offset.OffsetZ = feet.Z;
            PresentCreature(mesh);
        }

        private void PresentCreature(Model3D mesh)
        {
            if (body.Children.Count == 0 || body.Children[0] != mesh)
            {
                body.Children.Clear();
                body.Children.Add(mesh);
            }
            const double size = HuntRules.CreatureScale;
            if (bodyScale.ScaleX != size)
                bodyScale.ScaleX = bodyScale.ScaleY = bodyScale.ScaleZ = size;
        }

        private void PresentFall(Model3D mesh)
        {
            PresentCreature(mesh);
            var progress = 1 - fallRemaining / FallDuration;
            var fall = progress * progress * (3 - 2 * progress);
            var side = (State.Id & 1) == 0 ? -1 : 1;
            var orbit = State.Yaw;
            var drift = fall * 0.20 * side;
            offset.OffsetX = State.X + Math.Cos(orbit) * drift;
            offset.OffsetY = State.Y + Math.Sin(progress * Math.PI) * 0.13;
            offset.OffsetZ = State.Z - Math.Sin(orbit) * drift;
            tilt.Angle = -17 * Math.Sin(progress * Math.PI);
            tumble.Angle = side * 84 * fall;
            turn.Angle = orbit * 180 / Math.PI;
            impact.Content = progress < 0.44 ? impactShards : null;
            if (impact.Content is not null)
                impact.Transform = new TranslateTransform3D(0, HuntRules.AimHeight(State.Kind), 0);
        }

        private void PresentLoot(double dt)
        {
            loot ??= new LootPileVisual(State, scatter: false);
            if (body.Children.Count == 0 || !ReferenceEquals(body.Children[0], loot.Model))
            {
                body.Children.Clear();
                body.Children.Add(loot.Model);
            }
            feet = new Point3D(State.X, State.Y, State.Z);
            offset.OffsetX = feet.X;
            offset.OffsetY = feet.Y;
            offset.OffsetZ = feet.Z;
            tilt.Angle = tumble.Angle = turn.Angle = 0;
            bodyScale.ScaleX = bodyScale.ScaleY = bodyScale.ScaleZ = 1;
            impact.Content = null;
            recoil = 0;
            loot.Update(dt);
        }
    }

    private static readonly Model3D impactShards = ImpactShards();

    private static Model3D ImpactShards()
    {
        var forms = new Shapes();
        for (var index = 0; index < 6; index++)
        {
            var angle = index * Math.Tau / 6;
            forms.Form(Math.Cos(angle) * 0.40, 0.11 + 0.18 * Math.Sin(angle * 2), Math.Sin(angle) * 0.37,
                0.053, 0.13, 0.05, index % 2 == 0 ? "#FFF2C1" : "#F9A568", 4);
        }
        return forms.Build();
    }

    private CreaturePose captureCreature;
    private bool captureHuntLooted;

    private void CaptureWildlifeFrame(int frame)
    {
        if (frame < 6)
        {
            View(frame / 8.0);
            return;
        }
        if (frame == 6)
        {
            networked = true;
            StartPlay(false);
            EnterNetwork(ReadFromCapture(BuildAction.Read, default));
            CraftCaptureWoodenSword();
            QueueCombat(CombatIntent.CraftTimberBlocks);
            ExchangeCaptureAction(CombatNotice.Crafted);
            QueueCombat(CombatIntent.CraftWoodenPick);
            ExchangeCaptureAction(CombatNotice.Crafted);
            AssignSlot(1, Item.WoodenPick);
            SetHotbarSlot(1);
            for (var step = 0; step < 4; step++)
            {
                SetGatherCamera(4, step, 0, 3, -8.5, 16.75);
                ExchangeCaptureAction();
            }
            MineCaptureStone();
            QueueCombat(CombatIntent.CraftStoneSword);
            ExchangeCaptureAction(CombatNotice.Crafted);
            AssignSlot(2, Item.Sword);
            SetHotbarSlot(2);
            starterGuideEnabled = false;
            Thread.Sleep(2600);

            var x = HuntRules.MeadowBriarX;
            var z = HuntRules.MeadowBriarZ + 2.45;
            position = new Point3D(x, GroundAt(x, z), z);
            yaw = Math.PI;
            pitch = -0.20;
        }

        if (frame > 6 && !captureHuntLooted)
        {
            var x = position.X + Math.Clamp(captureCreature.X - position.X, -0.75, 0.75);
            var standOff = captureCreature.Health == 0 ? 1.25 : 1.9;
            var z = position.Z + Math.Clamp(captureCreature.Z + standOff - position.Z, -0.75, 0.75);
            TryWalk(x, z);
            position.Y = GroundAt(position.X, position.Z);
            CaptureAim(captureCreature);
        }

        if (frame is >= 13 and < 58 && (frame - 13) % 6 == 0 && captureCreature.Health > 0)
        {
            Thread.Sleep(465);
            QueueCombat(CombatIntent.Sword, SelectedTool.ToString());
        }

        if (frame == 60)
        {
            if (captureCreature.Mode != CreatureMode.Dropped)
                throw new InvalidOperationException("The fresh character did not defeat the Briarback with a crafted sword.");
            QueueCombat(CombatIntent.LootCreature);
        }
        if (frame == 67)
        {
            ToggleInventory();
            OpenSkills();
        }
        if (frame == 71)
        {
            HandleEscape();
            HandleCommand("/cast Firebolt");
        }
        if (frame == 76)
            Thread.Sleep(445);

        var update = ExchangeCaptureAction();
        if (!captureHuntLooted)
            captureCreature = update.Creatures.FirstOrDefault(creature => creature.Id == 0);
        if (frame == 60)
        {
            if (update.Combat.Notice != CombatNotice.LootedCreature || update.Combat.Bank.CarriedGold != 8 ||
                update.Combat.Embers != 2 || update.Combat.Swordsmanship == 0 || update.Combat.Survival.RawMeat != 2)
                throw new InvalidOperationException($"First loot was {update.Combat.Notice}, at {position}; " +
                    $"the drop was at {captureCreature.X}, {captureCreature.Y}, {captureCreature.Z}.");
            captureHuntLooted = true;
        }
        if (frame == 76 && (update.Combat.Embers != 1 || update.Combat.Magery != 1))
            throw new InvalidOperationException("The first Firebolt did not consume an earned ember and train Magery.");

        if (frame == 77)
        {
            Thread.Sleep(2600);
            position = new Point3D(-0.5, GroundAt(-0.5, 16.9), 16.9);
            yaw = Math.PI * 0.5;
            pitch = -0.25;
            QueueCombat(CombatIntent.CraftTimberBlocks);
            ExchangeCaptureAction(CombatNotice.Crafted);
            QueueCombat(CombatIntent.CraftSticks);
            ExchangeCaptureAction(CombatNotice.Crafted);
            AssignSlot(3, Item.Stick);
            SetHotbarSlot(3);
            HandleCommand("/bind teleport");
            if (quickSlots[3].Spell != "Teleport" || !TryUseHeldItem(System.Windows.Input.MouseButton.Right))
                throw new InvalidOperationException("The earned Teleport was not invoked from the bound stick.");
            update = ExchangeCaptureAction(CombatNotice.Teleported);
            if (update.Combat.Hunt.Feathers != 0)
                throw new InvalidOperationException("Bound Teleport did not consume the feather earned from the hunt.");
        }

        SetWildlife(update.Creatures);
        AnimateCombatFeedback(0.125);
        animationTime += 0.125;
        AnimateWildlife(0.125);
        DrawSparring(0.125);
        ViewPlayer();
    }

    private void CaptureAim(CreaturePose pose)
    {
        var aimHeight = pose.Mode == CreatureMode.Dropped ? 0.08 : HuntRules.AimHeight(pose.Kind);
        var delta = new Point3D(pose.X, pose.Y + aimHeight, pose.Z) - CombatEye();
        yaw = Math.Atan2(delta.X, delta.Z);
        pitch = Math.Atan2(delta.Y, Math.Sqrt(delta.X * delta.X + delta.Z * delta.Z));
    }
}
