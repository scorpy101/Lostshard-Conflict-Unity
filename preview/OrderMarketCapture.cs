using System.IO;
using System.Text.Json;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureOrderMarket(string directory)
    {
        var test = Path.Combine(Path.GetTempPath(), "lostshard-market-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(test);
        var save = Path.Combine(test, "world.json");
        File.WriteAllText(save, JsonSerializer.Serialize(new
        {
            Blocks = Array.Empty<WorldBlock>(), Plots = Array.Empty<LandPlot>(),
            Travel = new[]
            {
                new { Player = PlayerIdentity.PublicId(localPlayerId), Marks = new TravelPoint?[3], RuneDust = 0, BankGold = 70 }
            }
        }));
        try
        {
            using var host = new IsolatedPlaytestHost(save);
            sessionServer = host.Target;
            networked = captureServer = true;
            StartPlay(false);
            EnterNetwork(ReadFromCapture(BuildAction.Read, default));
            starterGuideEnabled = false;
            var spawn = WorldSites.BlueSpawn;
            if (Math.Abs(position.Y - spawn.Y) > 0.01 || Math.Abs(position.Z - spawn.Z) > 0.01)
                throw new InvalidOperationException("Solo play did not start in the original Order hall.");

            var merchants = OrderVendors.All.ToArray();
            var david = merchants.Single(vendor => vendor.Name == "David");
            var harry = merchants.Single(vendor => vendor.Name == "Harry");
            var chuck = merchants.Single(vendor => vendor.Name == "Chuck");
            var stewie = merchants.Single(vendor => vendor.Name == "Stewie");
            Capture(directory, frame =>
            {
                if (frame is >= 1 and <= 12)
                    for (var tick = 0; tick < 15; tick++)
                        Step(1, 0, 3.7, 0.0125);

                if (frame == 13)
                {
                    var hall = OrderVendors.ReagentHall;
                    position = new Point3D(hall.X, hall.Floor, hall.DoorZ - 0.69);
                    yaw = 0;
                    Thread.Sleep(2450);
                    ExchangeCaptureAction();
                }

                if (frame is >= 14 and <= 21)
                    for (var tick = 0; tick < 9; tick++)
                        Step(1, 0, 3.6, 0.0125);

                if (frame == 22)
                {
                    if (position.Z < OrderVendors.ReagentHall.DoorZ + 1.2 || OrderVendors.Near(HallPosition()) is null)
                        throw new InvalidOperationException($"The source market hall was not walkable: {position}.");
                    Visit(david);
                    HandleCommand("/vendor list");
                    FindCaptureButton(inventoryPanel, "Feather");
                    Buy("Feather", 60);
                    if (huntStatus.Feathers != 1)
                        throw new InvalidOperationException("Buying a feather did not update the pack.");
                    QueueCombat(CombatIntent.BuyTownSword);
                    ExchangeCaptureAction(CombatNotice.VendorNoOffer);
                }
                if (frame == 32)
                {
                    ToggleMarketMenu();
                    Visit(harry);
                    HandleCommand("/vendor");
                    Buy("Ember", 55);
                    if (currentEmbers != 1)
                        throw new InvalidOperationException("Harry did not deliver the paid reagent.");
                }
                if (frame == 42)
                {
                    ToggleMarketMenu();
                    Thread.Sleep(2250);
                    Visit(chuck);
                    HandleCommand("/vendor");
                    Buy("Stone sword", 50);
                    QueueCombat(CombatIntent.BuyTownSword);
                    ExchangeCaptureAction(CombatNotice.VendorNoSpace);
                    Buy("Iron brigandine", 10);
                    if ((survivalStatus.Tools & ToolsOwned.StoneSword) == 0 || survivalStatus.Armor != ArmorState.Packed)
                        throw new InvalidOperationException("Chuck's equipment was not usable.");
                }
                if (frame == 54)
                {
                    ToggleMarketMenu();
                    Thread.Sleep(2600);
                    Visit(stewie);
                    HandleCommand("/vendor list");
                    Buy("Mushroom stew", 6);
                    if (survivalStatus.Stew != 1)
                        throw new InvalidOperationException("Stewie did not deliver the meal.");
                }
                if (frame == 66)
                {
                    ToggleMarketMenu();
                    host.Restart();
                    sessionServer = host.Target;
                    var saved = ExchangeCaptureAction().Combat;
                    if (saved.Travel.BankGold != 6 || saved.Survival.Stew != 1 || saved.Hunt.Feathers != 1)
                        throw new InvalidOperationException("The market receipts were lost on server restart.");
                    AssignSlot(5, Item.Stew);
                    SetHotbarSlot(5);
                    if (!TryUseHeldItem(MouseButton.Right))
                        throw new InvalidOperationException("The purchased stew could not be used from the hotbar.");
                    ExchangeCaptureAction(CombatNotice.FoodNotNeeded);
                    QueueCombat(CombatIntent.Dodge);
                    ExchangeCaptureAction(CombatNotice.Dodge);
                    Thread.Sleep(430);
                    TryUseHeldItem(MouseButton.Right);
                    if (ExchangeCaptureAction(CombatNotice.AteStew).Combat.Survival.Stew != 0)
                        throw new InvalidOperationException("Eating the stew did not consume it.");
                }
                animationTime += 0.125;
                AnimateClouds(animationTime);
                ViewPlayer();
            });
        }
        finally
        {
            File.Delete(save);
            File.Delete(save + ".tmp");
            File.Delete(save + ".lock");
            Directory.Delete(test);
        }

        void Visit(OrderVendor vendor)
        {
            position = new Point3D(vendor.X, vendor.Floor, vendor.CounterZ - 1.15);
            yaw = 0;
            pitch = -0.05;
            var status = ExchangeCaptureAction().Combat.Market;
            if (status.Kind != MarketKind.Hub || status.X != vendor.X || status.Z != vendor.Z)
                throw new InvalidOperationException($"Could not access {vendor.Name}'s counter at {position}.");
        }

        void Buy(string item, int remaining)
        {
            PressCaptureButton(item);
            if (ExchangeCaptureAction(CombatNotice.TownPurchase).Combat.Travel.BankGold != remaining)
                throw new InvalidOperationException($"{item} debited the wrong amount from the bank.");
        }
    }
}
