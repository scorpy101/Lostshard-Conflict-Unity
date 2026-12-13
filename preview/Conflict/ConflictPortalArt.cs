using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed class ConflictPortalArt
{
    private readonly AxisAngleRotation3D current = new(new Vector3D(0, 0, 1), 0);
    private readonly AxisAngleRotation3D trails = new(new Vector3D(0, 0, 1), 0);
    private readonly RadialGradientBrush haze = new();
    internal ModelVisual3D Visual { get; }

    internal ConflictPortalArt(ConflictWorld world, ConflictSite site) : this(
        new Point3D(site.X, world.Height(site.X, site.Z) + 1.57, site.Z),
        site.Kind == ConflictSiteKind.Portal ? Color.FromRgb(139, 129, 232) : Color.FromRgb(126, 199, 216))
    {
    }

    internal ConflictPortalArt(Point3D center, Color color)
    {
        haze.GradientStops.Add(new GradientStop(Color.FromArgb(178, color.R, color.G, color.B), 0.01));
        haze.GradientStops.Add(new GradientStop(Color.FromArgb(112, color.R, color.G, color.B), 0.62));
        haze.GradientStops.Add(new GradientStop(Color.FromArgb(0, color.R, color.G, color.B), 1.0));
        var model = new Model3DGroup
        {
            Children =
            {
                Haze(center, haze),
                new Model3DGroup { Transform = new RotateTransform3D(current, center),
                    Children = { Arc(center, 1.12, 1.33, 0.08, 0.19, 0.88, "#BA8D92E8") } },
                new Model3DGroup { Transform = new RotateTransform3D(trails, center),
                    Children = { Arc(center, 0.82, 1.11, -0.09, 0.26, 0.78, "#D293BFEA") } }
            }
        };
        Visual = new ModelVisual3D { Content = model };
    }

    internal void Animate(double time)
    {
        current.Angle = time * 74 % 360;
        trails.Angle = -time * 102 % 360;
        haze.GradientOrigin = new Point(0.50 + Math.Sin(time * 2.5) * 0.12, 0.51 + Math.Cos(time * 2.0) * 0.08);
        haze.Opacity = 0.81 + Math.Sin(time * 3.2) * 0.15;
    }

    private static GeometryModel3D Haze(Point3D center, Brush paint)
    {
        var mesh = new MeshGeometry3D
        {
            Positions = [center + new Vector3D(-1.45, -1.53, 0), center + new Vector3D(-1.45, 1.53, 0),
                center + new Vector3D(1.45, 1.53, 0), center + new Vector3D(1.45, -1.53, 0)],
            TextureCoordinates = [new Point(0, 1), new Point(0, 0), new Point(1, 0), new Point(1, 1)],
            TriangleIndices = [0, 1, 2, 0, 2, 3]
        };
        mesh.Freeze();
        var material = new EmissiveMaterial(paint);
        return new GeometryModel3D(mesh, material) { BackMaterial = material };
    }

    private static Model3DGroup Arc(Point3D center, double inner, double outer, double depth,
        double start, double end, string color)
    {
        var shapes = new Shapes(10);
        for (var i = 0; i < 3; i++)
        for (var segment = 0; segment < 19; segment++)
        {
            var a = segment / 19.0;
            var b = (segment + 1) / 19.0;
            var angle = (start + a * (end - start) + i * Math.Tau / 3) * 1.34;
            var next = (start + b * (end - start) + i * Math.Tau / 3) * 1.34;
            var low = At(angle, inner + 0.17 * Math.Cos(a * Math.PI));
            var high = At(angle, inner + (outer - inner) * Math.Sin(a * Math.PI) + 0.17 * Math.Cos(a * Math.PI));
            var lowNext = At(next, inner + 0.17 * Math.Cos(b * Math.PI));
            var highNext = At(next, inner + (outer - inner) * Math.Sin(b * Math.PI) + 0.17 * Math.Cos(b * Math.PI));
            shapes.Quad(low, high, highNext, lowNext, color);
            shapes.Quad(lowNext, highNext, high, low, color);
        }
        return shapes.Build(emissive: true);

        Point3D At(double angle, double radius) =>
            center + new Vector3D(Math.Cos(angle) * radius, Math.Sin(angle) * radius * 1.06, depth);
    }
}
