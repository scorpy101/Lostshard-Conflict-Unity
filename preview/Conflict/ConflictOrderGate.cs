using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal static class ConflictOrderGate
{
    internal static Model3DGroup Build(ConflictWorld world, ConflictSite site)
    {
        var x = site.X;
        var z = site.Z + 0.24;
        var floor = world.Height(x, z);
        var stone = new[] { "#A79D89", "#C4B39A", "#B7AA96", "#CDBBA2", "#ABA697" };
        var walls = new Blocks();
        var roof = new Shapes(22);
        var glow = new Shapes(12);
        var banners = new Shapes();
        for (var side = -1; side <= 1; side += 2)
        {
            var tower = x + side * 5.30;
            var left = tower - 1.51;
            var centerY = world.Height(tower, z + 0.16);
            walls.Box(left, centerY - 1.3, z - 1.61, 3.02, 7.52, 3.28, stone[0]);
            for (var row = 0; row < 15; row++)
            for (var block = 0; block < 5; block++)
            {
                var end = left + block * 0.59 + row % 2 * 0.08;
                walls.Box(end, centerY - 0.26 + row * 0.42, z + 1.53, 0.56, 0.394, 0.21,
                    stone[(row * 3 + block * 2) % stone.Length]);
            }
            walls.Box(left - 0.13, centerY + 5.68, z - 1.76, 3.28, 0.42, 3.58, stone[3]);
            TowerCap(tower, centerY + 6.05, z);
            walls.Box(tower - 0.37, centerY + 3.52, z + 1.74, 0.74, 1.24, 0.15, "#5E5A52");
            glow.Ellipsoid(tower, centerY + 4.15, z + 1.91, 0.206, 0.46, 0.05, "#C99462", 13);
            walls.Box(tower - 0.07, centerY + 3.47, z + 1.84, 0.14, 1.42, 0.17, stone[1]);
            Banner(tower, centerY + 3.08, z + 1.96, side);

            var wing = side < 0 ? x - 14 : x + 6.2;
            walls.Box(wing, floor - 1.25, z - 0.57, 7.8, 4.83, 1.71, stone[2]);
            for (var tooth = 0; tooth < 8; tooth++)
                walls.Box(wing + tooth * 0.97, floor + 3.55, z + 0.46, 0.55, 0.55, 0.74, stone[tooth % stone.Length]);
        }
        for (var lamp = -1; lamp <= 1; lamp += 2)
        {
            var u = x + lamp * 3.62;
            walls.Box(u - 0.14, floor - 0.09, z + 1.90, 0.28, 2.18, 0.24, "#765743");
            glow.Ellipsoid(u, floor + 2.12, z + 2.01, 0.145, 0.21, 0.13, "#EDB775", 10);
        }
        for (var row = 0; row < 5; row++)
        for (var slab = -4; slab <= 4; slab++)
        {
            var v = z + 1.5 + row * 1.11;
            var u = x + slab * 0.78 + row % 2 * 0.26;
            var center = world.Height(u, v);
            var a = new Point3D(u - 0.36, center + 0.035, v - 0.50);
            var b = new Point3D(u - 0.36, center + 0.035, v + 0.50);
            var c = new Point3D(u + 0.36, center + 0.035, v + 0.50);
            var d = new Point3D(u + 0.36, center + 0.035, v - 0.50);
            roof.Quad(a, b, c, d, stone[(slab + row + 10) % stone.Length]);
        }
        for (var house = 0; house < 11; house++)
        {
            var side = house % 2 == 0 ? -1 : 1;
            var u = x + side * (4.5 + house / 2 * 1.88);
            var v = z - 6.1 - (house / 2 % 3) * 2.9;
            var y = world.Height(u, v);
            var height = 2.9 + world.Sample(house, 391) * 3.2;
            walls.Box(u - 1.38, y - 0.37, v - 1.13, 2.76, height, 2.26, stone[(house + 1) % stone.Length]);
            roof.Roof(u - 1.55, u + 1.55, v - 1.29, v + 1.29, y + height - 0.37, y + height + 0.62,
                house % 3 == 0 ? "#8E7773" : "#9C6A5C", "#BA8370", "#9D7463");
        }
        var gate = new Model3DGroup
        {
            Children = { walls.Build(color => ConflictMaterials.Surface(color, false)), roof.Build(), banners.Build(), glow.Build(emissive: true) }
        };
        gate.Freeze();
        return gate;

        void TowerCap(double cx, double y, double cz)
        {
            const int sides = 18;
            var tiers = new Point3D[5, sides];
            for (var row = 0; row < 5; row++)
            for (var i = 0; i < sides; i++)
            {
                var angle = i * Math.Tau / sides;
                var radius = (1.88 - row * 0.32) * (1 + 0.05 * Math.Sin(i * 1.2));
                tiers[row, i] = new(cx + radius * Math.Cos(angle), y + row * 0.34, cz + radius * Math.Sin(angle));
            }
            roof.SmoothRings(tiers, "#936759", new Point3D(cx, y, cz), new Point3D(cx, y + 1.84, cz));
        }

        void Banner(double cx, double y, double cz, int side)
        {
            var points = new[]
            {
                new Point3D(cx - 0.60, y, cz), new Point3D(cx + 0.60, y, cz),
                new Point3D(cx + 0.53, y - 1.78, cz + 0.13 * side), new Point3D(cx, y - 2.01, cz + 0.12),
                new Point3D(cx - 0.54, y - 1.78, cz + 0.13 * side)
            };
            for (var corner = 1; corner < points.Length - 1; corner++)
            {
                banners.Triangle(points[0], points[corner], points[corner + 1], "#3B587E");
                banners.Triangle(points[0], points[corner + 1], points[corner], "#3B587E");
            }
            var symbol = new Point3D(cx, y - 0.89, cz + 0.151);
            banners.Quad(symbol + new Vector3D(-0.22, 0, 0), symbol + new Vector3D(0, -0.43, 0),
                symbol + new Vector3D(0.22, 0, 0), symbol + new Vector3D(0, 0.43, 0), "#E1BE74");
            walls.Box(cx - 0.72, y - 0.025, cz - 0.08, 1.44, 0.09, 0.17, "#896647");
        }
    }
}
