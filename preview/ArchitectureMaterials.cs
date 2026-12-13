using System.Collections.Concurrent;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal static class ArchitectureMaterials
{
    private enum Surface { Oak, Planks, Plaster, Stone, Masonry, Ceramic, Tile, Glass, Bark, Leaves }
    private static readonly ConcurrentDictionary<(Surface Surface, string Color), Material> finishes = new();

    internal static Material? Willowbank(string color) => color switch
    {
        "#AB7448" or "#785034" or "#6F513D" => Get(Surface.Oak, color),
        "#CBB18A" => Get(Surface.Plaster, color),
        "#8E999C" or "#B4A28B" or "#C7B69D" or "#A59783" or "#C0AB90" => Stone(color),
        "#965D5B" or "#B27165" => Get(Surface.Ceramic, color),
        "#9B6D46" or "#987356" or "#AB8563" => Get(Surface.Glass, color),
        _ => null
    };

    internal static Material Stone(string color) => Get(Surface.Stone, color);

    internal static Material? Construction(string color) => color switch
    {
        "#B28A63" or "#AE855D" or "#BD936A" => Get(Surface.Planks, color),
        "#98A3B4" or "#9FA8B5" or "#8E9AAA" => Get(Surface.Masonry, color),
        "#BC6959" or "#B46355" or "#C36E5C" => Get(Surface.Tile, color),
        "#A87952" or "#80573E" or "#906544" or "#8D603F" or "#B38352" or "#A4734A" => Get(Surface.Oak, color),
        _ => null
    };

    internal static Material? Forest(string color) => color switch
    {
        "#453C41" or "#574B47" or "#796047" or "#765A43" or "#826454" or "#855F48" or "#4B4244" or "#53484A" =>
            Get(Surface.Bark, color),
        "#879C56" or "#687E48" or "#788D51" or "#94A55D" or "#A3AD64" or "#414F49" or "#56675B" =>
            Get(Surface.Leaves, color),
        _ => null
    };

    private static Material Get(Surface surface, string color) =>
        finishes.GetOrAdd((surface, color), static key => Make(key.Surface, key.Color));

    private static Material Make(Surface surface, string color)
    {
        var tint = (Color)ColorConverter.ConvertFromString(color);
        if (surface == Surface.Glass)
        {
            var reflective = new MaterialGroup
            {
                Children =
                {
                    TerrainPalette.Material(color),
                    new SpecularMaterial(new SolidColorBrush(Color.FromRgb(151, 126, 102)) { Opacity = 0.25 }, 42)
                }
            };
            reflective.Freeze();
            return reflective;
        }

        const int size = 128;
        var pixels = new byte[size * size * 4];
        var random = new Random(surface is Surface.Planks or Surface.Masonry or Surface.Tile
            ? 7693 + tint.R * 11 + tint.G * 17 + tint.B * 23 : 7693);
        var cloud = NoiseGrid(8, random);
        var grain = NoiseGrid(32, random);
        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
        {
            var u = (double)x / size;
            var v = (double)y / size;
            var large = Noise(cloud, u, v) - 0.5;
            var small = Noise(grain, u, v) - 0.5;
            var grit = random.NextDouble() - 0.5;
            var shade = surface switch
            {
                Surface.Oak => Oak(u, v) + large * 0.10 + grit * 0.08,
                Surface.Planks => Plank(u, v, large, grit),
                Surface.Bark => Bark(u, v) + large * 0.18 + small * 0.18,
                Surface.Leaves => 1 + large * 0.23 + small * 0.35 + grit * 0.085,
                Surface.Plaster => 1 + large * 0.19 + small * 0.16 + grit * 0.09,
                Surface.Stone => 0.99 + large * 0.31 + small * 0.20 + grit * 0.11,
                Surface.Masonry => 1 + large * 0.36 + small * 0.24 + grit * 0.13 + Masonry(u, v),
                Surface.Tile => 1 + large * 0.19 + small * 0.13 + grit * 0.12 +
                    Edge(Math.Min(Border(u), Border(v)), 0.04, 0.17, 0.10),
                _ => 1 + large * 0.24 + small * 0.14 + grit * 0.08
            };
            var pixel = (y * size + x) * 4;
            pixels[pixel] = Channel(tint.B, shade - large * 0.041);
            pixels[pixel + 1] = Channel(tint.G, shade);
            pixels[pixel + 2] = Channel(tint.R, shade + large * 0.026);
            pixels[pixel + 3] = 255;
        }

        var texture = BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgra32, null, pixels, size * 4);
        texture.Freeze();
        var brush = new ImageBrush(texture)
        {
            TileMode = TileMode.Tile,
            ViewportUnits = BrushMappingMode.Absolute,
            Viewport = new Rect(0, 0, 1, 1)
        };
        var diffuse = new DiffuseMaterial(brush);
        diffuse.Freeze();
        return diffuse;
    }

    private static double Oak(double u, double v)
    {
        var bend = 0.036 * Math.Sin(v * Math.Tau) + 0.012 * Math.Sin((u + v) * Math.Tau * 2);
        var broad = Math.Sin((u + bend) * Math.Tau * 10);
        var fibers = Math.Cos((u + bend * 0.85 + broad * 0.003) * Math.Tau * 35);
        return 1 + broad * 0.064 + fibers * 0.049 - Math.Max(0, fibers - 0.84) * 0.34;
    }

    private static double Plank(double u, double v, double cloud, double grit)
    {
        var course = (int)(v * 3);
        var row = v * 3 - course;
        var joint = u + (course % 2 == 0 ? 0.0 : 0.43);
        joint -= Math.Floor(joint);
        var seam = Edge(Border(row), 0.075, 0.35, 0.11) + Edge(Border(joint), 0.026, 0.24, 0.05);
        return Oak(row, u + course * 0.11) + seam + cloud * 0.18 + grit * 0.095 + (course - 1) * 0.045;
    }

    private static double Masonry(double u, double v)
    {
        var course = (int)(v * 2);
        var mortar = v * 2 - course;
        var joint = u + course * 0.48;
        joint -= Math.Floor(joint);
        return Edge(Border(mortar), 0.065, 0.35, 0.17) + Edge(Border(joint), 0.034, 0.34, 0.12)
            + (course == 0 ? 0.06 : -0.035);
    }

    private static double Border(double coordinate) => Math.Min(coordinate, 1 - coordinate);

    private static double Edge(double distance, double width, double dark, double bevel)
    {
        var groove = Math.Clamp(1 - distance / (width * 0.55), 0, 1);
        var highlight = Math.Clamp(1 - Math.Abs(distance - width) / (width * 0.47), 0, 1);
        return -groove * dark + highlight * bevel;
    }

    private static double Bark(double u, double v)
    {
        var bend = 0.034 * Math.Sin(v * Math.Tau) + 0.019 * Math.Sin((v * 2 + u) * Math.Tau);
        var broad = Math.Sin((u + bend) * Math.Tau * 8);
        var cracks = Math.Cos((u + bend * 0.77 + broad * 0.01) * Math.Tau * 21);
        return 0.98 + broad * 0.095 - Math.Max(0, cracks - 0.72) * 0.54;
    }

    private static double[,] NoiseGrid(int width, Random random)
    {
        var samples = new double[width, width];
        for (var row = 0; row < width; row++)
        for (var column = 0; column < width; column++)
            samples[column, row] = random.NextDouble();
        return samples;
    }

    private static double Noise(double[,] samples, double u, double v)
    {
        var width = samples.GetLength(0);
        var x = (int)(u * width);
        var y = (int)(v * width);
        var nextX = (x + 1) % width;
        var nextY = (y + 1) % width;
        var horizontal = Smooth(u * width - x);
        var vertical = Smooth(v * width - y);
        return Mix(Mix(samples[x, y], samples[nextX, y], horizontal),
            Mix(samples[x, nextY], samples[nextX, nextY], horizontal), vertical);

        static double Smooth(double t) => t * t * (3 - 2 * t);
        static double Mix(double a, double b, double t) => a + (b - a) * t;
    }

    private static byte Channel(byte channel, double shade) => (byte)Math.Clamp(channel * shade, 0, 255);
}
