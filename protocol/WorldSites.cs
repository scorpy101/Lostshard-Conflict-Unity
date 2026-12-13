namespace Lostshard.Protocol;

public enum Alignment : byte { Lawful, Criminal, Outlaw }
public enum RespawnSite : byte { None, Blue, Outlaw }

public static class WorldSites
{
    public static float BlueX => OrderWelcomeHall.X;
    public static float BlueZ => OrderWelcomeHall.SpawnZ;
    public static TravelPoint BlueSpawn => OrderWelcomeHall.Spawn;
    public const float GuardRange = 5.0f;
    public const float OutlawX = 25f, OutlawZ = -17f;

    public static bool Within(float x, float z, float centerX, float centerZ, float radius) =>
        (x - centerX) * (x - centerX) + (z - centerZ) * (z - centerZ) <= radius * radius;

    public static bool HasPublicClaim(double x, double z) =>
        TownLayout.Reserved(x, z) || TownLayout.WillowbankCabin.Contains(x, z, 0.1) ||
        TownLayout.InWillowbankGarden(x, z) ||
        Within((float)x, (float)z, ClanRules.HillX, ClanRules.HillZ, 3.25f);

    public static bool InWillowbankShelter(double x, double y, double z) =>
        TownLayout.WillowbankCabin.Solid(x, y, z, 0.10);

    public static bool ValidPlotCenter(int cellX, int cellZ)
    {
        if (Math.Abs((long)cellX) > 191 - LandPlot.Radius || Math.Abs((long)cellZ) > 191 - LandPlot.Radius)
            return false;
        var (x, z) = PlotCenter(cellX, cellZ);
        return !Overlaps(BlueX, BlueZ, 5) && !Overlaps(OutlawX, OutlawZ, 5) && !Overlaps(6.5f, 3, 3.5f);

        bool Overlaps(float siteX, float siteZ, float extent)
        {
            var border = PlotMargin + extent;
            return Math.Abs(x - siteX) <= border && Math.Abs(z - siteZ) <= border;
        }
    }

    public static bool PlotSiteReserved(int cellX, int cellZ, double playerX, double playerZ, WildernessLayout wilderness)
    {
        var (x, z) = PlotCenter(cellX, cellZ);
        return !ValidPlotCenter(cellX, cellZ) || TownLayout.Reserved(x, z, PlotMargin) || PublicCrossing.Reserved(x, z, PlotMargin) ||
            TownLayout.InWillowbankGarden(x, z, PlotMargin) ||
            wilderness.Reserved(x, z, PlotMargin) ||
            Within((float)playerX, (float)playerZ, ClanRules.HillX, ClanRules.HillZ, 10.5f);
    }

    private const double PlotMargin = (LandPlot.Radius + 0.5) * WorldBlock.CellSize;

    private static (double X, double Z) PlotCenter(int cellX, int cellZ) =>
        ((cellX + 0.5) * WorldBlock.CellSize, (cellZ + 0.5) * WorldBlock.CellSize);
}
