using System.IO;
using System.Text.Json;

namespace Lostshard.Preview;

internal sealed record ConflictSettings(
    int[] Seeds, int HalfExtent, int ChunkSize, int NearRadius, int FarRadius, double RoadHalfWidth,
    string[] VillageNames, string[] MeadowGrass, string[] HighlandGrass, ConflictStyle? Style = null)
{
    internal static ConflictSettings Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Conflict", "world.json");
        var value = JsonSerializer.Deserialize<ConflictSettings>(File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (value is null || value.Seeds is not { Length: 2 } || value.Seeds[0] == value.Seeds[1] ||
            value.HalfExtent is < 192 or > 8192 || value.ChunkSize is < 16 or > 48 || value.ChunkSize % 4 != 0 ||
            value.NearRadius is < 1 or > 2 || value.FarRadius <= value.NearRadius || value.FarRadius > 5 ||
            value.RoadHalfWidth is < 1.5 or > 3 || value.VillageNames is not { Length: > 0 } ||
            !ValidPalette(value.MeadowGrass, 5) || !ValidPalette(value.HighlandGrass, 5) ||
            value.Style is { } style && (!ValidPalette(style.WayhouseStone, 4) || !ValidPalette(style.WayhouseRoof, 5) ||
                !ValidColor(style.MeadowLight) || !ValidColor(style.HighlandLight) || !ValidColor(style.Moonlight)))
            throw new InvalidDataException("Check the seeds, streaming distances, and palette in Conflict/world.json.");
        return value;
    }

    private static bool ValidPalette(string[]? colors, int count) =>
        colors is { } palette && palette.Length == count && palette.All(ValidColor);

    private static bool ValidColor(string? color) =>
        color is { Length: 7 } && color[0] == '#' && color[1..].All(Uri.IsHexDigit);
}

internal sealed record ConflictStyle(string[] WayhouseStone, string[] WayhouseRoof, string MeadowLight, string HighlandLight,
    string Moonlight);

internal enum ConflictSiteKind { Order, Village, Ruin, Quarry, Portal, PortalExit, Homestead, RemoteVillage, Chaos }

internal readonly record struct ConflictSite(ConflictSiteKind Kind, string Name, double X, double Z)
{
    public double Distance(double x, double z) => Math.Sqrt((x - X) * (x - X) + (z - Z) * (z - Z));
}

internal sealed class ConflictWorld
{
    internal ConflictSettings Settings { get; }
    internal int Seed { get; }
    internal bool Highland { get; }
    internal IReadOnlyList<ConflictSite> Sites { get; }
    internal ConflictSite Portal => Sites[4];
    internal ConflictSite PortalExit => Sites[5];
    internal ConflictSite Homestead => Sites[6];
    internal ConflictSite RemoteVillage => Sites[7];
    internal double HomesteadFloor { get; }
    internal double CrossingZ { get; }
    internal double RiverLevel { get; }
    internal double ForkStart { get; }
    internal double ForkEnd { get; }
    private readonly double riverBend;
    private readonly double riverCenter;
    private readonly double forkSide;
    private readonly double forkWidth;
    internal const double RiverHalfWidth = 2.25;

    internal ConflictWorld(ConflictSettings settings, int seed)
    {
        Settings = settings;
        Seed = seed;
        Highland = Sample(5, 29) < 0.5;
        var side = Sample(6, 3) < 0.5 ? -1 : 1;
        var village = 34 + 17 * Sample(1, 0);
        var ruin = 59 + 12 * Sample(2, 0);
        var quarry = ruin + 11 + 8 * Sample(3, 0);
        var crossing = quarry + 17 + 7 * Sample(4, 0);
        var exit = crossing + 37 + 8 * Sample(0, 7);
        var chaos = exit + 15 + 11 * Sample(7, 0);
        ForkStart = village + 15.2;
        ForkEnd = crossing + 17;
        forkSide = side;
        forkWidth = 24 + Sample(39, 85) * 12;
        var remoteZ = (ForkStart + ForkEnd) * 0.50;
        var remoteX = ForkRoad(remoteZ) ?? Road(remoteZ);
        var villageName = (int)(Sample(3, 6) * settings.VillageNames.Length);
        var remoteName = (villageName + 1 + (int)(Sample(7, 26) * Math.Max(1, settings.VillageNames.Length - 1))) %
            settings.VillageNames.Length;
        riverCenter = village - 11;
        riverBend = Sample(23, 15) * Math.Tau;
        var low = riverCenter - 5;
        var high = riverCenter + 5;
        for (var i = 0; i < 22; i++)
        {
            var mid = (low + high) / 2;
            if (mid < RiverZ(Road(mid))) low = mid;
            else high = mid;
        }
        CrossingZ = (low + high) / 2;
        RiverLevel = NaturalHeight(Road(CrossingZ), CrossingZ) - 0.68;
        Sites =
        [
            Site(ConflictSiteKind.Order, "Order", 0, 0),
            Site(ConflictSiteKind.Village, settings.VillageNames[villageName], village, side * 6),
            Site(ConflictSiteKind.Ruin, "Wayside Ruin", ruin, -side * 6),
            Site(ConflictSiteKind.Quarry, "Exposed Vein", quarry, side * 5),
            Site(ConflictSiteKind.Portal, "Guarded Crossing", crossing, -side * 6),
            Site(ConflictSiteKind.PortalExit, "Ash Road Crossing", exit, side * 6),
            Site(ConflictSiteKind.Homestead, "Open Homestead", village + 10, -side * 10),
            new(ConflictSiteKind.RemoteVillage, settings.VillageNames[remoteName], remoteX + side * 5.4, remoteZ),
            Site(ConflictSiteKind.Chaos, "Chaos", chaos, 0)
        ];
        HomesteadFloor = NaturalHeight(Homestead.X, Homestead.Z);

        ConflictSite Site(ConflictSiteKind kind, string name, double z, double offset) =>
            new(kind, name, Road(z) + offset, z);
    }

