using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed class ConflictChaosArt
{
    private readonly ConflictSite site;
    private readonly double floor;
    private readonly TranslateTransform3D[] streaks = new TranslateTransform3D[16];
    internal ModelVisual3D Currents { get; } = new();

    internal ConflictChaosArt(ConflictWorld world, ConflictSite site)
    {
        this.site = site;
        floor = world.Height(site.X, site.Z);
        var drops = new Shapes(10);
        drops.Ellipsoid(0, 0, 0, 0.056, 0.19, 0.042, "#EF8A3D", 9);
        var model = drops.Build(emissive: true);
        for (var i = 0; i < streaks.Length; i++)
        {
            streaks[i] = new TranslateTransform3D();
            Currents.Children.Add(new ModelVisual3D { Content = model, Transform = streaks[i] });
        }
    }

    internal void Animate(double time)
    {
        for (var i = 0; i < streaks.Length; i++)
        {
            var age = (time * 0.63 + i * 0.377) % 1;
            var side = i % 2 == 0 ? -1 : 1;
            var point = Flow(site, floor, side, age);
            var offset = streaks[i];
            offset.OffsetX = point.X + Math.Sin(i * 9.11 + age * 6.3) * 0.14;
            offset.OffsetY = point.Y + 0.015;
            offset.OffsetZ = point.Z - 0.031;
        }
    }

    internal static Model3DGroup Build(ConflictWorld world, ConflictSite site)
    {
        var x = site.X;
        var z = site.Z;
        var y = world.Height(x, z);
        var rock = new Shapes(20);
        var magma = new Shapes(18);
        var basalt = new Blocks();
        var strata = new[] { "#3F4448", "#4B4B4D", "#555554", "#62605B", "#444043" };
        var bone = "#999087";
        for (var side = -1; side <= 1; side += 2)
        {
            for (var layer = 0; layer < 7; layer++)
            {
                var u = x + side * (3.45 + world.Sample(layer, side + 390) * 7.1);
                var v = z + 0.10 + (layer % 3) * 1.25;
                var height = 4.1 + world.Sample(layer, side + 707) * 5.1;
                var root = Math.Min(y, world.Height(u, v)) - 1.16;
                rock.Form(u, root, v, 1.55 + world.Sample(layer, side + 632) * 1.4, height,
                    2.0 + (layer % 4) * 0.43, strata[(layer + side + strata.Length) % strata.Length], 10);
            }
            rock.Ellipsoid(x + side * 3.15, y + 3.45, z - 0.79, 0.97, 2.26, 1.68, "#756E65", 14);
            rock.Ellipsoid(x + side * 1.52, y + 5.72, z - 1.82, 1.02, 0.91, 0.57, "#29292F", 19);
            rock.Ellipsoid(x + side * 1.63, y + 6.42, z - 1.34, 1.48, 0.52, 0.66, "#A0978A", 18);
            for (var segment = 0; segment < 25; segment++)
            {
                var a = segment / 25.0;
                var b = (segment + 1) / 25.0;
                var first = Flow(site, y, side, a);
                var next = Flow(site, y, side, b);
                var width = (0.37 + a * 0.19) * (0.86 + Math.Sin(segment * 1.37) * 0.13);
                var edge = new Vector3D(width, 0, 0);
                Strip(magma, first - edge, next - edge, next + edge, first + edge,
                    segment % 4 == 0 ? "#9B351F" : "#BB481D");
                var core = new Vector3D(width * (0.40 + Math.Sin(a * 31) * 0.11), 0, -0.020);
                Strip(magma, first - core - new Vector3D(0, 0, 0.038), next - core, next + core, first + core,
                    segment % 3 == 0 ? "#E1732D" : "#CD581F");
            }
            var pool = Flow(site, y, side, 1);
            rock.Ellipsoid(pool.X, pool.Y - 0.09, pool.Z, 1.44, 0.22, 1.33, "#4B3736", 19);
            magma.Ellipsoid(pool.X, pool.Y + 0.06, pool.Z - 0.06, 1.05, 0.14, 1.05, "#AD3E22", 19);
        }

        rock.Ellipsoid(x, y + 6.46, z + 0.29, 3.83, 2.63, 2.03, bone, 24);
        rock.Ellipsoid(x, y + 4.85, z - 0.43, 2.75, 1.47, 1.48, bone, 21);
        rock.Ellipsoid(x, y + 4.60, z - 1.91, 0.42, 0.47, 0.26, "#35343A", 13);
        const int sections = 21;
        for (var i = 0; i < sections; i++)
        {
            var a = (i + 0.035) * Math.PI / sections;
            var b = (i + 0.965) * Math.PI / sections;
            var color = i % 3 == 0 ? "#6E675F" : "#857D72";
            Strip(rock, Arch(a, 2.26, -1.26), Arch(a, 2.84, -1.11),
                Arch(b, 2.84, -1.11), Arch(b, 2.26, -1.26), color);
            Strip(rock, Arch(a, 2.26, -1.26), Arch(a, 2.26, 3.1),
                Arch(b, 2.26, 3.1), Arch(b, 2.26, -1.26), "#454248");
        }
        for (var tooth = -3; tooth <= 3; tooth++)
        {
            var u = tooth * 0.53;
            var baseY = y + 2.81 + (1 - Math.Abs(tooth) / 3.5) * 0.45;
            rock.Form(x + u, baseY, z - 1.26, 0.20, 0.66 + (tooth % 2) * 0.10, 0.42, "#B0A396", 8);
        }
        basalt.Box(x - 2.26, y - 0.51, z + 2.72, 4.52, 3.73, 0.49, "#29282F");
        for (var step = 0; step < 7; step++)
        {
            var v = z - 1.2 + step * 0.53;
            var h = world.Height(x, v);
            basalt.Box(x - 2.02 + (step % 2) * 0.13, h - 0.10, v, 4.04, 0.15, 0.49, strata[step % strata.Length]);
        }
        var result = new Model3DGroup
        {
            Children = { basalt.Build(color => ConflictMaterials.Surface(color, false)), rock.Build(), magma.Build(emissive: true) }
        };
        result.Freeze();
        return result;

        Point3D Arch(double angle, double r, double depth) =>
            new(x + r * Math.Cos(angle), y + 0.64 + Math.Sin(angle) * r * 1.44, z + depth);
    }

    private static Point3D Flow(ConflictSite site, double floor, int side, double t) =>
        new(site.X + side * (1.52 + t * 1.63 + Math.Sin(t * Math.PI) * 0.24),
            floor + 5.53 * (1 - Math.Pow(t, 0.87)) + 0.13,
            site.Z - 2.41 - 1.69 * t - 0.63 * Math.Sin(t * Math.PI));

    private static void Strip(Shapes mesh, Point3D a, Point3D b, Point3D c, Point3D d, string color)
    {
        mesh.Quad(a, b, c, d, color);
        mesh.Quad(d, c, b, a, color);
    }
}
