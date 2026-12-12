using System.Collections.Concurrent;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal static class ConflictMaterials
{
    private static readonly ConcurrentDictionary<(string Color, bool Timber), Material> finishes = new();

    internal static Material Surface(string color, bool timber) => finishes.GetOrAdd((color, timber), static key =>
    {
        const int size = 96;
        var shade = (Color)ColorConverter.ConvertFromString(key.Color);
        var texture = new byte[size * size * 3];
        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
        {
            var grain = Noise(x, y) - 0.5;
            var stain = Noise(x / 6, y / 6) - 0.5;
            var varnish = key.Timber
                ? 6 * Math.Sin(x * 0.9 + 2 * Math.Sin(y * 0.09)) + 7 * (Noise(x, y / 11) - 0.5)
                : 6 * (Noise(x / 2, y / 2) - 0.5);
            var brightness = grain * (key.Timber ? 9 : 18) + stain * 13 + varnish;
            var offset = (y * size + x) * 3;
            texture[offset] = Channel(shade.R + brightness);
            texture[offset + 1] = Channel(shade.G + brightness);
            texture[offset + 2] = Channel(shade.B + brightness);
        }
        var bitmap = BitmapSource.Create(size, size, 96, 96, PixelFormats.Rgb24, null, texture, size * 3);
        var material = new DiffuseMaterial(new ImageBrush(bitmap) { Stretch = Stretch.Fill });
        material.Freeze();
        return material;

        static double Noise(int x, int y)
        {
            unchecked
            {
                var hash = (uint)x * 0x9E3779B9u ^ (uint)y * 0x85EBCA6Bu;
                hash = (hash ^ (hash >> 16)) * 0x7FEB352Du;
                return (hash ^ (hash >> 15)) / 4294967296.0;
            }
        }

        static byte Channel(double value) => (byte)Math.Clamp(value, 0, 255);
    });
}
