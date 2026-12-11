using System.IO;
using System.Text.Json;

namespace Lostshard.Preview;

internal sealed record ConflictSettings(
    int[] Seeds, int HalfExtent, int ChunkSize, int NearRadius, int FarRadius, double RoadHalfWidth,
    string[] VillageNames, string[] MeadowGrass, string[] HighlandGrass)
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
            !ValidPalette(value.MeadowGrass) || !ValidPalette(value.HighlandGrass))
            throw new InvalidDataException("Check the seeds, streaming distances, and palette in Conflict/world.json.");
        return value;
    }

    private static bool ValidPalette(string[]? colors) =>
        colors is { Length: 5 } && colors.All(color => color is { Length: 7 } && color[0] == '#' &&
            color.AsSpan(1).ToString().All(Uri.IsHexDigit));
}

internal enum ConflictSiteKind { Order, Village, Ruin, Quarry, Portal, PortalExit, Chaos }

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
        Sites =
        [
            Site(ConflictSiteKind.Order, "Order", 0, 0),
            Site(ConflictSiteKind.Village, settings.VillageNames[(int)(Sample(3, 6) * settings.VillageNames.Length)], village, side * 6),
            Site(ConflictSiteKind.Ruin, "Wayside Ruin", ruin, -side * 6),
            Site(ConflictSiteKind.Quarry, "Exposed Vein", quarry, side * 5),
            Site(ConflictSiteKind.Portal, "Guarded Crossing", crossing, -side * 6),
            Site(ConflictSiteKind.PortalExit, "Ash Road Crossing", exit, side * 6),
            Site(ConflictSiteKind.Chaos, "Chaos", chaos, 0)
        ];

        ConflictSite Site(ConflictSiteKind kind, string name, double z, double offset) =>
            new(kind, name, Road(z) + offset, z);
    }

    internal int Chunk(double value) => (int)Math.Floor(value / Settings.ChunkSize);

    internal double Road(double z)
    {
        const double period = 30;
        var knot = (int)Math.Floor(z / period);
        var t = z / period - knot;
        return Mix(Offset(knot), Offset(knot + 1), Smooth(t));
        double Offset(int i) => (Sample(i, 240) - 0.5) * 34;
    }

    internal double Height(double x, double z)
    {
        var roadX = Road(z);
        var natural = NaturalHeight(x, z);
        var roadBlend = 1 - Smooth(Math.Clamp((Math.Abs(x - roadX) - 1.5) / 9, 0, 1));
        var height = Mix(natural, NaturalHeight(roadX, z), roadBlend * 0.88);
        foreach (var site in Sites)
        {
            var distance = site.Distance(x, z);
            var siteWeight = 1 - Smooth(Math.Clamp((distance - 2.8) / 7.0, 0, 1));
            if (siteWeight > 0)
                height = Mix(height, NaturalHeight(site.X, site.Z), siteWeight);
        }
        return height;
    }

    private double NaturalHeight(double x, double z)
    {
        var ridge = Noise(x / 69, z / 69, 50) * (Highland ? 30 : 17);
        var hills = Noise(x / 26, z / 26, 60) * (Highland ? 7 : 4);
        var detail = Noise(x / 10, z / 10, 75) * 0.85;
        return ridge + hills + detail;
    }

    internal double Detail(double x, double z) => Noise(x / 7, z / 7, 500);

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
    private static double Smooth(double t) => t * t * (3 - 2 * t);
}
