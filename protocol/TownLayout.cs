namespace Lostshard.Protocol;

public readonly record struct TownFurniture(double X, double Z, double Width, double Depth, double Height);
public enum TownBuildingKind : byte { House, Bank, Watchtower, Workshop, Tavern }
public readonly record struct TownBuilding(float X, float Z, float Width, float Depth,
    TownBuildingKind Kind, bool Ashwatch, byte Roof, bool NorthFacing = false, bool UpperStory = false, bool ArchedEntry = false)
{
    public double WallHeight => UpperStory ? 5.52 : Kind switch
    {
        TownBuildingKind.Watchtower => 6.4,
        TownBuildingKind.Bank => 3.9,
        _ => Ashwatch ? 3.55 : 3.89
    };
    public const double Wall = 0.27, DoorWidth = 1.71, DoorHeight = 2.48;
    public const double ArchSpring = DoorHeight - DoorWidth / 2;
    public double EntryHeight(double offset) => ArchedEntry ? ArchSpring +
        Math.Sqrt(Math.Max(0, DoorWidth * DoorWidth / 4 - offset * offset)) : DoorHeight;
    public double RoofRise => Kind == TownBuildingKind.Watchtower ? 1.50 :
        Ashwatch ? Math.Clamp(ChaosCavern.Roof(X, Z) - Floor - WallHeight - 0.035, 0.13, 1.65) : 1.65;
    public double TotalHeight => WallHeight + RoofRise;
    public double RoofHeightAt(double x, double overhang = 0)
    {
        var span = Math.Clamp(Math.Abs(x - X) / (Width / 2 + overhang), 0, 1);
        return WallHeight + RoofRise * (ArchedEntry ? Math.Cos(span * Math.PI / 2) : 1 - span);
    }
    public bool HasInterior => Kind != TownBuildingKind.Watchtower;
    private int Direction => NorthFacing ? -1 : 1;
    public const double UpperRise = 2.56, StairWidth = 1.24;
    public const int StairSteps = 12;
    public double StairLeft => Width / 2 - 1.88;
    public double StairLanding => -Depth / 2 + 1.03;
    public double StairStart => StairLanding + 3.92;
    public double StairStepDepth => (StairStart - StairLanding) / StairSteps;
    public double StepTop(int step) => UpperRise * (step + 1) / StairSteps;
    public TownFurniture LeftFurnishing => new(X + Direction * (-Width / 2 + Wall + 0.59),
        Z + Direction * (-Depth / 2 + 1.07), 0.83, 1.41, 0.69);
    public TownFurniture RightFurnishing => new(X + Direction * (Width / 2 - Wall - 0.49),
        Z + Direction * (-Depth / 2 + 0.76), 0.72, 0.71, 1.45);

    public bool Solid(double x, double y, double z, double margin)
    {
        if (!Contains(x, z, margin))
            return false;
        var floor = Floor;
        var height = y - floor;
        if (height < -0.15 || height > TotalHeight)
            return false;
        if (!HasInterior)
            return true;
        if (height >= WallHeight)
            return !ArchedEntry || height <= RoofHeightAt(x, 0.30) + 0.08;
        var across = Math.Abs(x - X);
        var depth = (z - Z) * Direction;
        var localX = (x - X) * Direction;
        if (UpperStory)
        {
            var step = StairAt(localX, depth, margin * 0.25);
            if (step >= 0 && height <= StepTop(step) && height > StepTop(step) - 0.22)
                return true;
            if (height >= UpperRise - 0.16 && height < UpperRise &&
                (depth <= StairLanding || depth >= StairStart || localX < StairLeft || localX > StairLeft + StairWidth))
                return true;
        }
        if (HasInterior && (WithinFurniture(LeftFurnishing) || WithinFurniture(RightFurnishing)))
            return true;
        return across >= Width / 2 - Wall - margin || depth <= -Depth / 2 + Wall + margin ||
            depth >= Depth / 2 - Wall - margin && (across >= DoorWidth / 2 - margin || height >= EntryHeight(across + margin));

        bool WithinFurniture(TownFurniture furnishing) => height < furnishing.Height &&
            Math.Abs(x - furnishing.X) < furnishing.Width / 2 + margin &&
            Math.Abs(z - furnishing.Z) < furnishing.Depth / 2 + margin;
    }

    public double Floor => Ashwatch ? ChaosCavern.Floor : WorldTerrain.GroundAt(X, Z);
    public double DoorZ => Z + Direction * Depth / 2;

    internal bool KeepImportedVoxel(double x, double y, double z)
    {
        var ahead = (z - DoorZ) * Direction;
        var entrance = Math.Abs(x - X) < DoorWidth / 2 + 0.70 && ahead >= -Wall && ahead <= 2.85;
        return (!Contains(x, z, UpperStory ? 1.28 : 0.40) && !entrance) || y < Floor - 0.15;
    }

    public double Support(double x, double z, double ceiling)
    {
        if (!HasInterior || !Contains(x, z))
            return double.NegativeInfinity;
        var floor = Floor;
        if (UpperStory)
        {
            var across = (x - X) * Direction;
            var depth = (z - Z) * Direction;
            var step = StairAt(across, depth, 0);
            if (step >= 0)
            {
                if (floor + StepTop(step) <= ceiling)
                    return floor + StepTop(step);
            }
            else if (floor + UpperRise <= ceiling)
                return floor + UpperRise;
        }
        return floor + 0.03 <= ceiling ? floor + 0.03 : double.NegativeInfinity;
    }

    private int StairAt(double x, double z, double margin) =>
        x >= StairLeft - margin && x <= StairLeft + StairWidth + margin &&
        z >= StairLanding - margin && z <= StairStart + margin
            ? Math.Clamp((int)((StairStart - z) / StairStepDepth), 0, StairSteps - 1) : -1;

    public bool Contains(double x, double z, double margin = 0) =>
        Math.Abs(x - X) < Width / 2 + margin && Math.Abs(z - Z) < Depth / 2 + margin;
}

