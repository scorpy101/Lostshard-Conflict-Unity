using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal static class ConflictWaterside
{
    internal static (Model3DGroup Building, Model3DGroup Wheel, Point3D Axle) Mill(ConflictWorld world)
    {
        var side = world.Highland ? -1 : 1;
        var x = world.Road(world.CrossingZ) + 10.5 * side;
        var z = world.RiverZ(x) + 4.45;
        var floor = world.Height(x, z);
        var cobble = "#8A887A";
        var wood = "#765747";
        var frame = new Blocks();
        var roof = new Shapes();
        var lights = new Shapes();
        frame.Box(x - 2.63, floor - 1.20, z - 1.91, 5.26, 2.15, 3.82, cobble);
        frame.Box(x - 2.63, floor + 0.85, z - 1.87, 5.26, 2.30, 3.74, "#BAA287");
        frame.Box(x - 2.83, floor + 2.98, z - 2.10, 5.66, 0.22, 4.18, wood);
        roof.Roof(x - 2.94, x + 2.94, z - 2.21, z + 2.22, floor + 3.18, floor + 4.58,
            "#80604E", "#946650", wood);
        frame.Box(x + 1.44, floor + 3.17, z + 0.50, 0.58, 1.30, 0.58, cobble);
        frame.Box(x + 1.35, floor + 4.35, z + 0.41, 0.76, 0.21, 0.76, "#686C68");
        for (var board = -2; board <= 2; board++)
        {
            var u = x + board * 1.06;
            frame.Box(u - 0.08, floor + 0.84, z - 1.95, 0.16, 2.28, 0.14, wood);
            if (board == 2)
                continue;
            var center = u + 0.53;
            frame.Box(center - 0.26, floor + 1.48, z - 2.00, 0.52, 0.73, 0.23, wood);
            lights.Quad(new(center - 0.18, floor + 1.56, z - 2.02), new(center - 0.18, floor + 2.13, z - 2.02),
                new(center + 0.18, floor + 2.13, z - 2.02), new(center + 0.18, floor + 1.56, z - 2.02), "#DCA968");
            frame.Box(center - 0.30, floor + 1.44, z - 2.08, 0.60, 0.07, 0.22, wood);
        }
        var building = new Model3DGroup
        {
            Children = { frame.Build(color => ConflictMaterials.Surface(color, color == wood)), roof.Build(), lights.Build(emissive: true) }
        };
        building.Freeze();

        var wheel = new Shapes(20);
        var axle = new Point3D(x + 0.14, world.RiverLevel + 1.36, world.RiverZ(x) + 1.72);
        const int spokes = 12;
        for (var i = 0; i < spokes; i++)
        {
            var angle = i * Math.Tau / spokes;
            var next = (i + 1) * Math.Tau / spokes;
            foreach (var depth in new[] { -0.28, 0.19 })
            {
                wheel.Quad(Rim(angle, 1.32, depth), Rim(angle, 1.54, depth), Rim(next, 1.54, depth), Rim(next, 1.32, depth), wood);
                wheel.Quad(Rim(next, 1.32, depth), Rim(next, 1.54, depth), Rim(angle, 1.54, depth), Rim(angle, 1.32, depth), wood);
            }
            wheel.Quad(Rim(angle, 1.54, -0.28), Rim(angle, 1.54, 0.23), Rim(next, 1.54, 0.23), Rim(next, 1.54, -0.28), "#8B6A51");
            wheel.Quad(Rim(angle + 0.04, 0.13, -0.32), Rim(angle + 0.045, 1.42, -0.32),
                Rim(angle - 0.045, 1.42, -0.32), Rim(angle - 0.04, 0.13, -0.32), "#9B7658");
            wheel.Quad(Rim(angle, 1.46, -0.38), Rim(angle, 1.46, 0.32),
                Rim(angle, 1.64, 0.32), Rim(angle, 1.64, -0.38), "#9B7658");
        }
        wheel.Ellipsoid(axle.X, axle.Y, axle.Z - 0.22, 0.21, 0.21, 0.22, "#AC8B63", 16);
        return (building, wheel.Build(), axle);

        Point3D Rim(double angle, double radius, double offset) =>
            axle + new Vector3D(radius * Math.Cos(angle), radius * Math.Sin(angle), offset);
    }

    internal static Model3DGroup Stream(ConflictWorld world, int cx, int cz, bool near)
    {
        var shapes = new Shapes(12);
        var size = world.Settings.ChunkSize;
        var left = cx * size;
        var back = cz * size;
        var water = new[] { "#4E8584", "#578E8C", "#619791", "#6A9C96", "#79A69D" };
        var bank = ConflictWorld.RiverHalfWidth;
        for (var x = left; x < left + size; x++)
        {
            var a = world.RiverZ(x);
            var b = world.RiverZ(x + 1);
            if (Math.Max(a, b) < back - bank || Math.Min(a, b) > back + size + bank)
                continue;
            if (world.Chunk((a + b) / 2) != cz)
                continue;

            for (var strip = 0; strip < water.Length; strip++)
            {
                var s = -bank + 2 * bank * strip / water.Length;
                var t = -bank + 2 * bank * (strip + 1) / water.Length;
                var shade = strip is 0 or 4 ? 4 : strip == 2 ? 0 : 1 + (int)(world.Sample(x / 3, strip) * 2);
                var w = Math.Sin(x * 0.74) * 0.13;
                var v = Math.Sin((x + 1) * 0.74) * 0.13;
                var outside = strip == 0 ? 0 : 1;
                var inside = strip == water.Length - 1 ? 0 : 1;
                shapes.Quad(At(x, a + s + w * outside), At(x, a + t + w * inside),
                    At(x + 1, b + t + v * inside), At(x + 1, b + s + v * outside), water[shade]);
            }
            if (!near || world.Sample(x, 575) < 0.33)
                continue;

            var ripple = (world.Sample(x, 599) - 0.5) * 3.55;
            var length = 0.26 + world.Sample(x, 581) * 0.64;
            shapes.Quad(At(x, a + ripple, 0.012), At(x + 0.19, a + ripple + 0.055, 0.012),
                At(x + length, b * length + a * (1 - length) + ripple, 0.012), At(x + 0.15, a + ripple - 0.04, 0.012),
                world.Sample(x, 596) > 0.68 ? "#B7D6C3" : "#85B6AC");
        }
        return shapes.Build();

        Point3D At(double x, double z, double extra = 0) => new(x, world.RiverLevel + extra, z);
    }

    internal static Model3DGroup Bridge(ConflictWorld world)
    {
        var beams = new Shapes();
        var fittings = new Blocks();
        var width = world.Settings.RoadHalfWidth + 0.19;
        var crossing = world.CrossingZ;
        var boards = new[] { "#896447", "#997456", "#A77E5A", "#97694C", "#AC8663" };
        const int count = 28;
        const double reach = 5.15;
        const double step = reach * 2 / count;
        for (var board = 0; board < count; board++)
        {
            var z = crossing - reach + board * step;
            var front = z + step - 0.025;
            var a = At(z, -width, 0.015);
            var b = At(front, -width, 0.015);
            var c = At(front, width, 0.015);
            var d = At(z, width, 0.015);
            var color = boards[(int)(world.Sample(board, 619) * boards.Length)];
            var down = new Vector3D(0, 0.11, 0);
            beams.Quad(a, b, c, d, color);
            beams.Quad(d, c, c - down, d - down, "#584536");
            beams.Quad(b, a, a - down, b - down, "#584536");
        }
        foreach (var side in new[] { -1, 1 })
        {
            for (var segment = -2; segment <= 2; segment++)
            {
                var z = crossing + segment * 1.85;
                var pole = At(z, width * side, 0);
                fittings.Box(pole.X - 0.11, pole.Y - 0.22, pole.Z - 0.10, 0.22, 1.14, 0.22, "#68503D");
                if (segment == 2)
                    continue;
                for (var rail = 0; rail < 2; rail++)
                {
                    var rear = At(z, width * side, 0.45 + rail * 0.40);
                    var front = At(z + 1.85, width * side, 0.45 + rail * 0.40);
                    var vertical = new Vector3D(0, 0.085, 0);
                    var sideways = new Vector3D(0.11, 0, 0);
                    beams.Quad(rear, front, front - vertical, rear - vertical, "#A07854");
                    beams.Quad(front - sideways, rear - sideways, rear - sideways - vertical, front - sideways - vertical, "#8A6348");
                    beams.Quad(rear - sideways, front - sideways, front, rear, "#BD9063");
                }
            }
        }
        var model = new Model3DGroup { Children = { beams.Build(), fittings.Build() } };
        model.Freeze();
        return model;

        Point3D At(double z, double side, double height)
        {
            var x = world.Road(z) + side;
            return new Point3D(x, world.WalkSurface(x, z) + height, z);
        }
    }
}
