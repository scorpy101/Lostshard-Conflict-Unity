using System.Collections.Concurrent;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal static class MasonryFinish
{
    private static readonly ConcurrentDictionary<string, Material> cache = new();

    internal static Material Material(string color) => cache.GetOrAdd(color, static key =>
    {
        const int size = 192;
        const int course = size / 4;
        const int stoneWidth = size / 4;
        var tint = (Color)ColorConverter.ConvertFromString(key);
        var pixels = new byte[size * size * 4];
        var random = new Random(7681);
        var stones = new double[4, 4];
        for (var row = 0; row < 4; row++)
        for (var column = 0; column < 4; column++)
            stones[column, row] = 0.92 + random.NextDouble() * 0.18;
        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
        {
            var row = y / course;
            var offset = (x + row % 2 * stoneWidth / 2) % size;
            var localX = offset % stoneWidth;
            var localY = y % course;
            var edge = Math.Min(Math.Min(localX, stoneWidth - 1 - localX),
                Math.Min(localY, course - 1 - localY));
            var noise = (random.NextDouble() - 0.5) * 0.11;
            var weathering = Math.Sin(x * (Math.Tau / size) * 4 + y * (Math.Tau / size) * 2) * 0.045;
            var value = edge < 2 ? 0.78 + noise :
                stones[offset / stoneWidth, row] + noise + weathering +
                (localY <= 4 ? 0.09 : localY >= course - 5 ? -0.06 : 0);
            var pixel = (y * size + x) * 4;
            pixels[pixel] = Channel(tint.B, value);
            pixels[pixel + 1] = Channel(tint.G, value);
            pixels[pixel + 2] = Channel(tint.R, value);
            pixels[pixel + 3] = 255;
        }
        var texture = BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgra32, null, pixels, size * 4);
        var brush = new ImageBrush(texture)
        {
            TileMode = TileMode.Tile, ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, 1, 1)
        };
        var material = new DiffuseMaterial(brush);
        material.Freeze();
        return material;

        static byte Channel(byte channel, double value) => (byte)Math.Clamp(channel * value, 0, 255);
    });
}
