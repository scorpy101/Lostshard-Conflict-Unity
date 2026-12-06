namespace Lostshard.Protocol;

public readonly record struct LandmarkVoxel(int X, int Y, int Z, byte Material);

public sealed class TownLandmark
{
    private readonly LandmarkVoxel[] voxels;
    private readonly Dictionary<(int X, int Y, int Z), byte> materials;
    private readonly Dictionary<(int X, int Z), double[]> columns;

    public double CenterX { get; }
    public double CenterZ { get; }
    public double CellWidth { get; }
    public double CellDepth { get; }
    public double CellHeight { get; }
    private readonly double? towerCourseHeight;
    private const int TowerCourse = 15;
    private readonly (double Left, double Right, double Near, double Far, int Low, int High) bounds;
    public double BaseY { get; }
    public ReadOnlySpan<LandmarkVoxel> Voxels => voxels;

    internal TownLandmark(string resource, double x, double z, double scale, double elevation,
        double? depth = null, double? height = null, bool orderGates = false, bool enlargeTrees = false, TownBank? bank = null, bool crown = false,
        double? towerCourseHeight = null)
    {
        CenterX = x;
        CenterZ = z;
        CellWidth = scale;
        CellDepth = depth ?? scale;
        CellHeight = height ?? scale;
        this.towerCourseHeight = towerCourseHeight;
        BaseY = WorldTerrain.GroundAt(x, z) + elevation;
        using var source = typeof(TownLandmark).Assembly.GetManifestResourceStream($"Lostshard.Landmarks.{resource}")
            ?? throw new InvalidOperationException($"Landmark data missing for {resource}.");
        using var reader = new BinaryReader(source);
        voxels = new LandmarkVoxel[source.Length / 4];
        for (var i = 0; i < voxels.Length; i++)
            voxels[i] = new LandmarkVoxel(reader.ReadSByte(), reader.ReadSByte(), reader.ReadSByte(), reader.ReadByte());
        if (orderGates)
            voxels = voxels.Where(voxel => TownGates.KeepOrderVoxel(
                CenterX + (voxel.X + 0.5) * CellWidth, BaseY + (voxel.Y + 0.5) * CellHeight,
                CenterZ + (voxel.Z + 0.5) * CellDepth)).ToArray();
        if (enlargeTrees)
        {
            var structureAbove = voxels.Where(voxel => voxel.Y > 2).Select(voxel => (voxel.X, voxel.Z)).ToHashSet();
            voxels = voxels.Where(voxel => OrderGarden.KeepVoxel(voxel) &&
                (structureAbove.Contains((voxel.X, voxel.Z)) || !OrderSurface.CoveredByGround(voxel))).ToArray();
        }
        if (crown)
            voxels = voxels.Where(voxel => OrderSpiralWalk.RetainDecoration(voxel,
                CenterX + (voxel.X + 0.5) * CellWidth,
                CenterZ + (voxel.Z + 0.5) * CellDepth)).ToArray();
        if (enlargeTrees)
            voxels = voxels.Where(voxel => OrderWelcomeHall.KeepImportedVoxel(
                CenterX + (voxel.X + 0.5) * CellWidth, BaseY + (voxel.Y + 0.5) * CellHeight,
                CenterZ + (voxel.Z + 0.5) * CellDepth) && OutsideCrown(voxel) &&
                KeepRestoredBuildings(CenterX + (voxel.X + 0.5) * CellWidth, BaseY + (voxel.Y + 0.5) * CellHeight,
                    CenterZ + (voxel.Z + 0.5) * CellDepth)).ToArray();
        if (bank is { } hall)
            voxels = voxels.Where(voxel => hall.KeepImportedVoxel(
                CenterX + (voxel.X + 0.5) * CellWidth, BaseY + (voxel.Y + 0.5) * CellHeight,
                CenterZ + (voxel.Z + 0.5) * CellDepth)).ToArray();
        bounds = (CenterX + CellWidth * voxels.Min(v => v.X), CenterX + CellWidth * (voxels.Max(v => v.X) + 1),
            CenterZ + CellDepth * voxels.Min(v => v.Z), CenterZ + CellDepth * (voxels.Max(v => v.Z) + 1),
            voxels.Min(v => v.Y), voxels.Max(v => v.Y));
        materials = voxels.ToDictionary(voxel => (voxel.X, voxel.Y, voxel.Z), voxel => voxel.Material);
        columns = voxels.Where(voxel => Physical(voxel.Material)).GroupBy(voxel => (voxel.X, voxel.Z))
            .ToDictionary(group => group.Key, group => group.Select(voxel => VoxelTop(voxel.Y, voxel.Material)).OrderDescending().ToArray());
    }

    private static bool KeepRestoredBuildings(double x, double y, double z) =>
        OrderVendors.ReagentHall.KeepImportedVoxel(x, y, z) && OrderVendors.StewieHouse.KeepImportedVoxel(x, y, z) &&
        TownLayout.OrderLonghouse.KeepImportedVoxel(x, y, z);

    private static bool OutsideCrown(LandmarkVoxel voxel)
    {
        // Remove the reduced model that was stamped into the plaza around the old export.
        var landingX = (voxel.X + 0.5) * TownLandmarks.OrderWidth;
        var landingZ = (voxel.Z + 0.5) * TownLandmarks.OrderDepth;
        return voxel.Y < 0 || landingX * landingX + landingZ * landingZ > 10.25 * 10.25;
    }

