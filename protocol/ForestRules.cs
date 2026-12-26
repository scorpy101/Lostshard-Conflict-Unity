using System.Numerics;

namespace Lostshard.Protocol;

public readonly record struct ForestTree(ushort Id, double X, double Z, double Size)
{
    public double Y => WorldTerrain.Height(X, Z);
    public double Radius => 0.43 * Size;
    public double UpperCut => 1.65 * Size;
    public double TrunkHeight => 4.7 * Size;
}

public readonly record struct TreeState(ushort Id, byte Lower, byte Upper, bool LowerDrop, bool UpperDrop)
{
    public const byte Felled = 7;
    public bool IsBaseFelled => Lower == Felled;
    public bool IsTopFelled => Upper == Felled || IsBaseFelled;
    public int Timber(bool upper) => upper ? 3 : Upper == Felled ? 2 : 5;
    public byte Encode() => (byte)(Lower | Upper << 3 | (LowerDrop ? 64 : 0) | (UpperDrop ? 128 : 0));
    public static TreeState Decode(ushort id, byte value) =>
        new(id, (byte)(value & 7), (byte)((value >> 3) & 7), (value & 64) != 0, (value & 128) != 0);
}

public readonly record struct TreeHit(ForestTree Tree, bool Upper, float Distance);

public static class ForestRules
{
    public const int ChunkSize = 24;
    public const int TreeCapacity = 12 * 12 * 11 + 64;
    public const float ChopReach = 4.5f;
    public const float HandReach = 3.15f;
    public const float LootReach = 2.6f;
    public const int ChopStrength = 6;
    public const int RecoveryMs = 90_000;

    private static readonly (int X, int Z)[] landmarkTrees =
    [
        (-16,-7), (-13,-4), (-10,-13), (-7,-9), (-5,-14), (-4,3), (-2,7),
        (-1,-7), (2,-12), (7,-7), (11,-10), (13,-5), (15,-3),
        (19,-8), (18,2), (22,4), (16,7), (12,1), (13,8),
        (-13,2), (-9,5), (-16,6), (-1,18), (12,19), (20,19)
    ];
    private static readonly (double X, double Z, double Size)[] chaosRidgeTrees =
    [
        (11.2, -38.3, 1.05), (9.2, -41.6, 0.87), (11.8, -44.0, 1.20), (15.5, -46.9, 1.31),
        (16.8, -43.1, 0.81), (19.8, -48.0, 0.92), (13.3, -50.0, 1.02), (18.1, -52.7, 1.24),
        (32.3, -49.3, 0.83), (34.7, -45.8, 1.16), (38.4, -47.6, 1.30), (39.4, -42.5, 0.88),
        (43.4, -45.5, 1.17), (46.3, -47.9, 0.96), (46.0, -40.2, 1.15), (48.7, -39.8, 0.78),
        (43.5, -36.0, 1.10), (48.1, -35.4, 1.01), (51.7, -38.6, 0.86)
    ];
    private static readonly Dictionary<(int X, int Z), ForestTree[]> chunks = MakeForest();

    public static (int X, int Z) ChunkAt(double x, double z) =>
        ((int)Math.Floor(x / ChunkSize), (int)Math.Floor(z / ChunkSize));

    public static ReadOnlySpan<ForestTree> InChunk((int X, int Z) chunk) =>
        chunks.GetValueOrDefault(chunk) ?? [];

    public static IEnumerable<ForestTree> Near(double x, double z, double radius)
    {
        var (minX, minZ) = ChunkAt(x - radius, z - radius);
        var (maxX, maxZ) = ChunkAt(x + radius, z + radius);
        for (var cx = minX; cx <= maxX; cx++)
        for (var cz = minZ; cz <= maxZ; cz++)
            if (chunks.TryGetValue((cx, cz), out var trees))
                foreach (var tree in trees)
                    if (Math.Abs(tree.X - x) <= radius && Math.Abs(tree.Z - z) <= radius)
                        yield return tree;
    }

    public static TreeHit? Aim(Vector3 origin, Vector3 forward, IReadOnlyDictionary<ushort, TreeState> states,
        float reach = ChopReach)
    {
        TreeHit? closest = null;
        foreach (var tree in Near(origin.X, origin.Z, reach + 1))
        {
            var state = states.GetValueOrDefault(tree.Id);
            if (state.IsBaseFelled)
                continue;
            var endHeight = state.IsTopFelled ? tree.UpperCut : tree.TrunkHeight;
            var distance = TrunkHit(tree, endHeight, origin, forward, reach);
            if (distance >= (closest?.Distance ?? reach))
                continue;
            var hitHeight = origin.Y + distance * forward.Y - tree.Y;
            closest = new TreeHit(tree, !state.IsTopFelled && hitHeight >= tree.UpperCut, distance);
        }
        return closest;
    }

    private static float TrunkHit(ForestTree tree, double height, Vector3 origin, Vector3 forward, float reach)
    {
        var offsetX = origin.X - tree.X;
        var offsetZ = origin.Z - tree.Z;
        var radius = tree.Radius + 0.06;
        var a = forward.X * forward.X + forward.Z * forward.Z;
        if (a < 0.0001f)
            return reach;
        var halfB = offsetX * forward.X + offsetZ * forward.Z;
        var determinant = halfB * halfB - a * (offsetX * offsetX + offsetZ * offsetZ - radius * radius);
        if (determinant < 0)
            return reach;
        var near = Math.Max(0.05, (-halfB - Math.Sqrt(determinant)) / a);
        var far = Math.Min(reach, (-halfB + Math.Sqrt(determinant)) / a);
        if (Math.Abs(forward.Y) > 0.0001)
        {
            var bottom = (tree.Y - origin.Y) / forward.Y;
            var top = (tree.Y + height - origin.Y) / forward.Y;
            near = Math.Max(near, Math.Min(bottom, top));
            far = Math.Min(far, Math.Max(bottom, top));
        }
        else if (origin.Y < tree.Y || origin.Y > tree.Y + height)
            return reach;
        return near <= far ? (float)near : reach;
    }

