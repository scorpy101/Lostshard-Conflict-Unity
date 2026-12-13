using System.Numerics;
using Lostshard.Protocol;

internal sealed partial class ConstructionStore
{
    private const byte MaxOwnedDust = 100;
    private const byte MaxVendorStock = 32;

    public MarketStatus ReadMarket(Guid player, TravelPoint location)
    {
        lock (gate)
        {
            var market = GetMarket(player, location).Market;
            return IsBuildersMerchant(market) ? market with { FirstShelterAvailable = !Profile(player).BoughtFirstShelter } : market;
        }
    }

    public CombatNotice Trade(Guid player, TravelPoint location, CombatIntent intent)
    {
        lock (gate)
        {
            var (market, owner) = GetMarket(player, location);
            var buyer = Profile(player);
            var buildingOffer = BuilderMarket.Find(intent);
            if (intent == CombatIntent.BuyFirstShelter)
                return IsBuildersMerchant(market) ? BuyFirstShelter(buyer) : CombatNotice.VendorNoOffer;
            if (buildingOffer is { } offer)
                return IsBuildersMerchant(market) ? BuyBuilderBundle(buyer, offer) : CombatNotice.VendorNoOffer;
            if (intent is CombatIntent.AcceptBriarbackContract or CombatIntent.TurnInBriarbackContract)
            {
                if (market.Kind != MarketKind.Hub)
                    return CombatNotice.VendorNoOffer;
                var orderEquipment = OrderVendors.AtMarker(market.X, market.Z)?.Trade == OrderTrade.Equipment;
                return orderEquipment ? TradeHuntContract(buyer, intent) : CombatNotice.VendorNoOffer;
            }
            if (intent is >= CombatIntent.VendorList and <= CombatIntent.VendorPrice20)
            {
                if (market.Kind != MarketKind.OwnPlot)
                    return CombatNotice.VendorRequiresOwner;
                return ManageVendor(buyer, intent);
            }

            if (market.Kind == MarketKind.Hub && OrderVendors.AtMarker(market.X, market.Z) is { } vendor)
                return BuyFromOrderVendor(buyer, vendor, intent);

            var quote = intent switch
            {
                CombatIntent.VendorBuy5 => 5,
                CombatIntent.VendorBuy10 => 10,
                CombatIntent.VendorBuy20 => 20,
                CombatIntent.ShopBuy => MarketStatus.HubPrice,
                _ => 0
            };
            if (intent == CombatIntent.ShopBuy ? market.Kind != MarketKind.Hub
                : market.Kind != MarketKind.PlayerPlot || market.Stock == 0)
                return CombatNotice.VendorNoOffer;
            if (market.Price != quote)
                return CombatNotice.VendorPriceChanged;
            if (buyer.BankGold < market.Price)
                return CombatNotice.VendorNeedGold;
            if (buyer.RuneDust + buyer.VendorStock >= MaxOwnedDust)
                return CombatNotice.VendorNoSpace;

            var purchase = buyer with
            {
                BankGold = buyer.BankGold - market.Price,
                RuneDust = (byte)(buyer.RuneDust + 1)
            };
            if (market.Kind == MarketKind.Hub)
                return ReplaceProfile(purchase) ? CombatNotice.VendorBought : CombatNotice.TravelSaveFailed;

            var seller = Profile(owner);
            if (seller.BankGold > int.MaxValue - market.Price)
                return CombatNotice.TravelSaveFailed;
            var sale = seller with
            {
                BankGold = seller.BankGold + market.Price,
                VendorStock = (byte)(seller.VendorStock - 1)
            };
            return ReplaceProfiles([purchase, sale]) ? CombatNotice.VendorBought : CombatNotice.TravelSaveFailed;
        }
    }

    private static bool IsBuildersMerchant(MarketStatus market) => market.Kind == MarketKind.Hub &&
        (OrderVendors.AtMarker(market.X, market.Z)?.Trade == OrderTrade.Equipment ||
         market.X == ChaosHall.MagicShop.X && market.Z == ChaosHall.MagicShop.Z);

    private bool SeesVendor(TravelPoint visitor, OrderVendor vendor)
    {
        var eye = new Vector3(visitor.X, visitor.Y + 1.35f, visitor.Z);
        var aboveCounter = new Vector3(vendor.X, (float)vendor.Floor + 1.27f, (float)vendor.CounterZ);
        var ray = aboveCounter - eye;
        var distance = ray.Length();
        return distance < 0.01f || !BlocksSight(eye, ray / distance, distance);
    }

