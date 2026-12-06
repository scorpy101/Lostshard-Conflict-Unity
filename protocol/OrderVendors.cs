namespace Lostshard.Protocol;

public readonly record struct TownOffer(CombatIntent Intent, string Item, byte Price);
public enum OrderTrade : byte { Reagents, Equipment, Meals }

public readonly record struct OrderVendor(string Name, float X, float Z, OrderTrade Trade)
{
    public double Floor => WorldTerrain.GroundAt(X, Z);
    public double CounterZ => Z - 0.81;
    public string Title => Trade switch
    {
        OrderTrade.Reagents => $"{Name}'s reagents",
        OrderTrade.Equipment => $"{Name}'s equipment",
        _ => $"{Name}'s mushroom stew"
    };
}

public static class OrderVendors
{
    private static readonly float reagentX = OrderPlan.X(6.43f), reagentZ = OrderPlan.Z(57.25f);
    private static readonly float stewX = OrderPlan.X(14.14f), stewZ = OrderPlan.Z(56.74f);
    public static float MarketX => reagentX - 1.38f;
    public static float MarketZ => reagentZ + 0.225f;
    private static readonly OrderVendor[] vendors =
    [
        new("David", MarketX, MarketZ, OrderTrade.Reagents),
        new("Harry", reagentX + 0.66f, MarketZ, OrderTrade.Reagents),
        new("Chuck", OrderPlan.X(-5.49f), OrderPlan.Z(58.715f), OrderTrade.Equipment),
        new("Stewie", stewX + 0.09f, stewZ - 0.195f, OrderTrade.Meals)
    ];
    public static ReadOnlySpan<OrderVendor> All => vendors;

    private static readonly TownOffer[] reagents =
    [
        new(CombatIntent.BuyRuneDust, "Rune dust", 5), new(CombatIntent.BuyEmber, "Ember", 5),
        new(CombatIntent.BuyCoal, "Coal", 5), new(CombatIntent.BuyPetal, "Mend petal", 5),
        new(CombatIntent.BuyFeather, "Feather", 10)
    ];
    private static readonly TownOffer[] equipment =
    [
        new(CombatIntent.BuyTownSword, "Stone sword", 5),
        new(CombatIntent.BuyTownArmor, "Iron brigandine", 40)
    ];
    private static readonly TownOffer[] meals = [new(CombatIntent.BuyStew, "Mushroom stew", 4)];

    public static ReadOnlySpan<TownOffer> Offers(OrderTrade trade) => trade switch
    {
        OrderTrade.Reagents => reagents, OrderTrade.Equipment => equipment, _ => meals
    };

    public static OrderVendor? AtMarker(float x, float z)
    {
        foreach (var vendor in vendors)
            if (vendor.X == x && vendor.Z == z)
                return vendor;
        return null;
    }

    public static OrderVendor? Near(TravelPoint point)
    {
        var distance = 2.35 * 2.35;
        OrderVendor? closest = null;
        foreach (var vendor in vendors)
        {
            var x = vendor.X - point.X;
            var z = vendor.CounterZ - point.Z;
            var square = x * x + z * z;
            if (square > distance || Math.Abs(point.Y - vendor.Floor) > 1.20)
                continue;
            distance = square;
            closest = vendor;
        }
        return closest;
    }

    internal static bool Solid(double x, double y, double z, double margin)
    {
        foreach (var vendor in vendors)
            if (Math.Abs(x - vendor.X) < 0.80 + margin && Math.Abs(z - vendor.CounterZ) < 0.35 + margin &&
                y >= vendor.Floor && y <= vendor.Floor + 0.94)
                return true;
        return false;
    }

    public static TownBuilding ReagentHall { get; } = new(reagentX, reagentZ, 6.20f, 6.35f, TownBuildingKind.Workshop, false, 0, true, UpperStory: true);
    public static TownBuilding StewieHouse { get; } = new(stewX, stewZ, 5.40f, 6.14f, TownBuildingKind.Tavern, false, 1, true, UpperStory: true);
}
