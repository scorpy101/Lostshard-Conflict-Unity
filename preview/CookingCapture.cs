using System.IO;
using System.Text.Json;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureCooking(string directory)
    {
        var test = Path.Combine(Path.GetTempPath(), "lostshard-cooking-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(test);
        var save = Path.Combine(test, "world.json");
        File.WriteAllText(save, JsonSerializer.Serialize(new
        {
            Blocks = Array.Empty<WorldBlock>(),
            Plots = Array.Empty<LandPlot>(),
            Travel = new[]
            {
                new
                {
                    Player = PlayerIdentity.PublicId(localPlayerId), Marks = new TravelPoint?[3],
                    RuneDust = 0, BankGold = 0, Survival = new { RawMeat = 2, TimberBlocks = 2, Stone = 3 }
                }
            }
        }));

        try
        {
            sessionServer = OpenSoloHost(save).GetAwaiter().GetResult();
            networked = true;
            captureServer = true;
            StartPlay(false);
            EnterNetwork(ReadFromCapture(BuildAction.Read, default));
            starterGuideEnabled = false;
            position = new Point3D(-11.2, GroundAt(-11.2, 5.4), 5.4);
            var target = CellAt(new Point3D(-10.875, GroundAt(-10.875, 3.375), 3.375));
            var fire = new WorldBlock(target.X, target.Y + 1, target.Z, CampfireBlock.Material);
            var firePoint = new Cell(fire.X, fire.Y, fire.Z).Corner + new Vector3D(BlockSize / 2, 0.30, BlockSize / 2);
            var view = firePoint - CombatEye();
            yaw = Math.Atan2(view.X, view.Z);
            pitch = Math.Atan2(view.Y, Math.Sqrt(view.X * view.X + view.Z * view.Z));
            byte hurt = 100;
            Capture(directory, frame =>
            {
                if (frame == 0)
                {
                    QueueCombat(CombatIntent.CookMeat);
                    ExchangeCaptureAction(CombatNotice.CampfireRequired);
                }
                if (frame == 5)
                {
                    recipeSearch = "campfire";
                    ToggleInventory();
                }
                if (frame == 11)
                {
                    PressCaptureButton("Campfire");
                    var result = ExchangeCaptureAction(CombatNotice.Crafted).Combat.Survival;
                    if (result.Campfires != 1 || result.Stone != 0 || result.TimberBlocks != 0)
                        throw new InvalidOperationException("Crafting a campfire did not spend the materials.");
                    AssignSlot(4, Item.Campfire);
                    ToggleInventory();
                    SetHotbarSlot(4);
                }
                if (frame == 18)
                {
                    var construction = ReadFromCapture(BuildAction.Place, fire);
                    if (construction.Notice != BuildNotice.Changed)
                        throw new InvalidOperationException($"The campfire did not place: {construction.Notice}.");
                    AcceptSnapshot(construction);
                    if (!ExchangeCaptureAction().Combat.Survival.NearCampfire || !AimCampfire())
                        throw new InvalidOperationException("The placed campfire was unreachable.");
                }
                if (frame == 32)
                {
                    recipeSearch = "cook meat";
                    ToggleCrafting();
                    PressCaptureButton("Cook meat");
                    var cooked = ExchangeCaptureAction(CombatNotice.MeatCooked).Combat.Survival;
                    if (cooked.RawMeat != 1 || cooked.CookedMeat != 1)
                        throw new InvalidOperationException("Cooking did not use one piece of raw meat.");
                    ToggleCrafting();
                    AssignSlot(6, Item.CookedMeat);
                    SetHotbarSlot(6);
                    TryUseHeldItem(MouseButton.Right);
                    ExchangeCaptureAction(CombatNotice.FoodNotNeeded);
                }

                if (frame == 43)
                {
                    using var host = SignalSoloHost() ?? throw new InvalidOperationException("No campfire test host.");
                    if (!host.WaitForExit(6000) || host.ExitCode != 0)
                        throw new InvalidOperationException("The campfire test host did not close.");
                    sessionServer = OpenSoloHost(save).GetAwaiter().GetResult();
                    var restored = ConstructionWire.RequestAsync(BuildAction.Read, server: sessionServer).GetAwaiter().GetResult();
                    if (restored.Blocks?.Contains(fire) != true || ExchangeCaptureAction().Combat.Survival.CookedMeat != 1)
                        throw new InvalidOperationException("The campfire or cooked food did not persist.");
                    // Give the host time to accept the move before the wild encounter.
                    Thread.Sleep(1700);
                    var x = HuntRules.MeadowBriarX;
                    var z = HuntRules.MeadowBriarZ + 2.45;
                    position = new Point3D(x, GroundAt(x, z), z);
                    yaw = Math.PI;
                    pitch = -0.16;
                }
                if (frame >= 44 && frame <= 70 && hurt == 100)
                {
                    Thread.Sleep(95);
                    var sight = ExchangeCaptureAction();
                    SetWildlife(sight.Creatures);
                    hurt = sight.Combat.Health;
                    if (hurt < 100)
                    {
                        if (!TryUseHeldItem(MouseButton.Right))
                            throw new InvalidOperationException("Cooked meat was not usable from the hotbar.");
                        var healed = ExchangeCaptureAction(CombatNotice.MeatEaten).Combat;
                        if (healed.Health != Math.Min(100, hurt + CampfireBlock.CookedHealth) || healed.Survival.CookedMeat != 0)
                            throw new InvalidOperationException("Eating did not restore health and consume one cooked meal.");
                    }
                }
                if (frame == 72 && hurt == 100)
                    throw new InvalidOperationException("The Briarback did not land a hit during the food test.");

                animationTime += 0.125;
                AnimateWildlife(0.125);
                AnimateCombatFeedback(0.125);
                ViewPlayer();
            });
        }
        finally
        {
            using var host = SignalSoloHost();
            if (host is not null && !host.WaitForExit(6000))
                throw new InvalidOperationException("The campfire test host did not release its save.");
            File.Delete(save);
            File.Delete(save + ".tmp");
            File.Delete(save + ".lock");
            Directory.Delete(test);
        }
    }
}
