namespace Lostshard.Protocol;

public readonly record struct CrossingEnd(TravelPoint Arch, TravelPoint Arrival, string Destination, bool Underground)
{
    public const double Spring = 1.87, InnerRadius = 1.10, OuterRadius = 1.56, HalfDepth = 0.44;
    public const float Reach = 2.25f;

    public bool Near(TravelPoint player) => ChaosHall.Near(player, Arch, Reach);

    public bool Solid(double x, double y, double z, double margin)
    {
        var across = Math.Max(0, Math.Abs(z - Arch.Z) - margin);
        if (Math.Abs(x - Arch.X) > HalfDepth + margin || across >= OuterRadius || y < Arch.Y - 0.75)
            return false;
        var top = Spring + Math.Sqrt(OuterRadius * OuterRadius - across * across);
        var bottom = across >= InnerRadius ? -0.75 : Spring + Math.Sqrt(InnerRadius * InnerRadius - across * across);
        return y >= Arch.Y + bottom - margin && y <= Arch.Y + top + margin;
    }
}

public static class PublicCrossing
{
    private const float OrderX = -0.65f, OrderZ = 9.8f, OrderLandingX = 1.28f;
    private static readonly Lazy<CrossingEnd> order = new(() =>
        new(new(OrderX, (float)WorldTerrain.GroundAt(OrderX, OrderZ), OrderZ),
            new(OrderLandingX, (float)WorldTerrain.GroundAt(OrderLandingX, OrderZ), OrderZ), "Chaos", false));
    public static CrossingEnd Order => order.Value;

    public static CrossingEnd Chaos { get; } = new(
        new(50.50f, (float)ChaosCavern.Floor, -19.5f), new(48.57f, (float)ChaosCavern.Floor, -19.5f), "Order", true);

    public static CrossingEnd? At(TravelPoint point) =>
        point.Y < 0 ? Chaos.Near(point) ? Chaos : null : Order.Near(point) ? Order : null;

    public static bool Reserved(double x, double z, double margin = 0) =>
        Math.Abs(x - OrderX) < 3.35 + margin && Math.Abs(z - OrderZ) < 2.35 + margin ||
        Math.Abs(x - Chaos.Arch.X) < 3.35 + margin && Math.Abs(z - Chaos.Arch.Z) < 2.35 + margin;

    internal static bool Solid(double x, double y, double z, double margin) =>
        y < 0 ? Chaos.Solid(x, y, z, margin) :
        Math.Abs(x - OrderX) <= CrossingEnd.HalfDepth + margin && Math.Abs(z - OrderZ) <= CrossingEnd.OuterRadius + margin &&
        Order.Solid(x, y, z, margin);
}
