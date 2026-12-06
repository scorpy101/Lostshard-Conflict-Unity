namespace Lostshard.Protocol;

public readonly record struct TownGate(string Direction, double X, double Z, bool CrossesX, int Outward, bool Chaos)
{
    public const double HalfOpening = 2.15;
    public const double Clearance = 3.75;
    public const double HalfDepth = 1.45;
    public const double Pillar = 0.74;

    public double Ground => WorldTerrain.GroundAt(X, Z);
    public double Along(double x, double z) => CrossesX ? x - X : z - Z;
    public double Across(double x, double z) => CrossesX ? z - Z : x - X;

    public (double X, double Z) At(double along, double across = 0) =>
        CrossesX ? (X + along, Z + across) : (X + across, Z + along);

    public bool Solid(double x, double y, double z, double margin)
    {
        var across = Math.Abs(Across(x, z));
        if (Math.Abs(Along(x, z)) > HalfDepth + margin || across > HalfOpening + Pillar + margin)
            return false;
        var height = y - Ground;
        return height is >= -0.2 and <= Clearance + 0.75 &&
            (across + margin >= HalfOpening || height >= Clearance);
    }
}

public static class TownGates
{
    public static ReadOnlySpan<TownGate> Order => order;
    private static readonly TownGate[] order =
    [
        Gate("North", 2.59, 24.00, false, -1),
        Gate("East", 24.70, 51.74, true, 1),
        Gate("South", 2.59, 64.30, false, 1),
        Gate("West", -19.80, 31.80, true, -1)
    ];
    private static TownGate Gate(string direction, double x, double z, bool crossesX, int outward) =>
        new(direction, OrderPlan.X(x), OrderPlan.Z(z), crossesX, outward, false);

    internal static bool RoadAt(double x, double z)
    {
        foreach (var gate in Order)
            if (Math.Abs(gate.Along(x, z)) <= 7.5 && Math.Abs(gate.Across(x, z)) < TownGate.HalfOpening)
                return true;
        return false;
    }

    internal static bool Solid(double x, double y, double z, double margin)
    {
        foreach (var gate in Order)
            if (gate.Solid(x, y, z, margin))
                return true;
        return false;
    }

    internal static bool KeepOrderVoxel(double x, double y, double z)
    {
        // Clear the old stone and lowered woodwork through the new gateway throat.
        foreach (var gate in Order)
            if (Math.Abs(gate.Along(x, z)) <= 5.9 && Math.Abs(gate.Across(x, z)) <= TownGate.HalfOpening + 0.20 &&
                y < gate.Ground + TownGate.Clearance + 0.15 && y > gate.Ground - 0.12)
                return false;
        return true;
    }
}
