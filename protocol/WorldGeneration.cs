namespace Lostshard.Protocol;

public readonly record struct WorldGeneration(int Seed, byte Version)
{
    public const byte CurrentVersion = 1;
    public bool Valid => this == default || Version == CurrentVersion && Seed != 0;
}

public readonly record struct RuinWall(float Left, float Near, float Right, float Far, float Height);

public readonly record struct WildernessRuin(int Id, string Name, float X, float Z, float Ground, bool FacesEast)
{
    public const float ClaimRadius = 5.0f;
    public const double ArchNear = 1.66, ArchFar = 2.35, ArchSpring = 1.94;
    public const double ArchInner = 1.42, ArchOuter = 1.97;
    public const double AltarZ = -0.84;
    public const float AltarHeight = 0.52f;
    public const float RelicReach = 1.75f;
    private static readonly RuinWall[] walls =
    [
        new(-3.2f, -2.4f, -2.65f, 1.65f, 1.8f),
        new(-3.2f, -2.4f, 0.8f, -1.85f, 2.45f),
        new(0.8f, -2.4f, 2.65f, -1.85f, 1.47f),
        new(2.10f, -2.4f, 2.65f, 0.15f, 2.2f),
        new(2.10f, 0.15f, 2.65f, 1.45f, 1.22f),
        new(-0.42f, -1.18f, 0.42f, -0.50f, AltarHeight)
    ];
    public ReadOnlySpan<RuinWall> Walls => walls;

    public (double X, double Z) LocalToWorld(double x, double z) => FacesEast ? (X + z, Z - x) : (X + x, Z + z);
    public byte GuardianId => (byte)(180 + Id);
    public int RewardGold => Id % 2 == 0 ? 10 : 13;
    public TravelPoint Relic
    {
        get
        {
            var (x, z) = LocalToWorld(0, AltarZ);
            return new((float)x, Ground + AltarHeight + 0.29f, (float)z);
        }
    }

    public bool Solid(double x, double y, double z, double margin = 0)
    {
        if (Math.Abs(x - X) > 4 + margin || Math.Abs(z - Z) > 4 + margin || y < Ground - 1)
            return false;
        var across = FacesEast ? Z - z : x - X;
        var along = FacesEast ? x - X : z - Z;
        if (ArchAt(Math.Max(0, Math.Abs(across) - margin), along, margin) is { } arch &&
            y >= Ground + arch.Bottom - margin && y < Ground + arch.Top + margin)
            return true;
        foreach (var wall in Walls)
            if (across > wall.Left - margin && across < wall.Right + margin &&
                along > wall.Near - margin && along < wall.Far + margin && y < Ground + wall.Height)
                return true;
        return false;
    }

    public double Support(double x, double z, double ceiling)
    {
        if (Math.Abs(x - X) > 4 || Math.Abs(z - Z) > 4)
            return double.NegativeInfinity;
        var across = FacesEast ? Z - z : x - X;
        var along = FacesEast ? x - X : z - Z;
        var top = double.NegativeInfinity;
        if (ArchAt(Math.Abs(across), along, 0) is { } arch && Ground + arch.Top <= ceiling)
            top = Ground + arch.Top;
        foreach (var wall in Walls)
        {
            var height = Ground + wall.Height;
            if (height <= ceiling && across >= wall.Left && across <= wall.Right && along >= wall.Near && along <= wall.Far)
                top = Math.Max(top, height);
        }
        return top;
    }

    private static (double Bottom, double Top)? ArchAt(double x, double z, double margin)
    {
        if (z < ArchNear - margin || z > ArchFar + margin || x >= ArchOuter)
            return null;
        var top = ArchSpring + Math.Sqrt(ArchOuter * ArchOuter - x * x);
        var bottom = x >= ArchInner ? -0.8 : ArchSpring + Math.Sqrt(ArchInner * ArchInner - x * x);
        return (bottom, top);
    }
}

public sealed class WildernessLayout
{
    private readonly WildernessRuin[] ruins;
    public WorldGeneration Generation { get; }
    public ReadOnlySpan<WildernessRuin> Ruins => ruins;
    private readonly Lazy<WildernessTrails> trails;
    public WildernessTrails Trails => trails.Value;

    public WildernessLayout(WorldGeneration generation)
    {
        if (!generation.Valid)
            throw new ArgumentException("Unsupported world generation.", nameof(generation));
        Generation = generation;
        ruins = generation.Version == 0 ? [] : Generate(generation.Seed);
        trails = new Lazy<WildernessTrails>(() => new WildernessTrails(ruins));
    }

    public bool Reserved(double x, double z, double margin = 0)
    {
        foreach (var ruin in ruins)
            if (Math.Abs(x - ruin.X) <= WildernessRuin.ClaimRadius + margin &&
                Math.Abs(z - ruin.Z) <= WildernessRuin.ClaimRadius + margin)
                return true;
        return false;
    }

    public WildernessRuin? RelicWithinReach(TravelPoint player)
    {
        foreach (var ruin in ruins)
        {
            var relic = ruin.Relic;
            if (Math.Abs(relic.Y - player.Y) <= 1.8f &&
                WorldSites.Within(player.X, player.Z, relic.X, relic.Z, WildernessRuin.RelicReach))
                return ruin;
        }
        return null;
    }

    public bool Solid(double x, double y, double z, double margin = 0)
    {
        foreach (var ruin in ruins)
            if (ruin.Solid(x, y, z, margin))
                return true;
        return false;
    }

    public double Support(double x, double z, double ceiling)
    {
        var height = double.NegativeInfinity;
        foreach (var ruin in ruins)
            height = Math.Max(height, ruin.Support(x, z, ceiling));
        return height;
    }

    private static WildernessRuin[] Generate(int seed)
    {
        List<WildernessRuin> sites = [];
        var state = (uint)seed;
        string[] names = ["Mosswatch Ruins", "Kestrel Watch", "Windfall Ruins", "Hollowstone Watch"];
        for (var quadrant = 0; quadrant < names.Length; quadrant++)
        {
            var signX = quadrant % 2 == 0 ? -1 : 1;
            var signZ = quadrant / 2 == 0 ? -1 : 1;
            for (var attempt = 0; attempt < 240; attempt++)
            {
                var x = (60 + Next(64)) * signX + 0.375f;
                var z = (61 + Next(65)) * signZ + 0.375f;
                var ground = WorldTerrain.GroundAt(x, z);
                if (ground <= 0 || WorldSites.HasPublicClaim(x, z) || Math.Abs(WorldTerrain.River(x) - z) < 9 ||
                    !LevelEnough(x, z, ground))
                    continue;
                if (ForestRules.Near(x, z, 4.4).Any())
                    continue;
                sites.Add(new WildernessRuin(quadrant, names[quadrant], x, z, (float)ground, Next(2) == 0));
                break;
            }
        }
        return sites.ToArray();

        int Next(int exclusive)
        {
            // Fixed integer mixing keeps the saved generator stable across runtime upgrades.
            state = unchecked(state + 0x9E3779B9u);
            var value = state;
            value = unchecked((value ^ (value >> 16)) * 0x85EBCA6Bu);
            value = unchecked((value ^ (value >> 13)) * 0xC2B2AE35u);
            return (int)((value ^ (value >> 16)) % (uint)exclusive);
        }

        static bool LevelEnough(double x, double z, double ground)
        {
            for (var dx = -4; dx <= 4; dx += 4)
            for (var dz = -4; dz <= 4; dz += 4)
                if (Math.Abs(WorldTerrain.Height(x + dx, z + dz) - ground) > 0.85)
                    return false;
            return true;
        }
    }
}
