using System.IO;
using System.Text.Json;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureOutdoor(string directory)
    {
        var fixture = Path.Combine(Path.GetTempPath(), "lostshard-outdoor-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(fixture);
        var save = Path.Combine(fixture, "world.json");
        File.WriteAllText(save, JsonSerializer.Serialize(new
        {
            Blocks = Array.Empty<WorldBlock>(), Plots = Array.Empty<LandPlot>(),
            Travel = new[]
            {
                new
                {
                    Player = PlayerIdentity.PublicId(localPlayerId), Marks = new TravelPoint?[3], RuneDust = 0,
                    BankGold = 0, Feathers = 1,
                    Survival = new { Branches = 10, TimberBlocks = 8, Berries = 2, Stone = 4 }
                }
            }
        }));
        try
        {
            using var host = new IsolatedPlaytestHost(save);
            sessionServer = host.Target;
            networked = captureServer = true;
            StartPlay(false);
            EnterNetwork(ReadFromCapture(BuildAction.Read, default));

            var briar = new Point3D(HuntRules.MeadowBriarX, GroundAt(HuntRules.MeadowBriarX, HuntRules.MeadowBriarZ),
                HuntRules.MeadowBriarZ);
            position = GroundPoint(briar.X, briar.Z + 5.1);
            LookAt(briar + new Vector3D(0, HuntRules.AimHeight(CreatureKind.Briarback), 0));
            ExchangeCaptureAction();
            Action(CombatIntent.CraftBow, CombatNotice.Crafted);
            Action(CombatIntent.CraftFishingRod, CombatNotice.Crafted);
            if (Action(CombatIntent.CraftArrows, CombatNotice.Crafted).Combat.Survival.Arrows != 4)
                throw new InvalidOperationException("Arrow crafting did not award four arrows.");
            AssignSlot(0, Item.Bow);
            AssignSlot(1, Item.FishingRod);
            AssignSlot(2, Item.Berries);
            SetHotbarSlot(0);
            var reeled = false;

            Capture(directory, frame =>
            {
                if (frame == 2)
                {
                    var before = Exchange().Creatures.Single(mob => mob.Id == 0);
                    LookAt(new Point3D(before.X, before.Y + HuntRules.AimHeight(before.Kind), before.Z));
                    var hit = Action(CombatIntent.ShootBow, CombatNotice.CreatureHit);
                    if (hit.Combat.Outdoors.Archery != 1 || hit.Combat.Survival.Arrows != 3)
                        throw new InvalidOperationException("A bow hit did not train Archery and spend one arrow.");
                }
                if (frame == 22)
                {
                    RepositionAt(9.5, WorldTerrain.River(9.5) - 3.1);
                    SetHotbarSlot(1);
                    LookAt(new Point3D(9.5, WorldTerrain.WaterLevel, WorldTerrain.River(9.5) + 0.1));
                    var cast = Action(CombatIntent.Fish, CombatNotice.FishingCast);
                    if (cast.Combat.Outdoors is not { Fishing: FishingPhase.Waiting, Float: not null })
                        throw new InvalidOperationException("The cast did not create a visible float.");
                }
                if (frame is > 22 and <= 42 && !reeled)
                {
                    Exchange();
                    if (frame == 42)
                    {
                        var wait = Environment.TickCount64 + 5200;
                        while (outdoors.Fishing == FishingPhase.Waiting && Environment.TickCount64 < wait)
                        {
                            Thread.Sleep(80);
                            Exchange();
                        }
                    }
                    if (outdoors.Fishing == FishingPhase.Bite)
                    {
                        var caught = Action(CombatIntent.Fish, CombatNotice.FishCaught);
                        if (caught.Combat.Survival.RawFish != 1 || caught.Combat.TradeSkills.Fishing != 1 || outdoors.Float is not null)
                            throw new InvalidOperationException("Reeling in a bite did not grant a fish and train Fishing.");
                        reeled = true;
                    }
                    if (frame == 42 && !reeled)
                        throw new InvalidOperationException("The fishing line did not get a bite.");
                }
                if (frame == 54)
                {
                    SetHotbarSlot(2);
                    crouching = true;
                    RepositionAt(-6.5, 5.6 + 2.1);
                    var first = Exchange().Creatures.Single(mob => mob.Id == 4);
                    LookAt(new Point3D(first.X, first.Y + HuntRules.AimHeight(first.Kind), first.Z));
                    var tamed = Action(CombatIntent.TameAnimal, CombatNotice.CreatureTamed);
                    if (tamed.Combat.Outdoors.Companion != CreatureKind.MeadowHare || tamed.Combat.Survival.Berries != 0 ||
                        tamed.Combat.TradeSkills.Taming != 1 || !tamed.Creatures.Any(mob => mob.Mode == CreatureMode.Companion))
                        throw new InvalidOperationException("Taming did not create the companion and spend the berries.");
                    crouching = false;
                }
                if (frame is >= 59 and < 70)
                {
                    for (var step = 0; step < 8; step++)
                        Step(1, 0, 1.3, 0.0125);
                    Exchange();
                }
                if (frame == 76)
                {
                    host.Restart();
                    sessionServer = host.Target;
                    var loaded = ExchangeCaptureAction().Combat;
                    if (loaded.Outdoors.Archery != 1 || loaded.Outdoors.Companion != CreatureKind.MeadowHare ||
                        loaded.TradeSkills.Fishing != 1 || loaded.TradeSkills.Taming != 1 || loaded.Survival.RawFish != 1)
                        throw new InvalidOperationException("Outdoor progression did not survive the world restart.");
                    ToggleInventory();
                    OpenSkills();
                }
                animationTime += 0.125;
                AnimateWildlife(0.125);
                DrawSparring(0.125);
                ViewPlayer();
            });
        }
        finally
        {
            foreach (var path in new[] { save, save + ".tmp", save + ".lock" })
                File.Delete(path);
            Directory.Delete(fixture);
        }

        PresenceUpdate Action(CombatIntent intent, CombatNotice expected)
        {
            QueueCombat(intent);
            return Exchange(expected);
        }

        PresenceUpdate Exchange(CombatNotice expected = CombatNotice.None)
        {
            var update = ExchangeCaptureAction(expected);
            SetWildlife(update.Creatures);
            return update;
        }

        void RepositionAt(double x, double z)
        {
            Thread.Sleep(2560);
            position = GroundPoint(x, z);
            grounded = true;
            verticalSpeed = 0;
        }

        void LookAt(Point3D target)
        {
            var from = CombatEye();
            var delta = target - from;
            yaw = Math.Atan2(delta.X, delta.Z);
            pitch = Math.Atan2(delta.Y, Math.Sqrt(delta.X * delta.X + delta.Z * delta.Z));
        }
    }
}
