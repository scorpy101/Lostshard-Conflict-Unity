namespace Lostshard.Protocol;

public static class OrderSurface
{
    private const int Radius = 76;
    private const int Size = Radius * 2 + 1;
    private static readonly (sbyte Height, byte Material)[] surface = Load();

    private static (sbyte Height, byte Material)[] Load()
    {
        using var resource = typeof(OrderSurface).Assembly.GetManifestResourceStream("Lostshard.Landmarks.OrderSurface")
            ?? throw new InvalidOperationException("Order's source paving is missing.");
        using var reader = new BinaryReader(resource);
        var result = new (sbyte, byte)[Size * Size];
        while (resource.Position < resource.Length)
        {
            var x = reader.ReadSByte();
            var y = reader.ReadSByte();
            var z = reader.ReadSByte();
            result[(z + Radius) * Size + x + Radius] = (y, reader.ReadByte());
        }
        return result;
    }

    internal static bool CoveredByGround(LandmarkVoxel voxel) =>
        At(voxel.X, voxel.Z) is { Material: > 0 } paving &&
        voxel.Y <= paving.Height && voxel.Material is 13 or 14 or 15 or 16 or 17 or 19;

    internal static string? Color(double x, double z)
    {
        var sx = (int)Math.Floor((x - TownLandmarks.OrderX) / TownLandmarks.OrderWidth);
        var sz = (int)Math.Floor((z - TownLandmarks.OrderZ) / TownLandmarks.OrderDepth);
        var swatch = (sx * 31 + sz * 13) & 3;
        return At(sx, sz).Material switch
        {
            12 => swatch == 0 ? "#9DA19B" : "#A5A9A1",
            13 or 14 or 15 => "#9BA4A3",
            16 or 17 or 50 => swatch == 0 ? "#BCBAB1" : "#C0BFB5",
            19 => "#87927B",
            22 => "#A4876A",
            47 or 48 => "#A39A86",
            49 => "#B7AA90",
            _ => null
        };
    }

    private static (sbyte Height, byte Material) At(int x, int z) =>
        Math.Abs(x) > Radius || Math.Abs(z) > Radius ? default : surface[(z + Radius) * Size + x + Radius];
}
