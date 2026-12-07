using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CapturePlotShop(string directory)
    {
        var owner = localPlayerId;
        var buyer = Guid.NewGuid();
        var save = Path.Combine(Path.GetTempPath(), $"lostshard-shop-{Guid.NewGuid():N}.json");
        File.WriteAllText(save, JsonSerializer.Serialize(new
        {
            Blocks = Array.Empty<WorldBlock>(), Plots = Array.Empty<LandPlot>(),
            Travel = new[] { Player(owner, 0, 4, 3), Player(buyer, 30, 0, 0) }
        }));
        try
        {
            using var host = new IsolatedPlaytestHost(save);
            sessionServer = host.Target;
            Capture(directory, frame =>
            {
                switch (frame)
                {
                    case 6:
                        networked = true;
                        StartPlay(false);
                        EnterNetwork(ReadFromCapture(BuildAction.Read, default));
                        const double x = -11.2, z = 5.4;
                        position = new Point3D(x, GroundAt(x, z), z);
                        if (ReadFromCapture(BuildAction.Claim, default).Notice != BuildNotice.Changed)
                            throw new InvalidOperationException("The vendor needs a valid claim.");
                        ExchangeCaptureAction();
                        ToggleMarketMenu();
                        break;
                    case 13:
                        List(VendorItem.Feathers, "3", "7");
                        if (huntStatus.Feathers != 1 || marketStatus.Shelf.Find(VendorItem.Feathers).Stock != 3)
                            throw new InvalidOperationException("Listed feathers did not move out of the pack.");
                        break;
                    case 22:
                        List(VendorItem.CookedFish, "2", "4");
                        if (survivalStatus.CookedFish != 1 || marketStatus.Shelf.Find(VendorItem.CookedFish).Stock != 2)
                            throw new InvalidOperationException("The second offline offer was not listed.");
                        break;
                    case 41:
                        host.Restart();
                        sessionServer = host.Target;
                        localPlayerId = buyer;
                        ExchangeCaptureAction();
                        if (marketStatus.Kind != MarketKind.PlayerPlot || marketStatus.Shelf.Listings().Count() != 2)
                            throw new InvalidOperationException("An offline vendor lost supplies after restart.");
                        break;
                    case 50:
                        var quote = FormattableString.Invariant($"{(byte)VendorItem.Feathers} 6 {TerrainCell.Index(marketStatus.X)} {TerrainCell.Index(marketStatus.Z)}");
                        QueueCombat(CombatIntent.VendorBuyGoods, quote);
                        if (ExchangeCaptureAction(CombatNotice.VendorPriceChanged).Combat.Travel.BankGold != 30)
                            throw new InvalidOperationException("A stale quote charged the buyer.");
                        break;
                    case 57:
                        Press("Buy Feathers  ·  3 in stock  ·  7 gold");
                        var purchased = ExchangeCaptureAction(CombatNotice.VendorGoodsBought).Combat;
                        if (purchased.Hunt.Feathers != 1 || purchased.Travel.BankGold != 23 ||
                            purchased.Market.Shelf.Find(VendorItem.Feathers).Stock != 2)
                            throw new InvalidOperationException("The offline purchase did not settle exactly once.");
                        break;
                    case 70:
                        localPlayerId = owner;
                        var credited = ExchangeCaptureAction().Combat;
                        if (credited.Travel.BankGold != 7 || credited.Hunt.Feathers != 1)
                            throw new InvalidOperationException("The seller did not receive the proceeds.");
                        Press("Take back 2 × Cooked fish  ·  4 gold each");
                        if (ExchangeCaptureAction(CombatNotice.VendorStockReturned).Combat.Survival.CookedFish != 3)
                            throw new InvalidOperationException("Taking back an unsold stack lost items.");
                        break;
                }

                if (playing)
                    ViewPlayer();
                else
                    View(frame / 8.0);
            });
        }
        finally
        {
            File.Delete(save);
            File.Delete(save + ".tmp");
            File.Delete(save + ".lock");
        }

        static object Player(Guid id, int gold, byte feathers, byte fish) => new
        {
            Player = PlayerIdentity.PublicId(id), BankGold = gold, Marks = new TravelPoint?[3], Feathers = feathers,
            Survival = new { CookedFish = fish }
        };

        void Press(string button) => FindCaptureButton(inventoryPanel, button)
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        void List(VendorItem item, string quantity, string price)
        {
            vendorQuantity = quantity;
            vendorPrice = price;
            ChooseVendorItem();
            Press(VendorItemName(item));
            Press("List stock");
            ExchangeCaptureAction(CombatNotice.VendorGoodsListed);
        }
    }
}
