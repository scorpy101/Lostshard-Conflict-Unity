namespace Lostshard.Protocol;

public static class OrderGarden
{
    private static readonly (int X, int Z, double Scale)[] nativeTrees =
    [
        (-57, -53, 1.08), (-47, -56, 0.93), (-27, -46, 0.94),
        (-45, 1, 1.26), (-38, -23, 1.01), (-23, -7, 0.98),
        (15, -22, 1.06), (37, -8, 1.10), (39, 6, 1.06),
        (24, 15, 1.15), (-13, 25, 1.10), (-49, 48, 1.07),
        (34, 48, 1.13), (52, -44, 1.02)
    ];

    private static readonly (double X, double Z, double Scale)[] trees = nativeTrees.Select(tree =>
        (TownLandmarks.OrderX + (tree.X + 0.5) * TownLandmarks.OrderWidth -
            (tree is { X: -52, Z: 5 } ? 1.95 : 0),
         TownLandmarks.OrderZ + (tree.Z + 0.5) * TownLandmarks.OrderDepth, tree.Scale))
        .Where(tree => !TownBanks.Order.Covers(tree.Item1, tree.Item2, 2.15) &&
            !TownBanks.Order.EntranceApproach(tree.Item1, tree.Item2, 1.65) &&
            !TownLayout.OrderLonghouse.Contains(tree.Item1, tree.Item2, 1.3))
        .ToArray();
    public static ReadOnlySpan<(double X, double Z, double Scale)> Trees => trees;

    internal static bool KeepVoxel(LandmarkVoxel voxel)
    {
        if (voxel.Material is not (31 or 32))
            return true;
        var radius = voxel.Material == 31 ? 1 : 3;
        foreach (var (x, z, _) in nativeTrees)
            if (Math.Abs(voxel.X - x) <= radius && Math.Abs(voxel.Z - z) <= radius)
                return false;
        return voxel.Material != 32;
    }

    internal static bool Solid(double x, double y, double z, double margin)
    {
        foreach (var tree in Trees)
        {
            var radius = tree.Scale * 0.50 + margin;
            var dx = x - tree.X;
            var dz = z - tree.Z;
            if (dx * dx + dz * dz < radius * radius)
            {
                var height = y - WorldTerrain.GroundAt(tree.X, tree.Z);
                if (height >= -0.15 && height <= tree.Scale * 5.25)
                    return true;
            }
        }
        return false;
    }
}
