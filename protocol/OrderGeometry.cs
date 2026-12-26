namespace Lostshard.Protocol;

// Conservative quarter-metre collision columns exported from the authored solid meshes.
// This replaces the old voxel town for placement/teleport checks; no save data is removed.
public static class OrderGeometry
{
    public const double CenterX = 2.5, CenterZ = 44.3, Ground = .72;
    public static bool Contains(double x, double z, double margin = 0) =>
        Math.Abs(x - CenterX) <= 47 + margin && Math.Abs(z - CenterZ) <= 47 + margin;
    public static bool ReplacesLegacy(double x, double z) => Math.Abs(x - CenterX) <= 90 && z >= -2.7 && z <= 116;
    public static double Flatten(double x, double z, double height)
    {
        var edge = Math.Max(Math.Abs(x - CenterX), Math.Abs(z - CenterZ)) - 44;
        var amount = 1 - Math.Clamp(edge / 4, 0, 1);
        return height + (Ground - height) * amount;
    }
    private sealed class Grid
    {
        internal readonly float X, Z, Y, Step;
        internal readonly int Width, Depth, Height, Stride;
        internal readonly byte[] Bits;
        internal Grid()
        {
            using var stream = typeof(OrderGeometry).Assembly.GetManifestResourceStream("Lostshard.Landmarks.order-authored-collision")
                ?? throw new InvalidOperationException("Authored Order collision resource is missing.");
            using var reader = new BinaryReader(stream);
            if (reader.ReadInt32() != 0x3144524F) throw new InvalidDataException("Authored Order collision header.");
            X = reader.ReadSingle(); Z = reader.ReadSingle(); Y = reader.ReadSingle(); Step = reader.ReadSingle();
            Width = reader.ReadInt32(); Depth = reader.ReadInt32(); Height = reader.ReadInt32(); Stride = (Height + 7) / 8;
            Bits = reader.ReadBytes(Width * Depth * Stride);
            if (Bits.Length != Width * Depth * Stride) throw new InvalidDataException("Authored Order collision length.");
        }
        internal bool Cell(int x, int z, int y) => x >= 0 && x < Width && z >= 0 && z < Depth && y >= 0 && y < Height &&
            (Bits[(x * Depth + z) * Stride + y / 8] & (1 << (y % 8))) != 0;
    }
    private static readonly Lazy<Grid> Data = new(() => new Grid());
    private static readonly Lazy<Dictionary<(int X,int Z), List<(float Bottom,float Top)>>> Decor = new(() =>
    {
        using var stream = typeof(OrderGeometry).Assembly.GetManifestResourceStream("Lostshard.Landmarks.order-decor-collision")
            ?? throw new InvalidOperationException("Authored Order decoration collision is missing.");
        using var reader = new BinaryReader(stream);
        var result = new Dictionary<(int,int),List<(float,float)>>();
        var count = reader.ReadInt32();
        for(var i=0;i<count;i++)
        {
            var key=(reader.ReadInt32(),reader.ReadInt32()); var span=(reader.ReadSingle(),reader.ReadSingle());
            if(!result.TryGetValue(key,out var list)) result[key]=list=[];
            list.Add(span);
        }
        return result;
    });
    public static bool Solid(double x, double y, double z, double margin = 0)
    {
        if (!Contains(x, z, margin)) return false;
        for(var ix=(int)Math.Floor((x-margin)*4);ix<=(int)Math.Floor((x+margin)*4);ix++)
        for(var iz=(int)Math.Floor((z-margin)*4);iz<=(int)Math.Floor((z+margin)*4);iz++)
            if(Decor.Value.TryGetValue((ix,iz),out var spans) && spans.Any(s => y+margin>=s.Bottom && y-margin<=s.Top)) return true;
        var g = Data.Value;
        var x0 = (int)Math.Floor((x - margin - g.X) / g.Step); var x1 = (int)Math.Floor((x + margin - g.X) / g.Step);
        var z0 = (int)Math.Floor((z - margin - g.Z) / g.Step); var z1 = (int)Math.Floor((z + margin - g.Z) / g.Step);
        var y0 = (int)Math.Floor((y - margin - g.Y) / g.Step); var y1 = (int)Math.Floor((y + margin - g.Y) / g.Step);
        for (var ix = x0; ix <= x1; ix++) for (var iz = z0; iz <= z1; iz++) for (var iy = y0; iy <= y1; iy++)
            if (g.Cell(ix, iz, iy)) return true;
        return false;
    }
    public static double Support(double x, double z, double ceiling)
    {
        if (!Contains(x, z)) return double.NegativeInfinity;
        var support = double.NegativeInfinity;
        if(Decor.Value.TryGetValue(((int)Math.Floor(x*4),(int)Math.Floor(z*4)),out var spans))
            foreach(var span in spans) if(span.Top<=ceiling+.01) support=Math.Max(support,span.Top);
        var g = Data.Value;
        var ix = (int)Math.Floor((x - g.X) / g.Step); var iz = (int)Math.Floor((z - g.Z) / g.Step);
        var top = Math.Min(g.Height - 1, (int)Math.Floor((ceiling - g.Y) / g.Step));
        for (var y = top; y >= 0; y--)
            if (g.Cell(ix, iz, y)) return Math.Max(support,Math.Min(ceiling, g.Y + (y + 1) * g.Step));
        return support;
    }
}
