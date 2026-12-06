namespace Lostshard.Protocol;

public static class OrderOuterWard
{
    private readonly record struct Ward(double X, double Z, double HalfWidth, double HalfDepth)
    {
        public double EdgeDistance(double x, double z) => Math.Max(Math.Abs(x - X) - HalfWidth, Math.Abs(z - Z) - HalfDepth);
    }

    private static readonly Ward[] wards =
    [
        PlaceWard(-33, 33, 14, 15), PlaceWard(37, 50, 15, 16), PlaceWard(2.5, 79, 24, 13)
    ];

    private static Ward PlaceWard(double x, double z, double width, double depth) =>
        new(OrderPlan.X(x), OrderPlan.Z(z), width * OrderPlan.WidthScale, depth * OrderPlan.DepthScale);
    private static readonly TownBuilding[] buildings = PlaceBuildings(
    [
        new(-34.5f, 25.6f, 9.0f, 8.0f, TownBuildingKind.Workshop, false, 1),
        new(-34.5f, 39.8f, 9.8f, 8.0f, TownBuildingKind.Tavern, false, 0),
        new(-42.2f, 34.2f, 5.3f, 6.7f, TownBuildingKind.House, false, 0),
        new(39.5f, 43.2f, 9.4f, 8.1f, TownBuildingKind.Tavern, false, 1),
        new(39.5f, 59.7f, 9.0f, 7.1f, TownBuildingKind.House, false, 0),
        new(47.3f, 50.8f, 5.7f, 5.9f, TownBuildingKind.House, false, 1),
        new(-9.5f, 81.7f, 9.2f, 9.9f, TownBuildingKind.Workshop, false, 0),
        new(14.0f, 83.0f, 9.4f, 9.0f, TownBuildingKind.Tavern, false, 1),
        new(2.55f, 87.5f, 9.1f, 6.0f, TownBuildingKind.House, false, 1)
    ]);

    private static TownBuilding[] PlaceBuildings(TownBuilding[] original) =>
        original.Select(building => building with { X = OrderPlan.X(building.X), Z = OrderPlan.Z(building.Z) }).ToArray();

    public static ReadOnlySpan<TownBuilding> Buildings => buildings;
    public static readonly float ForgeX = OrderPlan.X(-34.5f), ForgeZ = OrderPlan.Z(25.6f) - 1.70f;

    public static bool Contains(double x, double z, double margin = 0)
    {
        foreach (var ward in wards)
            if (ward.EdgeDistance(x, z) <= margin)
                return true;
        return false;
    }

    public static double Flatten(double x, double z, double grade)
    {
        foreach (var ward in wards)
        {
            var blend = 1 - Math.Clamp(ward.EdgeDistance(x, z) / 5.5, 0, 1);
            grade += (0.72 - grade) * blend;
        }
        return grade;
    }

    public static bool RoadAt(double x, double z) =>
        OriginalRoadAt(OrderPlan.PreviousX(x), OrderPlan.PreviousZ(z));

    private static bool OriginalRoadAt(double x, double z) =>
        x is >= -41 and <= -18 && Math.Abs(z - 31.8) <= 2.25 ||
        x is >= 23 and <= 48 && Math.Abs(z - 51.74) <= 2.25 ||
        z is >= 62.5 and <= 84.5 && Math.Abs(x - 2.59) <= 2.25 ||
        z is >= 67.5 and <= 88.0 && x is >= -17 and <= 18 && Math.Abs(z - 76.2) <= 1.85 ||
        Math.Abs(x + 34.5) <= 1.65 && z is >= 29 and <= 45 ||
        Math.Abs(x - 39.5) <= 1.65 && z is >= 47 and <= 63;

    internal static bool ReplacesTree(double x, double z)
    {
        if (RoadAt(x, z))
            return true;
        foreach (var building in buildings)
            if (building.Contains(x, z, 1.0))
                return true;
        return false;
    }
}
