namespace Lostshard.Protocol;

public readonly record struct BuildingOffer(CombatIntent Intent, string Item, int Material, byte Pieces, byte Price);

public static class BuilderMarket
{
    public const byte FirstShelterPlanks = 68;
    public const int FirstShelterGold = 13;
    public static ReadOnlySpan<BuildingOffer> Offers => offers;
    private static readonly BuildingOffer[] offers =
    [
        new(CombatIntent.BuyBuilderBundle, "planks", 0, HuntRules.BuilderBundlePieces, HuntRules.BuilderBundleGold),
        new(CombatIntent.BuyStoneBundle, "stone blocks", 1, 12, 5),
        new(CombatIntent.BuyGlassBundle, "glass blocks", WorldBlock.GlassMaterial, 8, 5)
    ];

    public static BuildingOffer? Find(CombatIntent intent)
    {
        foreach (var offer in offers)
            if (offer.Intent == intent)
                return offer;
        return null;
    }
}