    private CombatNotice BuyFromOrderVendor(TravelProfile owner, OrderVendor vendor, CombatIntent intent)
    {
        foreach (var offer in OrderVendors.Offers(vendor.Trade))
        {
            if (offer.Intent != intent)
                continue;
            if (owner.BankGold < offer.Price)
                return CombatNotice.VendorNeedGold;
            var pack = owner.Survival ?? EmptyPack;
            TravelProfile? bought = offer.Intent switch
            {
                CombatIntent.BuyRuneDust when owner.RuneDust + owner.VendorStock < MaxOwnedDust =>
                    owner with { RuneDust = (byte)(owner.RuneDust + 1) },
                CombatIntent.BuyEmber when owner.Embers < EmberLimit => owner with { Embers = (byte)(owner.Embers + 1) },
                CombatIntent.BuyCoal when pack.Coal < MaterialLimit =>
                    owner with { Survival = pack with { Coal = (byte)(pack.Coal + 1) } },
                CombatIntent.BuyPetal when owner.Petals < 40 => owner with { Petals = (byte)(owner.Petals + 1) },
                CombatIntent.BuyFeather when owner.Feathers < 40 => owner with { Feathers = (byte)(owner.Feathers + 1) },
                CombatIntent.BuyTownSword when (pack.Tools & ToolsOwned.StoneSword) == 0 =>
                    owner with { Survival = pack with { Tools = pack.Tools | ToolsOwned.StoneSword } },
                CombatIntent.BuyTownArmor when pack.Armor == ArmorState.None =>
                    owner with { Survival = pack with { Armor = ArmorState.Packed } },
                CombatIntent.BuyStew when pack.Stew < MaterialLimit =>
                    owner with { Survival = pack with { Stew = (byte)(pack.Stew + 1) } },
                _ => null
            };
            if (bought is null)
                return CombatNotice.VendorNoSpace;
            return ReplaceProfile(bought with { BankGold = owner.BankGold - offer.Price })
                ? CombatNotice.TownPurchase : CombatNotice.TravelSaveFailed;
        }
        return CombatNotice.VendorNoOffer;
    }

    private CombatNotice ManageVendor(TravelProfile profile, CombatIntent intent)
    {
        TravelProfile updated;
        CombatNotice notice;
        switch (intent)
        {
            case CombatIntent.VendorList:
                if (profile.RuneDust == 0)
                    return CombatNotice.NeedRuneDust;
                if (profile.VendorStock >= MaxVendorStock)
                    return CombatNotice.VendorNoSpace;
                updated = profile with
                {
                    RuneDust = (byte)(profile.RuneDust - 1),
                    VendorStock = (byte)(profile.VendorStock + 1)
                };
                notice = CombatNotice.VendorStocked;
                break;
            case CombatIntent.VendorWithdraw:
                if (profile.VendorStock == 0)
                    return CombatNotice.VendorNoOffer;
                updated = ReturnStock(profile);
                notice = CombatNotice.VendorStockReturned;
                break;
            default:
                var price = intent == CombatIntent.VendorPrice5 ? (byte)5
                    : intent == CombatIntent.VendorPrice10 ? (byte)10 : (byte)20;
                updated = profile with { VendorPrice = price };
                notice = CombatNotice.VendorPriceSet;
                break;
        }
        return ReplaceProfile(updated) ? notice : CombatNotice.TravelSaveFailed;
    }

    private (MarketStatus Market, Guid Owner) GetMarket(Guid player, TravelPoint position)
    {
        if (OrderVendors.Near(position) is { } vendor && SeesVendor(position, vendor))
            return (new MarketStatus(MarketKind.Hub, 0, MarketStatus.HubPrice, vendor.X, vendor.Z), Guid.Empty);

        var magicShop = ChaosHall.MagicShop;
        if (ChaosHall.Near(position, magicShop, 1.6f))
            return (new MarketStatus(MarketKind.Hub, 0, MarketStatus.HubPrice, magicShop.X, magicShop.Z), Guid.Empty);

        var plot = plots.FirstOrDefault(item => item.Contains(Cell(position.X), Cell(position.Z)));
        if (plot.Owner == Guid.Empty)
            return default;

        var x = (plot.X + 0.5f) * WorldBlock.CellSize;
        var z = (plot.Z + 0.5f) * WorldBlock.CellSize;
        var quantity = Profile(plot.Owner);
        if (plot.Owner != player && (quantity.VendorStock == 0 && !quantity.VendorShelf.HasStock ||
            !WorldSites.Within(position.X, position.Z, x, z, 3.6f) ||
            Math.Abs(position.Y - WorldTerrain.GroundAt(x, z)) > 2.5))
            return default;
        var kind = plot.Owner == player ? MarketKind.OwnPlot : MarketKind.PlayerPlot;
        return (new MarketStatus(kind, quantity.VendorStock, quantity.VendorPrice, x, z, quantity.VendorShelf), plot.Owner);
    }

    private BuildNotice ReleasePlot(int index, LandPlot plot)
    {
        var prior = Profile(plot.Owner);
        var returned = ReturnStock(prior);
        foreach (var offer in prior.VendorShelf.Listings())
        {
            if (!ChangeCarriedItem(returned, offer.Item.ToString(), offer.Stock, out var next, out var added) ||
                added != offer.Stock)
                return BuildNotice.PackFull;
            returned = next;
        }
        returned = returned with { VendorShelf = default };
        var returnedStock = prior.VendorStock != 0 || prior.VendorShelf.HasStock;
        if (returnedStock)
            travel[prior.Player] = returned;
        var clan = ClanOf(plot.Owner);
        if (clan?.Headquarters == plot.Owner)
            clans[clan.Id] = clan with { Headquarters = Guid.Empty };
        plots.RemoveAt(index);
        if (Save())
            return BuildNotice.Changed;

        if (returnedStock)
            travel[prior.Player] = prior;
        if (clan?.Headquarters == plot.Owner)
            clans[clan.Id] = clan;
        plots.Insert(index, plot);
        return BuildNotice.SaveFailed;
    }

    private static TravelProfile ReturnStock(TravelProfile profile) =>
        profile with { RuneDust = (byte)(profile.RuneDust + profile.VendorStock), VendorStock = 0 };

    private static bool ValidPrice(byte amount) => amount is 5 or 10 or 20;
}