    private static bool Physical(byte material) => material is > 0 and not (44 or 45);
    public byte MaterialAt(int x, int y, int z) => materials.GetValueOrDefault((x, y, z));

    public bool IntersectsFootprint(double left, double right, double near, double far) =>
        left < bounds.Right && right >= bounds.Left && near < bounds.Far && far >= bounds.Near;

    public bool OccludesFace(int x, int y, int z, byte material, int face)
    {
        var adjacent = MaterialAt(x, y, z);
        // A half-height rim cannot hide the upper part of the neighboring face.
        if (face == 3 && material == 46 || face == 2 && adjacent == 46 ||
            face is not (2 or 3) && adjacent == 46 && material != 46)
            return false;
        return adjacent == material || Physical(adjacent) && adjacent != 11;
    }

    internal bool Solid(double x, double y, double z, double margin)
    {
        if (x + margin < bounds.Left || x - margin >= bounds.Right || z + margin < bounds.Near || z - margin >= bounds.Far)
            return false;
        var above = y - BaseY;
        var towerHeight = TowerCourse * CellHeight;
        var course = towerCourseHeight is { } upper && above >= towerHeight
            ? TowerCourse + (above - towerHeight) / upper : above / CellHeight;
        var iy = (int)Math.Floor(course);
        if (iy < bounds.Low || iy > bounds.High)
            return false;
        var left = (int)Math.Floor((x - CenterX - margin) / CellWidth);
        var right = (int)Math.Floor((x - CenterX + margin) / CellWidth);
        var near = (int)Math.Floor((z - CenterZ - margin) / CellDepth);
        var far = (int)Math.Floor((z - CenterZ + margin) / CellDepth);
        for (var ix = left; ix <= right; ix++)
        for (var iz = near; iz <= far; iz++)
        {
            var material = MaterialAt(ix, iy, iz);
            if (Physical(material) && y < VoxelTop(iy, material))
                return true;
        }
        return false;
    }

    public double LayerY(double row) => towerCourseHeight is { } upper && row > TowerCourse
        ? BaseY + TowerCourse * CellHeight + (row - TowerCourse) * upper : BaseY + row * CellHeight;

    private double VoxelTop(int y, byte material) => LayerY(y + (material == 46 ? 0.5 : 1.0));

    internal double Support(double x, double z, double ceiling)
    {
        if (x < bounds.Left || x >= bounds.Right || z < bounds.Near || z >= bounds.Far)
            return double.NegativeInfinity;
        if (!columns.TryGetValue(((int)Math.Floor((x - CenterX) / CellWidth),
            (int)Math.Floor((z - CenterZ) / CellDepth)), out var layers))
            return double.NegativeInfinity;
        foreach (var top in layers)
            if (top <= ceiling)
                return top;
        return double.NegativeInfinity;
    }
}

public static class TownLandmarks
{
    internal const double OrderX = OrderPlan.CenterX, OrderZ = OrderPlan.CenterZ;
    internal const double OrderWidth = 0.34 * OrderPlan.WidthScale, OrderDepth = 0.31 * OrderPlan.DepthScale;
    private const double OrderRise = 0.60;
    public static TownLandmark Order { get; } = new("OrderCrown", OrderX - OrderSpiralWalk.CrownCell / 2,
        OrderZ - OrderSpiralWalk.CrownCell / 2, OrderSpiralWalk.CrownCell, -0.52,
        height: OrderSpiralWalk.CrownRise, crown: true);
    public static IReadOnlyList<(double X, double Z)> CrownTrees { get; } = Order.Voxels.ToArray()
        .Where(voxel => voxel.Material == 45).Select(voxel =>
            (Order.CenterX + (voxel.X + 0.5) * Order.CellWidth, Order.CenterZ + (voxel.Z + 0.5) * Order.CellDepth)).ToArray();
    public static TownLandmark OrderDistrict { get; } = new("OrderDistrict", OrderX, OrderZ, OrderWidth, 0,
        depth: OrderDepth, height: OrderRise, orderGates: true, enlargeTrees: true, bank: TownBanks.Order);
    public static TownLandmark OrderPerimeter { get; } = new("OrderPerimeter",
        OrderX, OrderZ, OrderWidth, -0.08, depth: OrderDepth, height: 0.76, orderGates: true, towerCourseHeight: 0.37);

    public static bool Solid(double x, double y, double z, double margin = 0) =>
        OrderSpiralWalk.Solid(x, y, z, margin) || Order.Solid(x, y, z, margin) || CrownTrunk(x, y, z, margin) ||
        OrderDistrict.Solid(x, y, z, margin) || OrderPerimeter.Solid(x, y, z, margin);

    private static bool CrownTrunk(double x, double y, double z, double margin)
    {
        if (y < OrderSpiralWalk.GardenFloor || y > OrderSpiralWalk.GardenFloor + 2.70)
            return false;
        var radius = 0.27 + margin;
        foreach (var tree in CrownTrees)
            if ((tree.X - x) * (tree.X - x) + (tree.Z - z) * (tree.Z - z) < radius * radius)
                return true;
        return false;
    }

    public static double Support(double x, double z, double ceiling) =>
        Math.Max(OrderSpiralWalk.Support(x, z, ceiling), Math.Max(OrderWelcomeHall.Support(x, z, ceiling),
            Math.Max(TownBanks.Support(x, z, ceiling), Math.Max(OrderPerimeter.Support(x, z, ceiling),
            Math.Max(OrderDistrict.Support(x, z, ceiling), Order.Support(x, z, ceiling))))));
}
