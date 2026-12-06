namespace Lostshard.Protocol;

public static class ChaosHall
{
    public const double CenterX = 29.8;
    public const double CenterZ = -20.6;
    public const double DatumY = -3.50;
    public const double CellWidth = 0.62;
    public const double CellHeight = 0.38;

    public static TravelPoint Entry => new(27.1f, (float)ChaosCavern.Floor, -17f);
    public static TravelPoint Landing => AtSource(389, 42, 77);
    public static TravelPoint Smith => AtSource(379, 43, 85);
    public static TravelPoint MagicShop => AtSource(393, 43, 70);

    public static bool Near(TravelPoint point, TravelPoint endpoint, float radius = 1.15f) =>
        Math.Abs(point.Y - endpoint.Y) <= 0.75f &&
        WorldSites.Within(point.X, point.Z, endpoint.X, endpoint.Z, radius);

    private const int SourceX = 388, SourceY = 42, SourceZ = 82;
    private static readonly Dictionary<(int X, int Y, int Z), byte> cells = Load();

    public static TravelPoint AtSource(int x, int y, int z) => new(
        (float)(CenterX + (x - SourceX + 0.5) * CellWidth),
        (float)(DatumY + (y - SourceY) * CellHeight),
        (float)(CenterZ + (z - SourceZ + 0.5) * CellWidth));

    private static Dictionary<(int, int, int), byte> Load()
    {
        using var source = typeof(ChaosHall).Assembly.GetManifestResourceStream("Lostshard.Landmarks.ChaosHall")
            ?? throw new InvalidOperationException("The Chaos hall data are missing.");
        using var reader = new BinaryReader(source);
        var sample = new Dictionary<(int, int, int), byte>();
        while (source.Position < source.Length)
            sample.Add((reader.ReadSByte(), reader.ReadSByte(), reader.ReadSByte()), reader.ReadByte());
        return sample;
    }

    public static IEnumerable<LandmarkVoxel> Shell => cells
        .Where(cell => cell.Value != 0)
        .Select(cell => new LandmarkVoxel(cell.Key.X, cell.Key.Y, cell.Key.Z, cell.Value));

    public static bool IsOpenCell(int x, int y, int z) =>
        cells.TryGetValue((x, y, z), out var material) && material == 0;

    public static bool IsOpen(double x, double y, double z)
    {
        if (x < 18 || x > 42 || y < -4.3 || y >= 1.82 || z < -30 || z > -8.5)
            return false;
        return IsOpenCell(HorizontalIndex(x, CenterX), VerticalIndex(y), HorizontalIndex(z, CenterZ));
    }

    public static bool TryFloor(double x, double z, double ceiling, out double floor)
    {
        floor = 0;
        if (!IsOpen(x, ceiling, z) && !IsOpen(x, ceiling - 0.45, z))
            return false;
        var ix = HorizontalIndex(x, CenterX);
        var iz = HorizontalIndex(z, CenterZ);
        var row = VerticalIndex(ceiling);
        while (!IsOpenCell(ix, row, iz))
            row--;
        while (IsOpenCell(ix, row - 1, iz))
            row--;
        floor = DatumY + row * CellHeight;
        return true;
    }

    private static int HorizontalIndex(double value, double center) =>
        (int)Math.Floor((value - center) / CellWidth);

    private static int VerticalIndex(double value) =>
        (int)Math.Floor((value - DatumY) / CellHeight);
}
