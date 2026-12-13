using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly ModelVisual3D vendorVisual = new();
    private readonly Model3D playerStall = VendorModel("#7D586B");
    private MarketStatus marketStatus;
    private bool marketMenu;
    private string marketNotice = "";
    private VendorItem vendorChoice = VendorItem.Feathers;
    private string vendorQuantity = "1", vendorPrice = "5";

    private void ClearMarket()
    {
        marketStatus = default;
        marketMenu = false;
        marketNotice = "";
        vendorVisual.Content = null;
    }

    private void ToggleMarketMenu()
    {
        if (inventoryOpen && marketMenu)
        {
            ToggleInventory();
            return;
        }

        if (!inventoryOpen)
            ToggleInventory();
        OpenMarketFromInventory();
    }

    private void OpenMarketFromInventory()
    {
        clanMenu = clanSocialOpen = false;
        inventoryPanel.Width = 308;
        travelMenu = false;
        craftingMenu = bankMenu = false;
        marketMenu = true;
        DrawMarketMenu();
    }

    private void DrawMarketMenu()
    {
        inventoryPanel.Width = marketStatus.Kind is MarketKind.OwnPlot or MarketKind.PlayerPlot ? 465 : 330;
        var controls = new StackPanel();
        var vendor = marketStatus.Kind == MarketKind.Hub ? OrderVendors.AtMarker(marketStatus.X, marketStatus.Z) : null;
        var title = vendor?.Title ?? (marketStatus.Kind switch
        {
            MarketKind.Hub when marketStatus.X == ChaosHall.MagicShop.X && marketStatus.Z == ChaosHall.MagicShop.Z =>
                "Marvin’s Magic Shop",
            MarketKind.Hub => "Town vendor",
            MarketKind.OwnPlot => "Your plot vendor",
            MarketKind.PlayerPlot => "Player vendor",
            _ => "Vendors"
        });
        controls.Children.Add(Label(title, 23, "#F2E2B4"));
        controls.Children.Add(Label($"Bank gold {travelStatus.BankGold}   •   Rune dust {travelStatus.RuneDust}",
            14, "#CDE4D9"));
        var builders = marketStatus.Kind == MarketKind.Hub &&
            (vendor?.Trade == OrderTrade.Equipment || AtChaosMarket());
        if (builders)
            controls.Children.Add(Label($"Carried gold {bankStatus.CarriedGold}", 13, "#CDE4D9"));
        switch (marketStatus.Kind)
        {
            case MarketKind.Hub when vendor is { } merchant:
                foreach (var offer in OrderVendors.Offers(merchant.Trade))
                {
                    var offerIntent = offer.Intent;
                    AddInventoryAction(controls, $"{offer.Item}  |  {offer.Price} gold", () => MarketAction(offerIntent));
                }
                break;
            case MarketKind.Hub:
                AddInventoryAction(controls, "Buy rune dust • 8 gold", () => MarketAction(CombatIntent.ShopBuy));
                break;
            case MarketKind.OwnPlot:
                controls.Children.Add(Label($"Rune dust  ·  {marketStatus.Stock} listed at {marketStatus.Price} gold each",
                    13, "#F0E9CC"));
                AddInventoryAction(controls, "List one rune dust", () => MarketAction(CombatIntent.VendorList));
                var prices = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3 };
                AddInventoryAction(prices, "5 gold", () => MarketAction(CombatIntent.VendorPrice5));
                AddInventoryAction(prices, "10 gold", () => MarketAction(CombatIntent.VendorPrice10));
                AddInventoryAction(prices, "20 gold", () => MarketAction(CombatIntent.VendorPrice20));
                controls.Children.Add(prices);
                if (marketStatus.Stock > 0)
                    AddInventoryAction(controls, "Take back rune dust", () => MarketAction(CombatIntent.VendorWithdraw));
                DrawVendorShelves(controls, owner: true);
                break;
            case MarketKind.PlayerPlot:
                if (marketStatus.Stock > 0)
                {
                    var intent = marketStatus.Price == 5 ? CombatIntent.VendorBuy5
                        : marketStatus.Price == 20 ? CombatIntent.VendorBuy20 : CombatIntent.VendorBuy10;
                    AddInventoryAction(controls, $"Buy rune dust  ·  {marketStatus.Stock} in stock  ·  {marketStatus.Price} gold",
                        () => MarketAction(intent));
                }
                DrawVendorShelves(controls, owner: false);
                break;
            default:
                controls.Children.Add(Label("Visit a town merchant or a stocked plot vendor.", 13, "#E8F3EF"));
                break;
        }

        if (builders)
        {
            if (marketStatus.FirstShelterAvailable)
                AddInventoryAction(controls, $"First shelter · {BuilderMarket.FirstShelterGold} gold\n{BuilderMarket.FirstShelterPlanks} planks and one door",
                    () => MarketAction(CombatIntent.BuyFirstShelter));
            foreach (var offer in BuilderMarket.Offers)
                AddInventoryAction(controls, $"Buy {offer.Pieces} {offer.Item} · {offer.Price} carried gold",
                    () => MarketAction(offer.Intent));
        }
        if (vendor?.Trade == OrderTrade.Equipment)
        {
            controls.Children.Add(Label("Briarback contract", 16, "#F2E2B4"));
            if (huntStatus.Contract == HuntContractStage.ReadyToTurnIn)
                AddInventoryAction(controls, $"Turn in contract · {HuntRules.BriarbackContractGold} gold",
                    () => MarketAction(CombatIntent.TurnInBriarbackContract));
            else if (huntStatus.Contract == HuntContractStage.Hunting)
            {
                controls.Children.Add(Label("Defeat and loot a Briarback.", 13, "#E8F3EF"));
                AddInventoryAction(controls, "Mark hunting grounds", () =>
                {
                    markedDestination = BriarbackWaypoint;
                    ToggleInventory();
                    RefreshWaypoint();
                });
            }
            else
                AddInventoryAction(controls, $"Accept hunt · {HuntRules.BriarbackContractGold} gold reward",
                    () => MarketAction(CombatIntent.AcceptBriarbackContract));
        }

        var notice = Label(marketNotice, 13, "#FFD597");
        notice.TextWrapping = TextWrapping.Wrap;
        controls.Children.Add(notice);
        AddInventoryAction(controls, "Back to inventory", () =>
        {
            marketMenu = false;
            UpdateInventory();
        });
        inventoryPanel.Child = controls;

        bool AtChaosMarket() => marketStatus.X == ChaosHall.MagicShop.X && marketStatus.Z == ChaosHall.MagicShop.Z;
    }

    private void DrawVendorShelves(Panel panel, bool owner)
    {
        if (owner)
        {
            panel.Children.Add(Label("Stock your shelves", 15, "#F2E2B4"));
            var form = new DockPanel();
            var itemPicker = GameButton(VendorItemName(vendorChoice));
            itemPicker.ToolTip = "Choose the item to list";
            itemPicker.Click += (_, _) => ChooseVendorItem();
            var list = GameButton("List stock");
            DockPanel.SetDock(list, Dock.Right);
            form.Children.Add(list);
            var price = VendorField("Gold each", vendorPrice, value => vendorPrice = value);
            var quantity = VendorField("Quantity", vendorQuantity, value => vendorQuantity = value);
            form.Children.Add(price);
            form.Children.Add(quantity);
            form.Children.Add(itemPicker);
            list.Click += (_, _) =>
            {
                if (!byte.TryParse(vendorQuantity, out var count) || count is 0 or > VendorOffer.MaxStock ||
                    !byte.TryParse(vendorPrice, out var gold) || gold is 0 or > VendorOffer.MaxPrice)
                {
                    marketNotice = $"Enter 1–{VendorOffer.MaxStock} items and a price of 1–{VendorOffer.MaxPrice} gold.";
                    DrawMarketMenu();
                    return;
                }
                MarketAction(CombatIntent.VendorListGoods, FormattableString.Invariant($"{(byte)vendorChoice} {count} {gold}"));
            };
            panel.Children.Add(form);
        }

        foreach (var offer in marketStatus.Shelf.Listings())
        {
            var name = VendorItemName(offer.Item);
            if (owner)
                AddInventoryAction(panel, $"Take back {offer.Stock} × {name}  ·  {offer.UnitPrice} gold each",
                    () => MarketAction(CombatIntent.VendorWithdrawGoods, ((byte)offer.Item).ToString()));
            else
            {
                var x = TerrainCell.Index(marketStatus.X);
                var z = TerrainCell.Index(marketStatus.Z);
                var quote = FormattableString.Invariant($"{(byte)offer.Item} {offer.UnitPrice} {x} {z}");
                AddInventoryAction(panel, $"Buy {name}  ·  {offer.Stock} in stock  ·  {offer.UnitPrice} gold",
                    () => MarketAction(CombatIntent.VendorBuyGoods, quote));
            }
        }
    }

    private void ChooseVendorItem()
    {
        var choices = new StackPanel();
        choices.Children.Add(MenuTitle("Choose stock", 23));
        var grid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3 };
        foreach (var item in Enum.GetValues<VendorItem>().Skip(1))
            AddInventoryAction(grid, VendorItemName(item), () =>
            {
                vendorChoice = item;
                DrawMarketMenu();
            });
        choices.Children.Add(grid);
        AddInventoryAction(choices, "Back to vendor", DrawMarketMenu);
        inventoryPanel.Child = choices;
    }

    private static StackPanel VendorField(string label, string value, Action<string> edit)
    {
        var field = new StackPanel { Width = 69, Margin = new Thickness(0, 0, 5, 0) };
        DockPanel.SetDock(field, Dock.Right);
        field.Children.Add(Label(label, 11, "#CDE4D9"));
        var input = new TextBox { Text = value, MaxLength = 3, Padding = new Thickness(4) };
        System.Windows.Automation.AutomationProperties.SetName(input, label);
        input.TextChanged += (_, _) => edit(input.Text);
        field.Children.Add(input);
        return field;
    }

    private static string VendorItemName(VendorItem item) =>
        Enum.TryParse<Item>(item.ToString(), out var display) ? ItemName(display) : item.ToString();

    private void MarketAction(CombatIntent intent, string text = "")
    {
        marketNotice = "Waiting for server...";
        DrawMarketMenu();
        QueueCombat(intent, text);
    }

    private void PresentMarket(MarketStatus status, CombatNotice notice)
    {
        var changed = status != marketStatus;
        marketStatus = status;
        if (changed)
        {
            var draw = status.Kind is MarketKind.PlayerPlot or MarketKind.OwnPlot &&
                (status.Stock > 0 || status.Shelf.HasStock);
            vendorVisual.Content = draw ? playerStall : null;
            if (draw)
                vendorVisual.Transform = Located(new Point3D(status.X, GroundAt(status.X, status.Z), status.Z), 0);
        }

        var receipt = notice switch
        {
            CombatNotice.VendorStocked => "Listed one rune dust.",
            CombatNotice.VendorStockReturned => "Unsold stock returned to your pack.",
            CombatNotice.VendorPriceSet => "New price saved.",
            CombatNotice.TownPurchase => "Purchase complete. The item is in your pack.",
            CombatNotice.FirstShelterBought => "First shelter supplies added to your pack.",
            CombatNotice.FirstShelterAlreadyBought => "You have already purchased your first shelter bundle.",
            CombatNotice.ContractAccepted => "Contract accepted. Recover the loot from a Briarback.",
            CombatNotice.ContractPaid => "Contract paid. The gold is in your pack.",
            CombatNotice.ContractAlreadyActive => "You already have this contract.",
            CombatNotice.ContractNeedsLoot => "Recover a Briarback’s loot before turning this in.",
            CombatNotice.BuilderBundleBought => "Building supplies added to your pack.",
            CombatNotice.NeedCarriedGold => "This bundle requires carried gold.",
            CombatNotice.VendorBought => "Purchase complete. Rune dust added to your pack.",
            CombatNotice.VendorGoodsBought => "Purchase complete. The item is in your pack.",
            CombatNotice.VendorGoodsListed => "Stock listed. Sales go directly to your bank.",
            CombatNotice.VendorGoodsMissing => "You do not have that quantity in your pack.",
            CombatNotice.VendorShelvesFull => "All four shelves are stocked. Take one back before listing a new item.",
            CombatNotice.VendorRequiresOwner => "Only the plot owner can stock this vendor.",
            CombatNotice.VendorNoOffer => "No stock remains here.",
            CombatNotice.VendorPriceChanged => "The price changed. Review the new quote.",
            CombatNotice.VendorNeedGold => "You need more bank gold.",
            CombatNotice.VendorNoSpace => "Inventory or vendor stock is full.",
            CombatNotice.NeedRuneDust => "You have no rune dust to list.",
            CombatNotice.TravelSaveFailed => "The trade could not be saved.",
            _ => ""
        };
        if (receipt.Length > 0)
            marketNotice = receipt;
        if (marketMenu && (changed || receipt.Length > 0))
            DrawMarketMenu();
    }

    private static Model3D VendorModel(string awning)
    {
        var stand = new Blocks();
        var wares = new Shapes();
        stand.Box(-0.66, -0.08, -0.26, 1.32, 0.90, 0.52, "#89644C");
        stand.Box(-0.80, 0.80, -0.36, 1.60, 0.12, 0.72, "#B48B64");
        foreach (var x in new[] { -0.68, 0.61 })
            stand.Box(x, 0.91, -0.31, 0.075, 1.03, 0.074, "#91694C");
        stand.Box(-0.83, 1.87, -0.42, 1.65, 0.13, 0.79, awning);
        stand.Box(-0.83, 1.73, 0.27, 1.65, 0.17, 0.10, awning);
        wares.Form(-0.36, 0.90, 0.06, 0.16, 0.31, 0.16, "#9F91B9", 6);
        wares.Form(0.06, 0.90, 0.03, 0.18, 0.40, 0.18, "#CDBD8E", 6);
        wares.Form(0.43, 0.90, 0.02, 0.12, 0.24, 0.12, "#7C98BB", 6);
        var group = new Model3DGroup { Children = { stand.Build(), wares.Build() } };
        group.Freeze();
        return group;
    }

    private void CaptureVendorFrame(int frame)
    {
        if (frame == 7)
        {
            StartPlay(false);
            EnterNetwork(ReadFromCapture(BuildAction.Read, default));
            position = new Point3D(-11.2, GroundAt(-11.2, 5.4), 5.4);
            yaw = Math.PI + 0.22;
            pitch = -0.2;
            plotBordersVisible = true;
            ToggleCamera();
        }
        if (!playing)
        {
            View(frame / 8.0);
            return;
        }

        if (frame == 8)
        {
            var claim = ReadFromCapture(BuildAction.Claim, default);
            if (!claim.Accepted)
                throw new InvalidOperationException("Vendor capture could not claim a plot.");
            AcceptSnapshot(claim);
            captureSeller = localPlayerId;
        }

        if (frame == 10)
            ToggleMarketMenu();
        if (frame == 41)
        {
            localPlayerId = capturePlayerId;
            marketNotice = "";
            DrawPlotBorders();
        }

        var intent = frame switch
        {
            14 or 20 => CombatIntent.VendorList,
            26 => CombatIntent.VendorPrice5,
            60 => CombatIntent.VendorBuy5,
            _ => CombatIntent.None
        };
        var actor = LocalPose();
        var status = Task.Run(async () =>
        {
            if (frame == 60)
                await Task.Delay(2600);
            return (await PresenceWire.ExchangeAsync(actor, intent)).Combat;
        }).GetAwaiter().GetResult();

        if ((frame == 20 && status.Market.Stock != 2) ||
            (frame == 41 && status.Market.Kind != MarketKind.PlayerPlot) ||
            (frame == 60 && (status.Travel.BankGold != 55 || status.Travel.RuneDust != 5 || status.Market.Stock != 1)))
            throw new InvalidOperationException($"Unexpected vendor result at frame {frame}.");

        PresentSparring(status);
        if (frame == 72)
        {
            var proceeds = Task.Run(async () => (await PresenceWire.ExchangeAsync(actor with { Id = captureSeller }))
                .Combat.Travel.BankGold).GetAwaiter().GetResult();
            if (proceeds != 65)
                throw new InvalidOperationException("Offline vendor sale did not credit the seller.");
        }
        ViewPlayer();
    }

    private Guid captureSeller;
}
