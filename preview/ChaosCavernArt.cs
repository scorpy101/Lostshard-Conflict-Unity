using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly ModelVisual3D cavernVisual = new();
    private static readonly Lazy<Model3D> chaosCavernModel = new(DrawChaosCavern);

    private void PresentChaosCavern()
    {
        var nearby = position.X is > 0 and < 76 && position.Z is > -68 and < 2;
        var content = nearby ? chaosCavernModel.Value : null;
        if (cavernVisual.Content != content)
            cavernVisual.Content = content;
    }

    private static readonly (double X, double Z)[] underworldLanterns =
        [(24.1, -18.2), (29.8, -15.2), (34.5, -27.8), (41.7, -17.2), (21, -30.5),
         (35.4, -39.1), (25.2, -48.4), (49.0, -16.5), (17.8, -46.0), (43.3, -52.5)];
    private const string SkullRouteColor = "#E8AD79", BackRouteColor = "#B8A0DB";
    private static readonly TrailPoint[] skullRoute =
    [
        new(ChaosCavern.Spawn.X, ChaosCavern.Spawn.Z), new(23.0, -17.0), new(22.7, -26.5),
        new(22.6, -39.0), new(23.1, -46.7), new(23.2, -53.6), new(24.4, -53.7)
    ];
    private static readonly TrailPoint[] backRoute =
    [
        new(ChaosCavern.Spawn.X, ChaosCavern.Spawn.Z), new(27.5, -14.0), new(31.4, -10.8),
        new(44.7, -10.8), new(47.1, -10.875)
    ];

    private static Model3D DrawChaosCavern()
    {
        var rock = new Blocks();
        var stone = new Shapes(12);
        var glow = new Shapes(8);
        const double left = ChaosCavern.Left, near = ChaosCavern.Near;
        const double right = ChaosCavern.Right, far = ChaosCavern.Far;
        const double floor = ChaosCavern.Floor, ceiling = ChaosCavern.Ceiling;
        var basalt = new[] { "#3D3443", "#453B49", "#514452", "#493D4C" };
        var slabs = new[] { "#625462", "#665968", "#6A5B67", "#605361" };
        (double X, double Z, double Width, double Depth)[] roads =
        [
            (25.3, -52.5, 3.05, 34.7), (30, -20.6, 21.5, 3.4), (21, -37.4, 23, 3.1),
            (47.4, -19, 4.8, 6.8), (34.9, -35.7, 5.5, 21.5),
            (41.3, -12.0, 17.5, 2.4), (45.4, -15.25, 2.5, 8.1)
        ];
        const int tiles = 32;
        const double span = (right - left) / tiles;
        for (var row = 0; row < tiles; row++)
        for (var column = 0; column < tiles; column++)
        {
            var x = left + column * span;
            var z = near + row * span;
            var midX = x + span / 2;
            var midZ = z + span / 2;
            var hash = unchecked((uint)(row * 1274126177 ^ column * 1720413743));
            var shade = (int)((hash ^ (hash >> 16)) & 3);
            var paving = roads.Any(road => Math.Abs(midX - road.X) <= road.Width / 2 &&
                midZ >= road.Z && midZ <= road.Z + road.Depth);
            rock.Box(x, floor - 0.24, z, span, 0.24, span, paving ? slabs[shade] : basalt[shade], Blocks.Faces.Top);
            if (paving)
            {
                const double grout = 0.022;
                rock.Box(x, floor, z, span, 0.002, grout, "#4D4351", Blocks.Faces.Top);
                rock.Box(x, floor, z + grout, grout, 0.002, span - grout, "#4D4351", Blocks.Faces.Top);
            }
        }

        rock.Box(left - 0.35, floor, near - 0.35, right - left + 0.7, 7.6, 0.35, basalt[2]);
        rock.Box(left - 0.35, floor, far, right - left + 0.7, 4.1, 0.35, basalt[1]);
        rock.Box(left - 0.35, floor, near, 0.35, 7.6, far - near, basalt[0]);
        rock.Box(right, floor, near, 0.35, 7.6, ChaosStairs.Back.Left - near, basalt[2]);
        rock.Box(right, floor, ChaosStairs.Back.Right, 0.35, 7.6, far - ChaosStairs.Back.Right, basalt[2]);
        rock.Box(left, ceiling, -33, right - left, 0.44, ChaosStairs.Back.Left + 33, basalt[0]);
        rock.Box(left, ceiling, ChaosStairs.Back.Left, ChaosStairs.Back.OpeningAt(ceiling) - left, 0.44,
            ChaosStairs.Back.Right - ChaosStairs.Back.Left, basalt[0]);
        rock.Box(left, ceiling, ChaosStairs.Back.Right, right - left, 0.44, far - ChaosStairs.Back.Right, basalt[0]);
        rock.Box(left, ceiling, near, 12 - left, 0.44, -33 - near, basalt[1]);
        rock.Box(50, ceiling, near, right - 50, 0.44, -33 - near, basalt[1]);
        rock.Box(12, -1.1, near, ChaosStairs.Skull.Left - 12, 0.40, -33 - near, basalt[3]);
        rock.Box(ChaosStairs.Skull.Right, -1.1, near, 50 - ChaosStairs.Skull.Right, 0.40, -33 - near, basalt[3]);
        rock.Box(ChaosStairs.Skull.Left, -1.1, near, ChaosStairs.Skull.Right - ChaosStairs.Skull.Left, 0.40,
            ChaosStairs.Skull.OpeningAt(-1.1) - near, basalt[3]);
        rock.Box(12, ceiling, -33, 38, -1.1 - ceiling, 0.12, basalt[2]);
        rock.Box(11.86, ceiling, near, 0.14, -1.1 - ceiling, -33 - near, basalt[2]);
        rock.Box(50, ceiling, near, 0.14, -1.1 - ceiling, -33 - near, basalt[2]);

        foreach (var pillar in ChaosCavern.Pillars)
        {
            var height = ChaosCavern.Roof(pillar.X, pillar.Z) - floor;
            stone.Form(pillar.X, floor - 0.27, pillar.Z, pillar.Radius * 1.28, height + 0.54,
                pillar.Radius * 1.28, basalt[(int)pillar.X & 3], 9);
            stone.Form(pillar.X + 0.24, floor + height - 1.26, pillar.Z + 0.09, pillar.Radius * 1.50,
                1.48, pillar.Radius * 1.46, basalt[((int)pillar.Z + 1) & 3], 7);
        }

        for (var z = near + 1.5; z < far - 1; z += 2.4)
        {
            var spread = 0.65 + Math.Abs(Math.Sin(z * 1.88)) * 0.92;
            stone.Form(left + 0.32, floor - 0.22, z, spread, 1.75 + spread * 0.45, 1.30, basalt[(int)z & 3], 5);
            if (z < ChaosStairs.Back.Left - 1.5 || z > ChaosStairs.Back.Right + 1.5)
                stone.Form(right - 0.31, floor - 0.16, z, 1.4, 2.18 + spread, spread, basalt[((int)z + 1) & 3], 6);
        }
        for (var x = 14.0; x < 50.0; x += 2.2)
        {
            var depth = 0.35 + Math.Abs(Math.Sin(x * 0.81)) * 1.65;
            stone.Form(x, -1.20 - depth, -49.6 + Math.Cos(x * 4.1) * 4.0, 0.44, depth, 0.56,
                basalt[(int)x & 3], 5);
        }

        for (var i = 0; i < 12; i++)
        {
            var z = -52.8 + i * 1.78;
            var x = 30.2 + Math.Cos(i * 0.46) * 1.05;
            rock.Box(x, floor + 0.018, z, 1.70, 0.025, 1.80, i % 4 == 0 ? "#DF7741" : "#A84431");
            var a = new Point3D(x + 0.21, floor + 0.048, z + 0.12);
            glow.Quad(a, a + new Vector3D(0, 0, 1.38), a + new Vector3D(0.85, 0, 1.38), a + new Vector3D(0.85, 0, 0),
                i % 3 == 0 ? "#ECAE57" : "#D9673C");
            foreach (var bank in new[] { x - 0.22, x + 1.65 })
                stone.Rounded(bank, floor - 0.04, z + 0.88, 0.22, 0.20, 0.93, "#483B43", 8);
        }

        foreach (var (x, z) in underworldLanterns)
        {
            rock.Box(x - 0.12, floor, z - 0.12, 0.24, 2.53, 0.24, "#56434A");
            rock.Box(x - 0.23, floor + 2.27, z - 0.23, 0.46, 0.32, 0.46, "#9C4D46");
            glow.Form(x, floor + 2.46, z, 0.26, 0.40, 0.26, "#F7B277", 7);
        }

        var waymarks = new Shapes(shareVertices: true);
        AddCavernWaymarks(waymarks, skullRoute, SkullRouteColor);
        AddCavernWaymarks(waymarks, backRoute, BackRouteColor);
        var scene = new Model3DGroup
        {
            Children = { rock.Build(), stone.Build(), glow.Build(emissive: true), waymarks.Build(),
                DrawRefugeStair(ChaosStairs.Skull), DrawRefugeStair(ChaosStairs.Back) }
        };
        foreach (var gate in new[] { ChaosCavern.Skull, ChaosCavern.Back })
        {
            scene.Children.Add(DrawCavernPortal(gate.Cavern, gate.Name, gate == ChaosCavern.Back ? 90 : 0));
            if (gate == ChaosCavern.Back)
                scene.Children.Add(DrawCavernPortal(gate.Surface, gate.Name, 90));
        }
        scene.Children.Add(CavernWayfinding("‹  SKULL GATE", 26.3, -24.8, 0));
        scene.Children.Add(CavernWayfinding("BACK PASSAGE  ›", 32.6, -12.7, 0));
        scene.Children.Add(CavernWayfinding("BACK PASSAGE  ›", 45.4, -13.3, 90));
        scene.Freeze();
        return scene;

        static Model3D CavernWayfinding(string label, double x, double z, double turn) =>
            TownServiceSign(label, x, z, floor + 2.02 - GroundAt(x, z), turn);
    }

    private static void AddCavernWaymarks(Shapes art, ReadOnlySpan<TrailPoint> route, string tint)
    {
        for (var segment = 0; segment < route.Length - 1; segment++)
        {
            var point = route[segment];
            var next = route[segment + 1];
            var forward = new Vector3D(next.X - point.X, 0, next.Z - point.Z);
            var length = forward.Length;
            forward.Normalize();
            var across = new Vector3D(-forward.Z, 0, forward.X);
            for (var distance = 0.72; distance < length - 0.42; distance += 2.4)
            {
                var center = new Point3D(point.X, ChaosCavern.Floor + 0.009, point.Z) + forward * distance;
                var tip = center + forward * 0.33;
                var notch = center + forward * 0.19;
                var left = center - across * 0.23 - forward * 0.18;
                var right = center + across * 0.23 - forward * 0.18;
                art.Triangle(left, notch, tip, tint);
                art.Triangle(notch, right, tip, tint);
            }
        }
    }

    private static Model3D DrawRefugeStair(RefugeStair stair)
    {
        var shapes = new Shapes(8);
        const double step = TerrainCell.Size;
        var fixtures = new Blocks();
        var flame = new Shapes(8);
        for (var along = stair.Start; along < stair.Exit; along += step)
        {
            var next = Math.Min(along + step, stair.Exit);
            var bottom = stair.HeightAt(along);
            var top = stair.HeightAt(next);
            var a = Point(along, stair.Left, bottom);
            var b = Point(next, stair.Left, top);
            var c = Point(next, stair.Right, top);
            var d = Point(along, stair.Right, bottom);
            var shade = ((int)Math.Round(along / step) & 1) == 0 ? "#6D5A63" : "#76636B";
            Face(a, b, c, d, shade);
            Face(d, c, b, a, "#554550");
            if (stair.HasRail((along + next) / 2))
            {
                foreach (var across in new[] { stair.Left + 0.07, stair.Right - 0.07 })
                {
                    var lower = Point(along, across, bottom);
                    var upper = Point(next, across, top);
                    var post = new Vector3D(0, 0.90, 0);
                    Face(lower, upper, upper + post, lower + post, "#62515D");
                    Face(lower + post, upper + post, upper, lower, "#483A45");
                    fixtures.Box(lower.X - 0.075, bottom, lower.Z - 0.075,
                        0.15, 0.91, 0.15, "#72616B");
                    if (((int)Math.Round((along - stair.Start) / step)) % 5 == 1)
                    {
                        fixtures.Box(lower.X - 0.115, bottom + 0.90, lower.Z - 0.115, 0.23, 0.10, 0.23, "#503C44");
                        flame.Form(lower.X, bottom + 0.99, lower.Z, 0.105, 0.19, 0.10, "#F9AB64", 7);
                    }
                }
            }
            var down = new Vector3D(0, -0.34, 0);
            Face(b + down, b, a, a + down, "#4E404B");
            Face(d + down, d, c, c + down, "#4E404B");
            var middle = stair.Point((along + next) / 2, stair.Center);
            var open = stair.CutsSurface(middle.X, middle.Z, GroundAt(middle.X, middle.Z));
            var roof = ChaosCavern.Roof(middle.X, middle.Z);
            if (!open && top + RefugeStair.Headroom < roof + 0.10)
                continue;

            var edgeA = UpperEdge(a);
            var edgeB = UpperEdge(b);
            var edgeC = UpperEdge(c);
            var edgeD = UpperEdge(d);
            if (!open)
                Face(edgeD, edgeC, edgeB, edgeA, "#493A46");

            Point3D UpperEdge(Point3D point) => point with
            {
                Y = open ? GroundAt(point.X, point.Z) + 0.08 : point.Y + RefugeStair.Headroom
            };
            if ((edgeA.Y + edgeB.Y) > (a.Y + b.Y) + 0.05)
            {
                Face(a, edgeA, edgeB, b, "#53414A");
                Face(b, edgeB, edgeA, a, "#453640");
            }
            if ((edgeC.Y + edgeD.Y) > (c.Y + d.Y) + 0.05)
            {
                Face(c, edgeC, edgeD, d, "#53414A");
                Face(d, edgeD, edgeC, c, "#453640");
            }
        }
        var route = new Model3DGroup { Children = { shapes.Build(), fixtures.Build(), flame.Build(emissive: true) } };
        route.Freeze();
        return route;

        Point3D Point(double along, double across, double y)
        {
            var (x, z) = stair.Point(along, across);
            return new Point3D(x, y, z);
        }

        void Face(Point3D a, Point3D b, Point3D c, Point3D d, string color)
        {
            if (stair.AlongX)
                shapes.Quad(d, c, b, a, color);
            else
                shapes.Quad(a, b, c, d, color);
        }
    }

    private static Model3D DrawCavernPortal(TravelPoint point, string title, double turn)
    {
        var gate = new Blocks();
        var x = point.X;
        var z = point.Z;
        var floor = point.Y;
        var inside = floor < 0;
        var cap = inside ? 3.07 : 2.63;
        foreach (var side in new[] { -1, 1 })
        {
            gate.Box(x + side * 1.37 - 0.25, floor - 0.12, z - 0.41, 0.50, cap, 0.82, "#58404C");
            gate.Box(x + side * 1.37 - 0.13, floor + 1.45, z + 0.02, 0.26, 0.22, 0.48, "#F09A58");
        }
        gate.Box(x - 1.61, floor + cap - 0.23, z - 0.41, 3.22, 0.36, 0.82, "#614951");
        var labelZ = z + 0.47;
        var labelY = floor + cap - 0.54 - GroundAt(x, labelZ);
        var scene = new Model3DGroup { Children = { gate.Build(), TownServiceSign(title.ToUpperInvariant(), x, labelZ, labelY) } };
        if (turn != 0)
            scene.Transform = new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), turn),
                new Point3D(x, floor, z));
        scene.Freeze();
        return scene;
    }
}
