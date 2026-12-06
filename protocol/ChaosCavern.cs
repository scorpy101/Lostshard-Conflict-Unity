namespace Lostshard.Protocol;

public readonly record struct ChaosPassage(TravelPoint Cavern, TravelPoint Surface, string Name);
public readonly record struct ChaosPillar(double X, double Z, double Radius);

public static class ChaosCavern
{
    public const double Left = 7, Right = 55, Near = -57, Far = -9, Floor = -8.2;
    public const double Ceiling = -4.35;

    public static TravelPoint Spawn => new(WorldSites.OutlawX, (float)Floor, WorldSites.OutlawZ);
    public static ChaosPassage Skull { get; } = new(
        new TravelPoint((float)ChaosRelics.SkullX, (float)Floor, -53.0f),
        Outside(ChaosStairs.Skull), "Skull Gate");
    public static ChaosPassage Back { get; } = new(
        new TravelPoint(47.65f, (float)Floor, -10.875f),
        Outside(ChaosStairs.Back), "Back Passage");

    private static readonly ChaosPillar[] pillars =
    [
        new(15.1, -42.8, 1.55), new(20.0, -41.3, 1.1), new(37.4, -46.8, 1.3),
        new(41.5, -34.0, 1.05), new(17.1, -28.5, 1.15), new(32.6, -22.1, 0.95),
        new(49.2, -37.3, 1.35), new(12.3, -18.2, 1.35), new(49.9, -26.5, 1.2)
    ];
    public static ReadOnlySpan<ChaosPillar> Pillars => pillars;

    public static bool Contains(double x, double z) => x > Left && x < Right && z > Near && z < Far;

    public static double Roof(double x, double z) => z < -33 && x is > 12 and < 50 ? -1.1 : Ceiling;

    public static bool IsOpen(double x, double y, double z)
    {
        if (!Contains(x, z) || y <= Floor || y >= Roof(x, z))
            return false;
        foreach (var pillar in pillars)
            if (WorldSites.Within((float)x, (float)z, (float)pillar.X, (float)pillar.Z, (float)pillar.Radius))
                return false;
        return true;
    }

    public static bool TryFloor(double x, double z, double ceiling, out double floor)
    {
        floor = Floor;
        return ceiling >= Floor && ceiling - 0.4 < Roof(x, z) && Contains(x, z);
    }

    public static bool TryPassage(TravelPoint point, out TravelPoint destination, out string? name)
    {
        if (TryPassage(point, Skull, out destination))
        {
            name = Skull.Name;
            return true;
        }
        if (TryPassage(point, Back, out destination))
        {
            name = Back.Name;
            return true;
        }
        name = null;
        return false;
    }

    private static bool TryPassage(TravelPoint point, ChaosPassage passage, out TravelPoint destination)
    {
        destination = ChaosHall.Near(point, passage.Cavern, 1.45f) ? passage.Surface : passage.Cavern;
        return ChaosHall.Near(point, passage.Cavern, 1.45f) || ChaosHall.Near(point, passage.Surface, 1.45f);
    }

    private static TravelPoint Outside(RefugeStair stair)
    {
        var (x, z) = stair.Point(stair.Exit + 0.18, stair.Center);
        return new TravelPoint((float)x, (float)WorldTerrain.GroundAt(x, z), (float)z);
    }
}
