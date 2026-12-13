using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static Model3D MakeMoon()
    {
        const int size = 128;
        var pixels = new byte[size * size * 4];
        for (var row = 0; row < size; row++)
        for (var column = 0; column < size; column++)
        {
            var x = (column + 0.5 - size / 2d) / (size * 0.30);
            var y = (row + 0.5 - size / 2d) / (size * 0.30);
            var radius = Math.Sqrt(x * x + y * y);
            var disc = 1 - GroundFade(0.96, 1.02, radius);
            var halo = 1 - GroundFade(0.83, 1.62, radius);
            if (halo == 0)
                continue;

            var surface = Math.Sqrt(Math.Max(0, 1 - radius * radius));
            var shade = Math.Clamp(0.60 + surface * 0.30 - x * 0.09 - y * 0.14 -
                Crater(-0.46, 0.21, 0.27, 0.14) - Crater(0.18, -0.35, 0.34, 0.17) -
                Crater(0.46, 0.10, 0.21, 0.13) - Crater(-0.33, -0.45, 0.18, 0.09) +
                0.027 * Math.Sin(x * 29 + y * 21) * Math.Cos(y * 34 - x * 15), 0, 1);
            var color = Blend(Color.FromRgb(120, 162, 231),
                Blend(Color.FromRgb(133, 161, 206), Color.FromRgb(244, 244, 237), shade), disc);
            var index = (row * size + column) * 4;
            pixels[index] = color.B;
            pixels[index + 1] = color.G;
            pixels[index + 2] = color.R;
            pixels[index + 3] = (byte)(disc * 255 + (1 - disc) * halo * halo * 54);

            double Crater(double centerX, double centerY, double width, double depth)
            {
                var dx = x - centerX;
                var dy = y - centerY;
                return depth * (1 - GroundFade(width * 0.3, width, Math.Sqrt(dx * dx + dy * dy)));
            }
        }

        var bitmap = BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgra32, null, pixels, size * 4);
        var light = new EmissiveMaterial(new ImageBrush(bitmap));
        var direction = new Vector3D(-0.26, 0.28, -1);
        direction.Normalize();
        var center = new Point3D() + direction * 96;
        var right = Vector3D.CrossProduct(direction, new Vector3D(0, 1, 0));
        right.Normalize();
        var up = Vector3D.CrossProduct(right, direction);
        right *= 7.5;
        up *= 7.5;
        var quad = new MeshGeometry3D
        {
            Positions = new Point3DCollection([center - right + up, center - right - up,
                center + right - up, center + right + up]),
            TextureCoordinates = new PointCollection([new Point(0, 0), new Point(0, 1), new Point(1, 1), new Point(1, 0)]),
            TriangleIndices = new Int32Collection([0, 1, 2, 0, 2, 3])
        };
        var model = new GeometryModel3D(quad, light);
        model.Freeze();
        return model;
    }
}
