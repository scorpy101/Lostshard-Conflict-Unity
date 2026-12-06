namespace Lostshard.Protocol;

public enum SkullStone : byte { Air, Bone, Weathered, Socket, Tooth, Seam }

public static class ChaosRelics
{
    public const double SkullX = 25.5, SkullZ = -38.1, SkullCell = 0.26;
    public const int SkullHalfWidth = 24, SkullHalfDepth = 23, SkullRows = 39;
    public const double CakeTreeX = 37.9, CakeTreeZ = -39.9;
    public static double SkullBase { get; } = WorldTerrain.GroundAt(SkullX, SkullZ) - 0.85;

    public static SkullStone SkullMaterial(int column, int row, int depth)
    {
        var x = Math.Abs(column) * SkullCell;
        var y = (row + 0.5) * SkullCell;
        var z = depth * SkullCell;
        var vault = Ellipsoid(x, y - 5.55, z + 0.65, 5.9, 4.5, 5.05);
        var face = Ellipsoid(x, y - 4.85, z - 2.55, 4.9, 3.05, 2.60);
        var cheek = Ellipsoid(x - 3.53, y - 3.39, z - 2.32, 1.58, 1.52, 2.64);
        var jaw = Ellipsoid(x - 3.21, y - 1.40, z - 0.10, 1.22, 1.65, 4.12);
        var chin = Ellipsoid(x - 2.87, y - 0.62, z - 3.5, 1.28, 0.81, 1.13);
        var toothLine = 4.38 - x * x * 0.105;
        var tooth = x < 3.4 && Math.Abs(z - toothLine) < 0.30 &&
            (y > 3.15 + (Math.Abs(column) % 3) * 0.14 && y < 4.05 ||
             x > 1.75 && y is > 0.75 and < 1.51);
        if (!vault && !face && !cheek && !jaw && !chin && !tooth)
            return SkullStone.Air;

        var stair = ChaosStairs.Skull;
        var worldZ = SkullZ + z;
        var throat = x < 1.85 + (z > 2.3 ? 0.28 : 0) &&
            SkullBase + y <= stair.HeightAt(worldZ) + RefugeStair.Headroom + 0.45;
        var openMouth = Ellipsoid(x, y - 1.95, z - 3.23, 2.80, 1.3, 3.65);
        var eyeY = y - 5.76 - (x - 2.22) * 0.19;
        var eye = Ellipsoid(x - 2.25, eyeY, z - 4.62, 1.57, 1.22, 2.05);
        var nose = Ellipsoid(x, y - 4.25, z - 4.65, 0.80, 0.98, 1.46) &&
            x < 0.46 + (4.9 - y) * 0.31;
        if (throat || openMouth && !tooth || eye || nose)
            return SkullStone.Air;
        if (tooth)
            return SkullStone.Tooth;
        if (z is > 2.12 and < 4.26 && Ellipsoid(x - 2.25, eyeY, z - 4.62, 1.74, 1.47, 2.57) ||
            z is > 2.64 and < 4.25 && Ellipsoid(x, y - 4.25, z - 4.65, 0.99, 1.14, 2.04) ||
            z < 2.8 && Math.Abs(x - 1.96) < 0.58 && y < 3.10)
            return SkullStone.Socket;
        if (y > 6.4 && Math.Abs(column - (row - 23) / 3 - depth % 5 / 2) <= 1 &&
            z > 1.5 && y > 6.6 + (4.0 - z) * 0.66)
            return SkullStone.Seam;
        return Math.Abs(column * 13 + row * 7 + depth * 11) % 17 < 3 || y < 2.0
            ? SkullStone.Weathered : SkullStone.Bone;
    }

    public static bool Solid(double x, double y, double z, double margin)
    {
        if (Math.Abs(x - CakeTreeX) < 0.47 + margin && Math.Abs(z - CakeTreeZ) < 0.50 + margin &&
            y >= ChaosCavern.Floor && y < ChaosCavern.Floor + 4.8)
            return true;
        if (Math.Abs(x - SkullX) > (SkullHalfWidth + 0.5) * SkullCell + margin ||
            Math.Abs(z - SkullZ) > (SkullHalfDepth + 0.5) * SkullCell + margin || y < SkullBase)
            return false;
        var row = (int)Math.Floor((y - SkullBase) / SkullCell);
        if (row >= SkullRows)
            return false;
        var left = CellAt(x - SkullX - margin);
        var right = CellAt(x - SkullX + margin);
        var near = CellAt(z - SkullZ - margin);
        var far = CellAt(z - SkullZ + margin);
        for (var column = left; column <= right; column++)
        for (var depth = near; depth <= far; depth++)
            if (SkullMaterial(column, row, depth) != SkullStone.Air)
                return true;
        return false;
    }

    private static int CellAt(double delta) => (int)Math.Floor(delta / SkullCell + 0.5);

    private static bool Ellipsoid(double x, double y, double z, double width, double height, double depth) =>
        x * x / (width * width) + y * y / (height * height) + z * z / (depth * depth) <= 1;
}
