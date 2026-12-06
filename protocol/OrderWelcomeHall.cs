namespace Lostshard.Protocol;

public static class OrderWelcomeHall
{
    // The active town plot spawns in the timber reception hall at 3815, 78, -2440.
    public static readonly float X = OrderPlan.X(14.06f), Z = OrderPlan.Z(29.65f);
    public static float SpawnZ => Z + 1.88f;
    public const double Width = 6.65, Depth = 9.0, Wall = 0.26;
    public const double DoorWidth = 2.30, DoorHeight = 2.40, Eaves = 5.15;
    public const double StairHalfWidth = 1.33, StairRun = 5.44;
    public const int Steps = 11;
    public const double UpperRise = 2.33;
    public static double Ground { get; } = WorldTerrain.GroundAt(X, Z);
    public static double UpperFloor => Ground + UpperRise;
    public static double Front => Z + Depth / 2;
    public static double Back => Z - Depth / 2;
    public static TravelPoint Spawn => new(X, (float)UpperFloor, SpawnZ);

    public static double StepTop(int step) => Ground + UpperRise * (step + 1) / Steps;

    public static bool Solid(double x, double y, double z, double margin)
    {
        if (!Contains(x, z, margin + 0.35) || y < Ground - 0.18 || y > Ground + Eaves + 1.65)
            return false;
        if (StairAt(x, z, margin * 0.25) is var step && step >= 0)
        {
            var top = StepTop(step);
            if (y < top && y > top - 0.25)
                return true;
            if (Math.Abs(x - X) > StairHalfWidth - 0.11 - margin && y >= top && y < top + 0.87)
                return true;
        }

        var across = Math.Abs(x - X);
        var depth = z - Z;
        if (across >= Width / 2 + margin || Math.Abs(depth) >= Depth / 2 + margin)
            return false;
        var height = y - Ground;
        if (height >= Eaves || height >= UpperRise - 0.19 && height < UpperRise)
            return true;
        if (depth <= -Depth / 2 + Wall + margin)
            return true;
        if (depth >= Depth / 2 - Wall - margin)
            return across >= DoorWidth / 2 - margin || height < UpperRise || height >= UpperRise + DoorHeight;
        if (across < Width / 2 - Wall - margin)
            return false;

        var lowerSideDoor = x > X && Math.Abs(z - (Z + 2.45)) < 1.13 - margin &&
            height >= 0 && height < UpperRise - 0.19;
        return !lowerSideDoor;
    }

    public static double Support(double x, double z, double ceiling)
    {
        if (!Contains(x, z))
            return double.NegativeInfinity;
        if (z > Front)
        {
            var step = StairAt(x, z, 0);
            return step >= 0 && StepTop(step) <= ceiling ? StepTop(step) : double.NegativeInfinity;
        }
        return UpperFloor <= ceiling ? UpperFloor : Ground <= ceiling ? Ground : double.NegativeInfinity;
    }

    public static bool Approach(double x, double y, double z) =>
        Contains(x, z, 1.6) && y < UpperFloor + 2.5;

    private static bool Contains(double x, double z, double margin = 0) =>
        Math.Abs(x - X) < Width / 2 + margin && z > Back - margin && z < Front + StairRun + margin;

    private static int StairAt(double x, double z, double margin) =>
        Math.Abs(x - X) <= StairHalfWidth + margin && z >= Front - margin && z <= Front + StairRun + margin
            ? Math.Clamp((int)((Front + StairRun - z) / StairRun * Steps), 0, Steps - 1) : -1;

    internal static bool KeepImportedVoxel(double x, double y, double z) =>
        y < Ground - 0.1 || !(Math.Abs(x - X) <= Width / 2 + 1.72 && z >= Back - 1.65 && z <= Front + 1.65 ||
            Math.Abs(x - X) <= StairHalfWidth + 0.42 && z >= Front && z <= Front + StairRun + 0.65);
}
