namespace Lostshard.Protocol;

public readonly record struct TerrainCell(int X, int Y, int Z)
{
    public const int MinimumY = -12;
    public const int MaximumY = 37;
    public const double Size = WorldBlock.CellSize;
    public bool IsValid => X is >= -191 and <= 191 && Z is >= -191 and <= 191 && Y is >= MinimumY and <= MaximumY;

    public static int Index(double coordinate) => (int)Math.Floor(coordinate / Size);
    public static TerrainCell At(double x, double y, double z) => new(Index(x), Index(y), Index(z));
}

public static class ExcavationRules
{
    public const float Reach = 5.0f;
    public const double Floor = TerrainCell.MinimumY * TerrainCell.Size;

    public static bool NaturalAt(double x, double y, double z) =>
        WorldTerrain.OnBridge(x, z) && y >= WorldTerrain.BridgeBottom && y <= WorldTerrain.BridgeTop ||
        y <= WorldTerrain.Height(x, z) && !ChaosCavern.IsOpen(x, y, z) && !ChaosStairs.IsOpen(x, y, z);

    public static double MaxNaturalHeight(int x, int z)
    {
        var size = TerrainCell.Size;
        var left = x * size;
        var near = z * size;
        return Math.Max(Math.Max(WorldTerrain.Height(left, near), WorldTerrain.Height(left + size, near)),
            Math.Max(WorldTerrain.Height(left, near + size), WorldTerrain.Height(left + size, near + size)));
    }

    public static bool CanContainTerrain(TerrainCell cell) =>
        cell.IsValid && cell.Y * TerrainCell.Size < MaxNaturalHeight(cell.X, cell.Z);

    public static bool Reserved(TerrainCell cell)
    {
        var x = (float)((cell.X + 0.5) * TerrainCell.Size);
        var z = (float)((cell.Z + 0.5) * TerrainCell.Size);
        return WorldSites.Within(x, z, ClanRules.HillX, ClanRules.HillZ, 3.25f) || TownLayout.Reserved(x, z) || ChaosCavern.Contains(x, z) || WorldSites.Within(x, z, WorldSites.BlueX, WorldSites.BlueZ, 7.5f) ||
            WorldSites.Within(x, z, WorldSites.OutlawX, WorldSites.OutlawZ, 7.5f) ||
            WorldSites.Within(x, z, 6.5f, 3, 4.4f) || PublicCrossing.Reserved(x, z) ||
            TownLayout.InWillowbankGarden(x, z, TerrainCell.Size / 2) ||
            Math.Abs(z - WorldTerrain.River(x)) <= 2.9;
    }
}
