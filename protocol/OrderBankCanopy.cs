namespace Lostshard.Protocol;

public static class OrderBankCanopy
{
    public const int Rows = 17, Columns = 17;
    private static readonly byte[] tiles = Load();

    public static byte Tile(int x, int z) => tiles[z * Columns + x];

    public static bool Covers(double x, double z, TownBank bank)
    {
        var (across, forward) = bank.Local(x, z);
        var sx = (int)Math.Floor((across + TownBank.Width / 2) * Columns / TownBank.Width);
        var sz = (int)Math.Floor((forward + TownBank.Depth / 2) * Rows / TownBank.Depth);
        return sx is >= 0 and < Columns && sz is >= 0 and < Rows && Tile(sx, sz) != 0;
    }

    private static byte[] Load()
    {
        using var stream = typeof(OrderBankCanopy).Assembly.GetManifestResourceStream("Lostshard.Landmarks.OrderBankCanopy")
            ?? throw new InvalidOperationException("Order's original bank canopy is missing.");
        var result = new byte[Rows * Columns];
        using var reader = new BinaryReader(stream);
        while (stream.Position < stream.Length)
        {
            var x = reader.ReadSByte();
            reader.ReadSByte();
            var z = reader.ReadSByte();
            result[z * Columns + x] = reader.ReadByte();
        }
        return result;
    }
}
