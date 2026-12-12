using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal static class ConflictWayhouse
{
    internal static Model3DGroup Build(ConflictWorld world, ConflictSite site)
    {
        var x = site.X;
        var z = site.Z - 0.5;
        var y = world.Height(x, z);
        var front = z - 2.14;
        var rear = z + 2.14;
        var stone = world.Settings.Style?.WayhouseStone ?? ["#B7A68E", "#C3B29A", "#A4907B", "#C9B79B"];
        var timber = "#8A5939";
        var oak = "#AD784C";
        var roofColors = world.Settings.Style?.WayhouseRoof ?? ["#8E5342", "#9B5E4A", "#A16B55", "#875145", "#AF7356"];
        var walls = new Blocks();
        var craft = new Shapes(18);
        var lights = new Shapes(16);

        walls.Box(x - 2.62, y - 1.15, front + 0.12, 5.24, 1.95, rear - front, "#B2A08A");
        walls.Box(x - 2.5, y + 0.8, front + 0.16, 5, 2.22, rear - front - 0.28, "#BBA287");
        for (var course = 0; course < 5; course++)
        for (var block = -5; block <= 5; block++)
        {
            var midpoint = block * 0.46 + (course % 2) * 0.16;
            var level = course * 0.31 - 0.58;
            if (Math.Abs(midpoint) > 2.50 || (level > -0.1 && Math.Abs(midpoint) < 0.94))
                continue;
            walls.Box(x + midpoint - 0.22, y + level, front - 0.07 - (block + 5) % 3 * 0.012,
                0.437, 0.291, 0.27, stone[(block + 10 + course * 3) % stone.Length]);
        }
        for (var side = -1; side <= 1; side += 2)
        {
            walls.Box(x + side * 2.44 - 0.14, y + 0.65, front - 0.12, 0.28, 2.48, 0.38, timber);
            walls.Box(x + side * 2.51 - 0.14, y + 2.77, front - 0.32, 0.34, 0.27, 0.68, oak);
            Beam(new Point3D(x + side * 2.44, y + 2.61, front - 0.075), new Point3D(x + side * 1.73, y + 2.98, front - 0.075), 0.12, timber);
            LowerWindow(x + side * 1.67);
            var edge = x + side * 2.53;
            var pane = edge + side * 0.027;
            foreach (var support in new[] { front + 0.21, z + 0.19, rear - 0.18 })
                walls.Box(edge - 0.10, y + 0.55, support - 0.11, 0.20, 2.45, 0.22, timber);
            walls.Box(edge - 0.12, y + 0.64, front + 0.06, 0.24, 0.18, 4.22, oak);
            walls.Box(edge - 0.12, y + 2.67, front + 0.06, 0.24, 0.18, 4.22, timber);
            for (var course = 0; course < 4; course++)
            for (var block = 0; block < 8; block++)
            {
                var end = front + block * 0.52 + (course % 2) * 0.18;
                walls.Box(edge - (side == -1 ? 0.15 : 0.018), y + course * 0.32 - 0.64, end, 0.17,
                    0.295, 0.49, stone[(course * 3 + block) % stone.Length]);
            }
            for (var window = 0; window < 2; window++)
            {
                var center = z + (window == 0 ? -0.95 : 1.10);
                walls.Box(edge - 0.11, y + 1.22, center - 0.47, 0.24, 0.89, 0.94, timber);
                for (var strip = -1; strip <= 1; strip++)
                {
                    var u = center + strip * 0.23 - 0.095;
                    var a = new Point3D(pane + side * 0.12, y + 1.35, u);
                    var b = new Point3D(a.X, y + 1.96, u);
                    var c = new Point3D(a.X, b.Y, u + 0.19);
                    var d = new Point3D(a.X, a.Y, c.Z);
                    lights.Quad(a, b, c, d, strip == 0 ? "#E4BD84" : "#C99862");
                    lights.Quad(d, c, b, a, strip == 0 ? "#E4BD84" : "#C99862");
                }
                walls.Box(edge - 0.14, y + 1.14, center - 0.60, 0.29, 0.10, 1.19, oak);
            }
        }
        walls.Box(x - 2.52, y + 2.80, front - 0.20, 5.04, 0.22, 0.45, oak);
        walls.Box(x - 0.93, y - 0.16, front - 0.64, 1.86, 0.20, 0.73, stone[0]);
        walls.Box(x - 0.79, y + 0.04, front - 0.42, 1.58, 0.20, 0.54, stone[1]);

        for (var board = -5; board <= 5; board++)
        {
            var width = board * 0.13;
            var end = 1.52 + Math.Sqrt(Math.Max(0, 0.69 * 0.69 - width * width)) * 0.71;
            walls.Box(x + width - 0.060, y + 0.23, front - 0.11, 0.12, end - 0.23, 0.14,
                board % 2 == 0 ? "#986940" : "#A47548");
        }
        walls.Box(x - 0.72, y + 0.82, front - 0.165, 1.44, 0.10, 0.09, "#785137");
        craft.Ellipsoid(x + 0.28, y + 0.99, front - 0.23, 0.077, 0.08, 0.047, "#D1A75D", 12);
        StoneArch(0.73, 0.23, 1.53, -0.21, stone);
        StoneArch(1.08, 0.15, 1.73, -0.12, [oak, timber, "#A97448"]);

        for (var segment = 0; segment < 18; segment++)
        {
            var a = segment * Math.PI / 18;
            var b = (segment + 1) * Math.PI / 18;
            var outer = 2.55;
            var start = Roof(a, front + 0.10, outer);
            var end = Roof(b, front + 0.10, outer);
            Quad(start, end, new Point3D(end.X, y + 2.83, front + 0.10),
                new Point3D(start.X, y + 2.83, front + 0.10), "#BCA389");
            Quad(Roof(a, front - 0.37, outer), Roof(a, rear + 0.37, outer),
                Roof(b, rear + 0.37, outer), Roof(b, front - 0.37, outer), "#734738");
            for (var row = 0; row < 11; row++)
            {
                var near = front - 0.39 + row * 0.445;
                var far = near + 0.407;
                var slope = a + 0.007;
                var next = b - 0.025;
                Quad(Roof(slope, near, outer + 0.032), Roof(slope, far, outer + 0.032),
                    Roof(next, far, outer + 0.032), Roof(next, near, outer + 0.032),
                    roofColors[(segment * 13 + row * 7) % roofColors.Length]);
            }
            Quad(Roof(a, front - 0.39, outer - 0.16), Roof(b, front - 0.39, outer - 0.16),
                Roof(b, front - 0.39, outer + 0.05), Roof(a, front - 0.39, outer + 0.05), oak);
        }
        for (var board = -5; board <= 5; board++)
        {
            var u = board * 0.16;
            var top = 3.43 + Math.Sqrt(Math.Max(0, 0.90 * 0.90 - u * u)) * 0.52;
            walls.Box(x + u - 0.07, y + 2.99, front - 0.07, 0.14, top - 2.99, 0.18, "#685A4F");
            var left = x + u - 0.062;
            var right = x + u + 0.062;
            var glass = front - 0.081;
            lights.Quad(new(left, y + 3.04, glass), new(left, y + top - 0.06, glass),
                new(right, y + top - 0.06, glass), new(right, y + 3.04, glass),
                board % 3 == 0 ? "#C79D65" : "#E1B87A");
        }
        walls.Box(x - 0.98, y + 3.32, front - 0.18, 1.96, 0.062, 0.21, timber);
        StoneArch(0.91, 0.13, 3.43, -0.20, [timber, oak]);
        walls.Box(x + 1.42, y + 3.35, z + 0.48, 0.65, 1.16, 0.66, stone[2]);
        walls.Box(x + 1.33, y + 4.40, z + 0.39, 0.83, 0.16, 0.84, stone[1]);
        walls.Box(x - 0.035, y + 2.19, front - 0.37, 0.07, 0.40, 0.08, timber);
        lights.Ellipsoid(x, y + 2.17, front - 0.34, 0.115, 0.165, 0.106, "#E5A85D", 12);

        var house = new Model3DGroup
        {
            Children =
            {
                walls.Build(color => ConflictMaterials.Surface(color, color == timber || color == oak ||
                    color is "#986940" or "#A47548" or "#785137")),
                craft.Build(), lights.Build(emissive: true)
            }
        };
        house.Freeze();
        return house;

        void LowerWindow(double center)
        {
            walls.Box(center - 0.52, y + 1.03, front - 0.13, 1.04, 1.11, 0.27, timber);
            for (var u = -1; u <= 1; u++)
            for (var row = 0; row < 2; row++)
            {
                var low = y + 1.15 + row * 0.41;
                var left = center + u * 0.28 - 0.115;
                var glass = front - 0.145;
                lights.Quad(new(left, low, glass), new(left, low + 0.36, glass),
                    new(left + 0.23, low + 0.36, glass), new(left + 0.23, low, glass),
                    row == 0 ? "#CDA365" : "#E7C48B");
            }
            walls.Box(center - 0.49, y + 0.86, front - 0.38, 0.98, 0.24, 0.37, oak);
            for (var plant = 0; plant < 10; plant++)
            {
                var u = center - 0.40 + plant * 0.085;
                var v = front - 0.29 + Math.Sin(plant * 2.0) * 0.075;
                var height = 0.08 + world.Sample(plant, 112) * 0.14;
                craft.Ellipsoid(u, y + 1.09 + height * 0.5, v, 0.076, height, 0.064, "#668645", 8);
                craft.Ellipsoid(u, y + 1.12 + height, v, 0.056, 0.04, 0.05,
                    plant % 3 == 0 ? "#DEADCA" : "#E4C271", 8);
            }
        }

        void Beam(Point3D a, Point3D b, double width, string color)
        {
            var edge = b - a;
            var lateral = new Vector3D(edge.Y, -edge.X, 0);
            lateral.Normalize();
            var offset = lateral * width;
            Quad(a - offset, a + offset, b + offset, b - offset, color);
        }

        void StoneArch(double inside, double weight, double spring, double depth, string[] colors)
        {
            const int segments = 17;
            for (var i = 0; i < segments; i++)
            {
                var a = i * Math.PI / segments + 0.010;
                var b = (i + 1) * Math.PI / segments - 0.010;
                Quad(Arch(a, inside), Arch(a, inside + weight), Arch(b, inside + weight), Arch(b, inside),
                    colors[i % colors.Length]);
            }
            Point3D Arch(double angle, double radius) =>
                new(x + radius * Math.Cos(angle), y + spring + radius * Math.Sin(angle) * 0.77, front + depth);
        }

        Point3D Roof(double angle, double v, double radius) =>
            new(x + Math.Cos(angle) * radius, y + 2.81 + Math.Pow(Math.Sin(angle), 1.35) * radius * 0.70, v);

        void Quad(Point3D a, Point3D b, Point3D c, Point3D d, string color)
        {
            craft.Quad(a, b, c, d, color);
            craft.Quad(d, c, b, a, color);
        }
    }
}