public static class TownLayout
{
    public static readonly float BlueBankX = OrderPlan.X(-14.67f), BlueBankZ = OrderPlan.Z(40.925f) - 1.12f;
    public static float OrderMarketX => OrderVendors.MarketX;
    public static float OrderMarketZ => OrderVendors.MarketZ;
    public const float AshBankX = 39.3f, AshBankZ = -18.1f;
    public const float ShrineX = WorldSites.OutlawX + 0.35f, ShrineZ = WorldSites.OutlawZ - 2.65f;
    public const float AshBenchX = 30.9f, AshBenchZ = -23.7f;

    public static TownBuilding WillowbankCabin { get; } = new(6.5f, 3f, 6.85f, 6.20f, TownBuildingKind.House, false, 1, ArchedEntry: true);
    private static readonly TownFurniture[] willowbankBeds =
    [
        new(4.49, 6.49, 1.63, 0.70, 0.47),
        new(8.51, 6.54, 1.82, 0.76, 0.47)
    ];
    public static ReadOnlySpan<TownFurniture> WillowbankBeds => willowbankBeds;
    public static double WillowbankBedBase(TownFurniture bed) => WorldTerrain.GroundAt(bed.X, bed.Z);
    public static bool OnWillowbankBed(TownFurniture bed, double x, double z, double margin = 0) =>
        Math.Abs(x - bed.X) < bed.Width / 2 + margin && Math.Abs(z - bed.Z) < bed.Depth / 2 + margin;

    public static bool InWillowbankGarden(double x, double z, double margin = 0)
    {
        foreach (var bed in WillowbankBeds)
            if (OnWillowbankBed(bed, x, z, margin))
                return true;
        return false;
    }

    public static TownBuilding OrderLonghouse { get; } = new(
        (float)(OrderPlan.CenterX - 45 * TownLandmarks.OrderWidth), (float)(OrderPlan.CenterZ + 25.5 * TownLandmarks.OrderDepth),
        7.75f, 13.25f, TownBuildingKind.House, false, 1, UpperStory: true);

    private static readonly TownBuilding[] buildings =
    [
        OrderVendors.ReagentHall,
        OrderVendors.StewieHouse,
        OrderLonghouse,
        WillowbankCabin,
        new(19.2f, -16.1f, 4.2f, 4.7f, TownBuildingKind.Tavern, true, 3),
        new(19.9f, -23, 4.6f, 5.0f, TownBuildingKind.House, true, 2),
        new(30.9f, -23.1f, 6.8f, 7.4f, TownBuildingKind.Workshop, true, 3),
        new(18.9f, -36.2f, 6.0f, 6.6f, TownBuildingKind.House, true, 3),
        new(38.5f, -50.7f, 7.2f, 7.1f, TownBuildingKind.Tavern, true, 2),

    ];

    public static ReadOnlySpan<TownBuilding> Buildings => buildings;

    public static bool Reserved(double x, double z, double margin = 0) =>
        OrderGeometry.Contains(x, z, margin) || OrderOuterWard.Contains(x, z, margin) || ChaosStairs.Contains(x, z, margin) || OrderPlan.Contains(x, z, margin) ||
        x >= ChaosCavern.Left - margin && x <= ChaosCavern.Right + margin && z >= ChaosCavern.Near - margin && z <= -5.5 + margin;

    public static bool InBlue(double x, double z) => OrderOuterWard.Contains(x, z) || OrderPlan.Contains(x, z);
    public static bool InOrderGuardClaim(double x, double z) =>
        x >= TownLandmarks.OrderX + (3670 - 3781) * TownLandmarks.OrderWidth &&
        x <= TownLandmarks.OrderX + (3916 - 3781) * TownLandmarks.OrderWidth &&
        z >= TownLandmarks.OrderZ + (-2514 + 2399) * TownLandmarks.OrderDepth &&
        z <= TownLandmarks.OrderZ + (-2278 + 2399) * TownLandmarks.OrderDepth;

    public static bool InAsh(double x, double z) => ChaosCavern.Contains(x, z);

