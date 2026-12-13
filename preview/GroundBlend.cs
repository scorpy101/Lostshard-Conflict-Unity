using System.Collections.Concurrent;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private const int GroundTextureSize = 128;
    private readonly ConcurrentDictionary<(WorldGeneration World, int X, int Z), Material> groundMaterials = [];

    private static Material MakeGroundBlend(int startX, int startZ, float[]? shadows, WildernessTrails trails,
        CancellationToken token = default)
    {
        const int size = GroundTextureSize;
        var pixels = new byte[size * size * 4];
        for (var row = 0; row < size; row++)
        {
            token.ThrowIfCancellationRequested();
            for (var column = 0; column < size; column++)
            {
                var u = column / (double)(size - 1);
                var v = row / (double)(size - 1);
                var x = startX + u * ChunkSize;
                var z = startZ + v * ChunkSize;
                var color = GroundTint(x, z, trails);
                var texture = Math.Sin(x * 4.4 - z * 4.3) * Math.Cos(z * 7.1 + x * 2.6) * 0.071 +
                    Math.Sin(x * 15.1 + z * 13.4) * Math.Cos(z * 12.6 - x * 14.2) * 0.052;
                var shade = 1 + texture - 0.21 * SampleGroundShadow(shadows, u, v);
                var pixel = (row * size + column) * 4;
                pixels[pixel] = Channel(color.B, shade);
                pixels[pixel + 1] = Channel(color.G, shade);
                pixels[pixel + 2] = Channel(color.R, shade);
                pixels[pixel + 3] = 255;
            }
        }
        var bitmap = BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgra32, null, pixels, size * 4);
        var material = new DiffuseMaterial(new ImageBrush(bitmap));
        material.Freeze();
        return material;

        static byte Channel(byte channel, double shade) => (byte)Math.Clamp(channel * shade, 0, 255);
    }

    private static Point GroundTextureCoordinate(Point3D point, int startX, int startZ)
    {
        // Sample the border texel centers so adjoining textures share the same world sample.
        const double span = (GroundTextureSize - 1d) / (GroundTextureSize * ChunkSize);
        const double inset = 0.5 / GroundTextureSize;
        return new(inset + (point.X - startX) * span, inset + (point.Z - startZ) * span);
    }

    private static Color GroundTint(double x, double z, WildernessTrails trails)
    {
        var meadow = Math.Sin(x * 0.28 + z * 0.16) + Math.Cos(z * 0.32 - x * 0.20);
        var ash = ChaosHighlands.AshCover(x, z);
        var grass = Blend(Color.FromRgb(122, 145, 75), Color.FromRgb(165, 163, 80), GroundFade(-0.22, 1.15, meadow));
        grass = Blend(grass, Color.FromRgb(115, 119, 78), GroundFade(0.23, 0.52, ash));

        const double sample = 0.65;
        var across = TerrainHeight(x + sample, z) - TerrainHeight(x - sample, z);
        var along = TerrainHeight(x, z + sample) - TerrainHeight(x, z - sample);
        var slope = Math.Sqrt(across * across + along * along) / (sample * 2);
        var stone = Blend(Color.FromRgb(140, 127, 106), Color.FromRgb(108, 104, 120),
            Math.Max(GroundFade(0.48, 1.12, slope), GroundFade(0.42, 0.93, ash)));
        if (ash > 0.28 && slope > 0.62)
        {
            var exposure = GroundFade(0.28, 0.72, ash) * GroundFade(0.62, 1.50, slope);
            var height = TerrainHeight(x, z);
            var bedding = height * 0.93 + x * 0.13 - z * 0.075 +
                0.22 * Math.Sin(x * 0.49 + z * 0.27);
            var layer = Math.Sin(bedding * Math.Tau);
            var shelf = GroundFade(0.08, 0.78, layer);
            var groove = 1 - GroundFade(-0.96, -0.40, layer);
            stone = Blend(stone, Color.FromRgb(160, 153, 161), shelf * exposure * 0.68);
            stone = Blend(stone, Color.FromRgb(66, 59, 77), groove * exposure * 0.63);
        }
        var ground = Blend(grass, stone, Math.Max(GroundFade(0.58, 1.22, slope) * 0.84, GroundFade(0.42, 0.90, ash)));
        var edge = 0.12 * Math.Sin(x * 2.7 + z * 3.8) + 0.07 * Math.Cos(x * 5.3 - z * 2.9);
        var riverDistance = Math.Abs(z - WorldTerrain.River(x));
        var silt = 1 - GroundFade(1.62, 2.48, riverDistance + edge);
        ground = Blend(ground, Color.FromRgb(169, 160, 112), silt);

        var roadDistance = Math.Abs(x - (2.6 + Math.Sin(z * 0.13) * 2));
        var road = (1 - GroundFade(0.61, 1.22, roadDistance + edge)) * (1 - GroundFade(15.4, 16.6, z));
        var trail = GroundFade(0.19, 0.89, GroundTrailCoverage(x, z, trails) + edge);
        var dirt = Blend(Color.FromRgb(188, 146, 103), Color.FromRgb(149, 123, 113), GroundFade(0.19, 0.67, ash));
        return Blend(ground, dirt, Math.Max(road, trail) * (1 - silt * 0.85));
    }

    private static double GroundTrailCoverage(double x, double z, WildernessTrails trails)
    {
        var cell = TerrainCell.Size;
        var u = x / cell - 0.5;
        var v = z / cell - 0.5;
        var left = (int)Math.Floor(u);
        var near = (int)Math.Floor(v);
        return Bilerp(trails.Covers(left, near) ? 1 : 0, trails.Covers(left + 1, near) ? 1 : 0,
            trails.Covers(left, near + 1) ? 1 : 0, trails.Covers(left + 1, near + 1) ? 1 : 0, u - left, v - near);
    }

    private static double SampleGroundShadow(float[]? samples, double u, double v)
    {
        if (samples is null)
            return 0;
        const int cells = (int)(ChunkSize / TerrainCell.Size);
        const int stride = cells + 1;
        var x = u * cells;
        var z = v * cells;
        var left = Math.Min(cells - 1, (int)x);
        var near = Math.Min(cells - 1, (int)z);
        var first = left * stride + near;
        return Bilerp(samples[first], samples[first + stride], samples[first + 1], samples[first + stride + 1], x - left, z - near);
    }

    private static double Bilerp(double a, double b, double c, double d, double u, double v) =>
        (a + (b - a) * u) * (1 - v) + (c + (d - c) * u) * v;

    private static double GroundFade(double min, double max, double value)
    {
        var t = Math.Clamp((value - min) / (max - min), 0, 1);
        return t * t * (3 - 2 * t);
    }

    private static void VerifyGroundTextureBorders(WildernessTrails trails)
    {
        const int cells = (int)(ChunkSize / TerrainCell.Size);
        const int last = GroundTextureSize - 1;
        CompareEastWest(Tile(-1, 0), Tile(0, 0));
        CompareNorthSouth(Tile(0, 0), Tile(0, 1));
        var chaosRidge = Tile(1, -2);
        CompareEastWest(Tile(0, -2), chaosRidge);
        CompareNorthSouth(Tile(1, -3), chaosRidge);

        static void CompareEastWest(BitmapSource west, BitmapSource east) =>
            AssertEdge(west, new Int32Rect(last, 0, 1, GroundTextureSize),
                east, new Int32Rect(0, 0, 1, GroundTextureSize));

        static void CompareNorthSouth(BitmapSource south, BitmapSource north) =>
            AssertEdge(south, new Int32Rect(0, last, GroundTextureSize, 1),
                north, new Int32Rect(0, 0, GroundTextureSize, 1));

        BitmapSource Tile(int x, int z)
        {
            var shade = BakeTownShadows(x, z, cells, TerrainCell.Size);
            var material = (DiffuseMaterial)MakeGroundBlend(x * ChunkSize, z * ChunkSize, shade, trails);
            return (BitmapSource)((ImageBrush)material.Brush).ImageSource;
        }

        static void AssertEdge(BitmapSource a, Int32Rect edgeA, BitmapSource b, Int32Rect edgeB)
        {
            var first = new byte[GroundTextureSize * 4];
            var second = new byte[first.Length];
            a.CopyPixels(edgeA, first, edgeA.Width * 4, 0);
            b.CopyPixels(edgeB, second, edgeB.Width * 4, 0);
            if (!first.AsSpan().SequenceEqual(second))
                throw new InvalidOperationException("Neighboring ground materials disagree at a chunk border.");
        }
    }
}
