using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static class MeadowMaterials
    {
        private static readonly Dictionary<string, Material> materials = MakeMaterials();

        internal static Material? Find(string color) => materials.GetValueOrDefault(color);

        private static Dictionary<string, Material> MakeMaterials()
        {
            var results = new Dictionary<string, Material>();
            foreach (var (color, dirt) in new[]
            {
                ("#ACAA7A", true), ("#BD936D", true), ("#9EA257", false), ("#819355", false),
                ("#777A57", false), ("#676474", true), ("#777180", true), ("#877B6D", true),
                ("#9B8374", true), ("#B29975", true)
            })
            for (byte shadow = 0; shadow < 3; shadow++)
            {
                var key = ShadeTerrain(color, shadow);
                var shade = (Color)ColorConverter.ConvertFromString(key);
                var brush = new ImageBrush(Texture(shade, dirt))
                {
                    TileMode = TileMode.Tile,
                    ViewportUnits = BrushMappingMode.Absolute,
                    Viewport = new Rect(0, 0, 1, 1)
                };
                var material = new DiffuseMaterial(brush);
                material.Freeze();
                results.Add(key, material);
            }
            return results;
        }

        private static BitmapSource Texture(Color baseColor, bool dirt)
        {
            const int size = 128;
            var pixels = new byte[size * size * 4];
            var random = new Random(dirt ? 641 : 794);
            var coarse = Samples(8);
            var fine = Samples(32);
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var broad = Noise(coarse, x, y);
                var grain = Noise(fine, x, y);
                var shade = 1 + (broad - 0.5) * 0.24 + (grain - 0.5) * 0.20 +
                    (random.NextDouble() - 0.5) * 0.075;
                if (dirt && grain > 0.80)
                    shade += (grain - 0.80) * 0.27;
                var pixel = (y * size + x) * 4;
                pixels[pixel] = Channel(baseColor.B, shade);
                pixels[pixel + 1] = Channel(baseColor.G, shade);
                pixels[pixel + 2] = Channel(baseColor.R, shade + (dirt ? 0 : (broad - 0.5) * 0.08));
                pixels[pixel + 3] = 255;
            }
            var texture = BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgra32, null, pixels, size * 4);
            texture.Freeze();
            return texture;

            double[,] Samples(int width)
            {
                var lattice = new double[width, width];
                for (var row = 0; row < width; row++)
                for (var column = 0; column < width; column++)
                    lattice[column, row] = random.NextDouble();
                return lattice;
            }

            static double Noise(double[,] lattice, int x, int y)
            {
                var period = lattice.GetLength(0);
                var spacing = size / period;
                var column = x / spacing;
                var row = y / spacing;
                var right = (column + 1) % period;
                var below = (row + 1) % period;
                var u = Smooth((x % spacing) / (double)spacing);
                var v = Smooth((y % spacing) / (double)spacing);
                var top = Mix(lattice[column, row], lattice[right, row], u);
                var bottom = Mix(lattice[column, below], lattice[right, below], u);
                return Mix(top, bottom, v);
            }

            static double Smooth(double t) => t * t * (3 - 2 * t);
            static double Mix(double a, double b, double t) => a + (b - a) * t;
            static byte Channel(byte channel, double shade) => (byte)Math.Clamp(channel * shade, 0, 255);
        }
    }
}