    public static Vector3 DropPosition(ForestTree tree, bool upper)
    {
        var angle = tree.Id * 2.39996323;
        var distance = upper ? 1.45 : 0.72;
        var x = tree.X + Math.Cos(angle) * distance;
        var z = tree.Z + Math.Sin(angle) * distance;
        return new Vector3((float)x, (float)WorldTerrain.GroundAt(x, z), (float)z);
    }

    public static (ForestTree Tree, bool Upper)? NearbyDrop(double x, double y, double z,
        IReadOnlyDictionary<ushort, TreeState> states)
    {
        var origin = new Vector3((float)x, (float)y, (float)z);
        var best = LootReach * LootReach;
        (ForestTree, bool)? result = null;
        foreach (var tree in Near(x, z, LootReach + 1.5))
        {
            var state = states.GetValueOrDefault(tree.Id);
            if (state.LowerDrop)
                Consider(tree, upper: false);
            if (state.UpperDrop)
                Consider(tree, upper: true);
        }
        return result;

        void Consider(ForestTree tree, bool upper)
        {
            var distance = Vector3.DistanceSquared(origin, DropPosition(tree, upper));
            if (distance >= best)
                return;
            best = distance;
            result = (tree, upper);
        }
    }

    public static bool BlocksBody(double x, double y, double z, IReadOnlyDictionary<ushort, TreeState> states)
    {
        foreach (var tree in Near(x, z, 1))
        {
            var state = states.GetValueOrDefault(tree.Id);
            if (state.IsBaseFelled)
                continue;
            var radius = tree.Radius + 0.23;
            if ((tree.X - x) * (tree.X - x) + (tree.Z - z) * (tree.Z - z) < radius * radius &&
                y + 1.25 > tree.Y && y < tree.Y + (state.IsTopFelled ? tree.UpperCut : tree.TrunkHeight))
                return true;
        }
        return false;
    }

    private static bool OriginalTownFootprint(double x, double z, double buffer) =>
        x >= -23 - buffer && x <= 30 + buffer && z >= 19.75 - buffer && z <= 68 + buffer ||
        x >= 12 - buffer && x <= 49 + buffer && z >= -44 - buffer && z <= -5.5 + buffer;

    private static Dictionary<(int X, int Z), ForestTree[]> MakeForest()
    {
        var generated = new List<ForestTree>();
        ushort id = 0;
        foreach (var node in SurvivalRules.Nodes)
            if (node.Kind == ResourceKind.Timber)
                generated.Add(new ForestTree(id++, node.X, node.Z, 0.70));

        var landmarkRandom = new Random(31);
        foreach (var (x, z) in landmarkTrees)
            generated.Add(new ForestTree(id++, x, z, 0.85 + landmarkRandom.NextDouble() * 0.48));

        var firstProceduralTree = id;
        for (var cx = -6; cx < 6; cx++)
        for (var cz = -6; cz < 6; cz++)
        {
            var random = new Random(cx * 9301 + cz * 49297 + 233);
            for (var i = 0; i < 11; i++)
            {
                var x = cx * ChunkSize + 1 + random.NextDouble() * (ChunkSize - 2);
                var z = cz * ChunkSize + 1 + random.NextDouble() * (ChunkSize - 2);
                if (OriginalTownFootprint(x, z, 2) || WorldSites.Within((float)x, (float)z, ClanRules.HillX, ClanRules.HillZ, 6) ||
                    Math.Abs(z - WorldTerrain.River(x)) <= 2.8 || Math.Abs(x) <= 5 ||
                    (Math.Abs(x) <= 21 && Math.Abs(z) <= 19))
                    continue;
                var size = 0.8 + 0.46 * random.NextDouble();
                if (generated.Any(tree => Math.Abs(tree.X - x) < 2.1 && Math.Abs(tree.Z - z) < 2.1))
                    continue;
                generated.Add(new ForestTree(id++, x, z, size));
            }
        }
        // These reserved IDs leave existing tree damage and drops associated with their original trees.
        for (var index = 0; index < chaosRidgeTrees.Length; index++)
        {
            var (x, z, size) = chaosRidgeTrees[index];
            if (generated.Any(tree => Math.Abs(tree.X - x) < 2.1 && Math.Abs(tree.Z - z) < 2.1))
                continue;
            generated.Add(new ForestTree((ushort)(TreeCapacity - 32 + index), x, z, size));
        }
        // Saves identify a felled tree by its generated ID. Filter newly developed land after generating those IDs.
        return generated.Where(tree => !OrderGeometry.Contains(tree.X, tree.Z, 1) && !OrderOuterWard.ReplacesTree(tree.X, tree.Z) &&
            !ChaosStairs.Contains(tree.X, tree.Z, 0.85) &&
            !TownBanks.Order.Covers(tree.X, tree.Z, 2.15) &&
            !TownBanks.Order.EntranceApproach(tree.X, tree.Z, 1.65) &&
            (tree.Id < firstProceduralTree || !OrderPlan.Contains(tree.X, tree.Z, 1.4)))
            .GroupBy(tree => ChunkAt(tree.X, tree.Z)).ToDictionary(group => group.Key, group => group.ToArray());
    }
}