    internal int Chunk(double value) => (int)Math.Floor(value / Settings.ChunkSize);
    internal double RiverZ(double x) => riverCenter + Math.Sin(x * 0.062 + riverBend) * 3.7 + Math.Sin(x * 0.13) * 0.72;

    internal bool OnBridge(double x, double z) =>
        Math.Abs(z - CrossingZ) <= 5.15 && Math.Abs(x - Road(z)) <= Settings.RoadHalfWidth + 0.20;

    internal double WalkSurface(double x, double z)
    {
        var ground = Height(x, z);
        if (OnBridge(x, z))
        {
            var taper = 1 - Smooth(Math.Clamp((Math.Abs(z - CrossingZ) - 3.05) / 2.10, 0, 1));
            return Math.Max(ground, Mix(ground, BridgeHeight, taper));
        }
        return Math.Abs(z - RiverZ(x)) < RiverHalfWidth ? Math.Max(ground, RiverLevel - 0.35) : ground;
    }

    internal double BridgeHeight => RiverLevel + 0.68;

    internal double Road(double z)
    {
        const double period = 30;
        var knot = (int)Math.Floor(z / period);
        var t = z / period - knot;
        var generated = Mix(Offset(knot), Offset(knot + 1), Smooth(t));
        return Mix(Offset(0), generated, Smooth((Math.Abs(z) - 5) / 9));
        double Offset(int i) => (Sample(i, 240) - 0.5) * 34;
    }

    internal double? ForkRoad(double z)
    {
        if (z < ForkStart || z > ForkEnd)
            return null;
        var t = (z - ForkStart) / (ForkEnd - ForkStart);
        var sweep = Math.Sin(t * Math.PI);
        return Road(z) + forkSide * forkWidth * sweep * sweep;
    }

    internal double Height(double x, double z)
    {
        var roadX = Road(z);
        var natural = NaturalHeight(x, z);
        var nearest = ForkRoad(z) is { } forkX && Math.Abs(x - forkX) < Math.Abs(x - roadX) ? forkX : roadX;
        var roadBlend = 1 - Smooth((Math.Abs(x - nearest) - 1.5) / 9);
        var height = Mix(natural, NaturalHeight(nearest, z), roadBlend * 0.88);
        foreach (var site in Sites)
        {
            var distance = site.Distance(x, z);
            var siteWeight = 1 - Smooth(Math.Clamp((distance - (site.Kind == ConflictSiteKind.Homestead ? 6.4 : 2.8)) / 7.0, 0, 1));
            if (siteWeight > 0)
                height = Mix(height, NaturalHeight(site.X, site.Z), siteWeight);
        }
        var riverDistance = Math.Abs(z - RiverZ(x));
        var bank = Mix(RiverLevel - 0.95, RiverLevel + 0.48,
            Smooth(Math.Clamp((riverDistance - 0.8) / 2.6, 0, 1)));
        return Mix(bank, height, Smooth(Math.Clamp((riverDistance - 2.55) / 5.1, 0, 1)));
    }

    private double NaturalHeight(double x, double z)
    {
        var ridge = Noise(x / 69, z / 69, 50) * (Highland ? 30 : 17);
        var hills = Noise(x / 26, z / 26, 60) * (Highland ? 7 : 4);
        var detail = Noise(x / 10, z / 10, 75) * 0.85;
        var outsideValley = Smooth((Math.Abs(x - Road(z)) - 18) / 54);
        var distantRidges = Noise(x / 58, z / 77, 420) * outsideValley * (Highland ? 23 : 10);
        return ridge + hills + detail + distantRidges;
    }

    internal double Detail(double x, double z) => Noise(x / 7, z / 7, 500);
    internal double SurfaceGrain(double x, double z) => Noise(x * 1.35, z * 1.35, 530);

    internal double Sample(int x, int z)
    {
        unchecked
        {
            var hash = (uint)Seed ^ ((uint)x * 0x9E3779B9u) ^ ((uint)z * 0x85EBCA6Bu);
            hash ^= hash >> 16;
            hash *= 0x7FEB352Du;
            hash ^= hash >> 15;
            hash *= 0x846CA68Bu;
            return (hash ^ (hash >> 16)) / 4294967296.0;
        }
    }

    private double Noise(double x, double z, int salt)
    {
        var a = (int)Math.Floor(x);
        var b = (int)Math.Floor(z);
        var u = Smooth(x - a);
        var v = Smooth(z - b);
        return Mix(Mix(Sample(a + salt, b), Sample(a + salt + 1, b), u),
            Mix(Sample(a + salt, b + 1), Sample(a + salt + 1, b + 1), u), v);
    }

    private static double Mix(double a, double b, double t) => a + (b - a) * t;
    private static double Smooth(double t)
    {
        t = Math.Clamp(t, 0, 1);
        return t * t * (3 - 2 * t);
    }
}
