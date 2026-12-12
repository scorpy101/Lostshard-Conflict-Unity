using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed class CloudLayers
{
    private readonly AxisAngleRotation3D heading = new(new Vector3D(0, 1, 0), 0);
    internal Model3DGroup Day { get; } = new();
    internal Model3DGroup Night { get; } = new();
    private static readonly Lazy<(Material Day, Material Night)[]> palette = new(() =>
        Enumerable.Range(0, 4).Select(index => (CloudMaterial(index, false), CloudMaterial(index, true))).ToArray());

    internal CloudLayers()
    {
        var random = new Random(216402);
        for (var x = -192; x <= 192; x += 48)
        for (var z = -192; z <= 192; z += 48)
        {
            if (random.NextDouble() < 0.32)
                continue;
            var position = new TranslateTransform3D(x + random.Next(-17, 18), 50 + random.Next(0, 33),
                z + random.Next(-17, 18));
            var transform = new Transform3DGroup { Children = { new RotateTransform3D(heading), position } };
            var width = 29 + random.NextDouble() * 30;
            var height = 6 + random.NextDouble() * 10;
            var mesh = new MeshGeometry3D
            {
                Positions = new Point3DCollection
                {
                    new(-width / 2, -height / 2, 0), new(width / 2, -height / 2, 0),
                    new(width / 2, height / 2, 0), new(-width / 2, height / 2, 0)
                },
                TextureCoordinates = new PointCollection { new(0, 1), new(1, 1), new(1, 0), new(0, 0) },
                TriangleIndices = new Int32Collection { 0, 1, 2, 0, 2, 3 }
            };
            mesh.Freeze();
            var materials = palette.Value[random.Next(palette.Value.Length)];
            Day.Children.Add(new GeometryModel3D(mesh, materials.Day) { BackMaterial = materials.Day, Transform = transform });
            Night.Children.Add(new GeometryModel3D(mesh, materials.Night) { BackMaterial = materials.Night, Transform = transform });
        }
    }

    internal void Face(Vector3D direction)
    {
        if (direction.X * direction.X + direction.Z * direction.Z < 0.00001)
            return;
        heading.Angle = Math.Atan2(direction.X, direction.Z) * 180 / Math.PI;
    }

    private static Material CloudMaterial(int variant, bool night)
    {
        const int width = 160;
        const int height = 64;
        var random = new Random(70912 + variant);
        var lobes = new (double X, double Y, double Width, double Height)[9];
        for (var i = 0; i < lobes.Length; i++)
        {
            var x = 0.13 + i * 0.092;
            var lift = Math.Sin(x * Math.PI);
            lobes[i] = (x, 0.60 - lift * random.NextDouble() * 0.22,
                0.09 + random.NextDouble() * 0.068, 0.09 + lift * random.NextDouble() * 0.26);
        }
        var pixels = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var u = x / (width - 1.0);
            var v = y / (height - 1.0);
            var depth = 0.0;
            foreach (var lobe in lobes)
            {
                var across = (u - lobe.X) / lobe.Width;
                var down = (v - lobe.Y) / lobe.Height;
                var weight = Math.Max(0, 1 - across * across - down * down);
                depth += weight * weight;
            }
            var ripple = Math.Sin(u * 55 + Math.Cos(v * 42)) * Math.Sin(v * 51 + u * 14) * 0.10;
            var margin = Math.Clamp(Math.Min(Math.Min(u, 1 - u), Math.Min(v, 1 - v)) * 14, 0, 1);
            var alpha = Math.Clamp((depth + ripple * Math.Min(1, depth * 2)) * 1.6, 0, 1) * margin;
            var light = Math.Clamp((1 - v) * 1.12 + depth * 0.13, 0, 1);
            var pixel = (y * width + x) * 4;
            pixels[pixel] = (byte)(night ? 108 + 39 * light : 162 + 70 * light);
            pixels[pixel + 1] = (byte)(night ? 85 + 43 * light : 153 + 92 * light);
            pixels[pixel + 2] = (byte)(night ? 70 + 38 * light : 196 + 59 * light);
            pixels[pixel + 3] = (byte)(alpha * (night ? 138 : 224));
        }
        var image = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4);
        var material = new DiffuseMaterial(new ImageBrush(image)) { AmbientColor = Colors.White };
        material.Freeze();
        return material;
    }
}