    public static bool InBank(double x, double y, double z) =>
        TownBanks.Order.AtCounter(x, y, z) || TownBanks.Chaos.AtCounter(x, y, z) ||
        Near(x, y, z, BlueBankX, BlueBankZ, 2.65);

    public static bool Near(double x, double y, double z, double cx, double cz, double radius) =>
        (x - cx) * (x - cx) + (z - cz) * (z - cz) <= radius * radius &&
        Math.Abs(y - (cx == AshBenchX && cz == AshBenchZ ||
            cx == ShrineX && cz == ShrineZ ? ChaosCavern.Floor : WorldTerrain.GroundAt(cx, cz))) <= 2.3;

    public static bool SolidStructure(double x, double y, double z, double margin = 0)
    {
        if (OrderGeometry.Contains(x, z)) return OrderGeometry.Solid(x, y, z, margin);
        if (OrderGeometry.ReplacesLegacy(x, z)) return false;
        if (z > 0 && (OrderWelcomeHall.Solid(x, y, z, margin) || OrderVendors.Solid(x, y, z, margin)) ||
            ChaosStairs.Solid(x, y, z, margin) || WillowbankCabin.Solid(x, y, z, margin) ||
            PublicCrossing.Solid(x, y, z, margin) || (z > 0 && TownGates.Solid(x, y, z, margin)) || TownBanks.Solid(x, y, z, margin))
            return true;
        foreach (var bed in WillowbankBeds)
            if (OnWillowbankBed(bed, x, z, margin))
            {
                var bottom = WillowbankBedBase(bed);
                if (y >= bottom - 0.12 && y < bottom + bed.Height)
                    return true;
            }
        if (!Reserved(x, z, margin + 1))
            return false;
        if (TownLandmarks.Solid(x, y, z, margin) || (z > 0 ? OrderGarden.Solid(x, y, z, margin) :
            ChaosRelics.Solid(x, y, z, margin)) ||
            z < 0 && Near(x, y, z, ShrineX, ShrineZ - 0.45, 1.02 + margin) &&
            y < ChaosCavern.Floor + 2.55)
            return true;
        foreach (var building in Buildings)
            if (building.Solid(x, y, z, margin))
                return true;
        foreach (var building in OrderOuterWard.Buildings)
            if (building.Solid(x, y, z, margin))
                return true;
        return false;
    }

    public static bool UpperStorySolid(double x, double y, double z, double margin) =>
        OrderLonghouse.Solid(x, y, z, margin) || OrderVendors.ReagentHall.Solid(x, y, z, margin) ||
        OrderVendors.StewieHouse.Solid(x, y, z, margin);

    public static double BuildingSupport(double x, double z, double ceiling)
    {
        if (OrderGeometry.Contains(x, z)) return OrderGeometry.Support(x, z, ceiling);
        if (OrderGeometry.ReplacesLegacy(x, z)) return double.NegativeInfinity;
        var support = double.NegativeInfinity;
        foreach (var bed in WillowbankBeds)
            if (OnWillowbankBed(bed, x, z) && WillowbankBedBase(bed) + bed.Height <= ceiling)
                support = WillowbankBedBase(bed) + bed.Height;
        foreach (var building in Buildings)
            support = Math.Max(support, building.Support(x, z, ceiling));
        foreach (var building in OrderOuterWard.Buildings)
            support = Math.Max(support, building.Support(x, z, ceiling));
        return support;
    }

    public static double FlattenTown(double x, double z, double grade)
    {
        grade = OrderOuterWard.Flatten(x, z, grade);
        var blueEdge = Math.Max(Math.Abs(OrderPlan.PreviousX(x) - 3.5) - 26.5, Math.Abs(OrderPlan.PreviousZ(z) - 43) - 24);
        var blue = 1 - Math.Clamp(blueEdge / 6, 0, 1);
        var skullEdge = Math.Max(Math.Abs(x - ChaosRelics.SkullX) - 4.5, Math.Abs(z - ChaosRelics.SkullZ) - 4.1);
        var skullPlinth = 1 - Math.Clamp(skullEdge / 4.5, 0, 1);
        grade += (0.72 - grade) * blue;
        return grade + (2.6 - grade) * skullPlinth;
    }

    public static string? Paving(double x, double z)
    {
        if (OrderOuterWard.RoadAt(x, z))
            return "#AAA18F";
        if (TownGates.RoadAt(x, z))
            return z >= 0 ? "#B4ADA0" : "#9A817A";
        if (InBlue(x, z))
        {
            var plazaX = x - OrderSpiralWalk.CenterX;
            var plazaZ = z - OrderSpiralWalk.CenterZ;
            var plaza = plazaX * plazaX + plazaZ * plazaZ;
            if (plaza <= 11.05 * 11.05)
                return plaza >= 10.45 * 10.45 ? "#9DA2A3" : "#BCBAAF";
            var sourcePaving = OrderSurface.Color(x, z);
            if (sourcePaving is not null)
                return sourcePaving;
        }
        if (x is > 22 and < 29 && z is > -37.7 and < -32.5)
            return "#9D827D";
        return null;
    }
}
