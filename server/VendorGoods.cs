using Lostshard.Protocol;

internal sealed partial class ConstructionStore
{
    public CombatNotice TradeGoods(Guid player, TravelPoint location, CombatIntent intent, string selection)
    {
        var parts = selection.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0 || !byte.TryParse(parts[0], out var code) || code == 0 ||
            !Enum.IsDefined((VendorItem)code))
            return CombatNotice.VendorNoOffer;
        var item = (VendorItem)code;
        lock (gate)
        {
            var (market, owner) = GetMarket(player, location);
            var actor = Profile(player);
            if (intent == CombatIntent.VendorBuyGoods)
            {
                if (market.Kind != MarketKind.PlayerPlot || parts.Length != 4 ||
                    !byte.TryParse(parts[1], out var quote) ||
                    !int.TryParse(parts[2], out var x) || !int.TryParse(parts[3], out var z) ||
                    x != Cell(market.X) || z != Cell(market.Z))
                    return CombatNotice.VendorNoOffer;
                return BuyPlotGood(actor, Profile(owner), item, quote);
            }

            if (market.Kind != MarketKind.OwnPlot)
                return CombatNotice.VendorRequiresOwner;
            var offer = actor.VendorShelf.Find(item);
            if (intent == CombatIntent.VendorWithdrawGoods && parts.Length == 1)
            {
                if (!offer.IsListed)
                    return CombatNotice.VendorNoOffer;
                if (!ChangeCarriedItem(actor, item.ToString(), offer.Stock, out var returned, out var added) ||
                    added != offer.Stock)
                    return CombatNotice.VendorNoSpace;
                return SaveVendor(returned, offer with { Stock = 0 }, CombatNotice.VendorStockReturned);
            }

            if (intent != CombatIntent.VendorListGoods || parts.Length != 3 ||
                !byte.TryParse(parts[1], out var stock) || stock is 0 or > VendorOffer.MaxStock ||
                !byte.TryParse(parts[2], out var price) || price is 0 or > VendorOffer.MaxPrice)
                return CombatNotice.VendorNoOffer;
            if (offer.Stock + stock > VendorOffer.MaxStock)
                return CombatNotice.VendorNoSpace;
            if (!ChangeCarriedItem(actor, item.ToString(), -stock, out var listed, out var removed) || removed != -stock)
                return CombatNotice.VendorGoodsMissing;
            return SaveVendor(listed, new VendorOffer(item, (byte)(offer.Stock + stock), price), CombatNotice.VendorGoodsListed);
        }
    }

    private CombatNotice BuyPlotGood(TravelProfile buyer, TravelProfile seller, VendorItem item, byte quote)
    {
        var offer = seller.VendorShelf.Find(item);
        if (!offer.IsListed)
            return CombatNotice.VendorNoOffer;
        if (quote != offer.UnitPrice)
            return CombatNotice.VendorPriceChanged;
        if (buyer.BankGold < quote)
            return CombatNotice.VendorNeedGold;
        if (seller.BankGold > int.MaxValue - quote)
            return CombatNotice.TravelSaveFailed;
        if (!ChangeCarriedItem(buyer, item.ToString(), 1, out var bought, out var added) || added != 1)
            return CombatNotice.VendorNoSpace;

        var shelf = seller.VendorShelf.Set(offer with { Stock = (byte)(offer.Stock - 1) })!.Value;
        return ReplaceProfiles([bought with { BankGold = buyer.BankGold - quote },
            seller with { BankGold = seller.BankGold + quote, VendorShelf = shelf }])
            ? CombatNotice.VendorGoodsBought : CombatNotice.TravelSaveFailed;
    }

    private CombatNotice SaveVendor(TravelProfile owner, VendorOffer offer, CombatNotice success)
    {
        if (owner.VendorShelf.Set(offer) is not { } shelf)
            return CombatNotice.VendorShelvesFull;
        return ReplaceProfile(owner with { VendorShelf = shelf }) ? success : CombatNotice.TravelSaveFailed;
    }
}
