using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal static class ConflictScenery
{
    internal static Model3DGroup Sky(ConflictWorld world)
    {
        var clouds = new Shapes(12);
        for (var i = 0; i < 19; i++)
        {
            var x = (world.Sample(i, 335) - 0.5) * 220;
            var z = world.Sample(i, 336) * 265 - 27;
            var y = 31 + world.Sample(i, 337) * 18;
            var color = world.Highland ? "#9EABC6" : "#DBB9A4";
            for (var lobe = 0; lobe < 3; lobe++)
                clouds.Ellipsoid(x + (lobe - 1) * 6, y + Math.Sin(lobe) * 1.7, z + lobe * 1.2,
                    7 + world.Sample(i, lobe) * 4, 1.3 + world.Sample(i, 4 + lobe), 4, color, 11);
        }
        return clouds.Build();
    }

    internal static Model3DGroup Chunk(ConflictWorld world, int cx, int cz, bool near)
    {
        var size = world.Settings.ChunkSize;
        var decor = new Shapes(12);
        var left = cx * size;
        var back = cz * size;
        var canopyShadows = new List<Point>();

        var count = near ? 38 : 10;
        for (var i = 0; i < count; i++)
        {
            var key = cx * 97 + i;
            var x = left + world.Sample(key, cz * 79 + 8) * size;
            var z = back + world.Sample(key, cz * 79 + 9) * size;
            if (Math.Abs(x - world.Road(z)) < 4.6 || world.Sites.Any(site => site.Distance(x, z) < 8))
                continue;
            var y = world.Height(x, z);
            var roll = world.Sample(key, cz * 79 + 10);
            if (roll > 0.57)
            {
                Tree(decor, x, y, z, world.Highland, roll, near);
                if (i < 10)
                    canopyShadows.Add(new Point(x + 1, z - 0.85));
            }
            else if (roll < 0.30)
                decor.Form(x, y - 0.18, z, 0.37 + roll * 3, 0.52 + roll * 2.7,
                    0.48 + roll * 1.8, world.Highland ? "#627870" : "#898475");
            else if (near)
            {
                var flower = roll < 0.45 ? "#E2C27F" : "#CFACD4";
                for (var bloom = 0; bloom < 5; bloom++)
                {
                    var u = x + bloom * 0.25;
                    var v = z + (bloom % 3) * 0.21;
                    var level = world.Height(u, v);
                    var h = 0.13 + world.Sample(key, bloom) * 0.23;
                    var foot = new Point3D(u, level - 0.02, v);
                    var head = new Point3D(u + 0.055, level + h, v + 0.055);
                    decor.Triangle(foot - new Vector3D(0.045, 0, 0), foot + new Vector3D(0.045, 0, 0), head, "#77844F");
                    if (bloom % 2 == 0)
                        decor.Ellipsoid(head.X, head.Y, head.Z, 0.065, 0.039, 0.062, flower, 7);
                }
            }
        }

        var model = new Model3DGroup { Children = { GroundMesh(world, left, back, near, canopyShadows), decor.Build() } };
        model.Freeze();
        return model;
    }

    private static GeometryModel3D GroundMesh(ConflictWorld world, int left, int back, bool near, List<Point> shadows)
    {
        var size = world.Settings.ChunkSize;
        var step = near ? 1 : 2;
        var cells = size / step;
        var stride = cells + 1;
        var mesh = new MeshGeometry3D();
        for (var z = 0; z <= cells; z++)
        for (var x = 0; x <= cells; x++)
        {
            var wx = left + x * step;
            var wz = back + z * step;
            mesh.Positions.Add(Ground(world, wx, wz));
            var normal = new Vector3D(world.Height(wx - 0.5, wz) - world.Height(wx + 0.5, wz), 1,
                world.Height(wx, wz - 0.5) - world.Height(wx, wz + 0.5));
            normal.Normalize();
            mesh.Normals.Add(normal);
            mesh.TextureCoordinates.Add(new Point((double)x / cells, (double)z / cells));
            if (x == 0 || z == 0)
                continue;
            var a = (z - 1) * stride + x - 1;
            mesh.TriangleIndices.Add(a);
            mesh.TriangleIndices.Add(a + stride);
            mesh.TriangleIndices.Add(a + stride + 1);
            mesh.TriangleIndices.Add(a);
            mesh.TriangleIndices.Add(a + stride + 1);
            mesh.TriangleIndices.Add(a + 1);
        }
        for (var i = 0; i < cells; i++)
        {
            AddSkirt(i + 1, i);
            AddSkirt(i + cells * stride, i + cells * stride + 1);
            AddSkirt(i * stride, (i + 1) * stride);
            AddSkirt((i + 1) * stride + cells, i * stride + cells);
        }
        return new GeometryModel3D(mesh, TerrainTexture(world, left, back, near, shadows));

        void AddSkirt(int first, int second)
        {
            var bottom = mesh.Positions.Count;
            foreach (var edge in new[] { first, second })
            {
                mesh.Positions.Add(mesh.Positions[edge] + new Vector3D(0, -0.48, 0));
                mesh.Normals.Add(mesh.Normals[edge]);
                mesh.TextureCoordinates.Add(mesh.TextureCoordinates[edge]);
            }
            foreach (var index in new[] { first, second, bottom, second, bottom + 1, bottom })
                mesh.TriangleIndices.Add(index);
        }
    }

    private static DiffuseMaterial TerrainTexture(ConflictWorld world, int left, int back, bool near, List<Point> shadows)
    {
        var pixels = near ? 80 : 40;
        var size = world.Settings.ChunkSize;
        var palette = (world.Highland ? world.Settings.HighlandGrass : world.Settings.MeadowGrass)
            .Select(color => (Color)ColorConverter.ConvertFromString(color)).ToArray();
        var road = world.Highland ? Color.FromRgb(132, 117, 96) : Color.FromRgb(157, 125, 88);
        var rgb = new byte[pixels * pixels * 3];
        for (var row = 0; row < pixels; row++)
        {
            var z = back + size * row / (double)(pixels - 1);
            var roadX = world.Road(z);
            for (var column = 0; column < pixels; column++)
            {
                var x = left + size * column / (double)(pixels - 1);
                var noise = world.Detail(x, z);
                var shade = Math.Clamp(noise * (palette.Length - 1), 0, palette.Length - 1.001);
                var color = Blend(palette[(int)shade], palette[(int)shade + 1], shade % 1);
                var edge = Math.Clamp((world.Settings.RoadHalfWidth - Math.Abs(x - roadX) +
                    0.9 * (noise - 0.5)) / 0.64 + 0.50, 0, 1);
                color = Blend(color, road, edge);
                var grain = (world.Sample((int)Math.Floor(x * 19), (int)Math.Floor(z * 19)) - 0.5) * 22;
                var shadow = 0.0;
                foreach (var center in shadows)
                {
                    var dx = x - center.X;
                    var dz = z - center.Y;
                    shadow = Math.Max(shadow, 1 - (dx * dx + dz * dz) / 8.0);
                }
                var brightness = grain - shadow * 23;
                var offset = (row * pixels + column) * 3;
                rgb[offset] = Channel(color.R + brightness);
                rgb[offset + 1] = Channel(color.G + brightness);
                rgb[offset + 2] = Channel(color.B + brightness);
            }
        }
        var bitmap = BitmapSource.Create(pixels, pixels, 96, 96, PixelFormats.Rgb24, null, rgb, pixels * 3);
        var brush = new ImageBrush(bitmap) { Stretch = Stretch.Fill };
        return new DiffuseMaterial(brush);

        static byte Channel(double value) => (byte)Math.Clamp(value, 0, 255);
        static Color Blend(Color a, Color b, double t) => Color.FromRgb(
            Channel(a.R + (b.R - a.R) * t), Channel(a.G + (b.G - a.G) * t), Channel(a.B + (b.B - a.B) * t));
    }

    private static void Tree(Shapes shapes, double x, double y, double z, bool pine, double roll, bool near)
    {
        var h = 3.1 + 4.3 * roll;
        var wood = pine ? "#58483F" : "#745541";
        shapes.Rounded(x, y - 0.30, z, 0.25, h, 0.22, wood, near ? 10 : 7);
        if (pine)
        {
            for (var i = 0; i < 4; i++)
                shapes.Rounded(x + 0.16 * (i % 2), y + h * (0.27 + i * 0.15), z,
                    1.84 - i * 0.39, h * 0.39, 1.60 - i * 0.30,
                    i % 2 == 0 ? "#345F55" : "#447466", near ? 14 : 9);
        }
        else
        {
            shapes.Ellipsoid(x - 0.82, y + h * 0.69, z + 0.4, h * 0.34, h * 0.22, h * 0.31, "#607B45", near ? 11 : 7);
            shapes.Ellipsoid(x + 1.02, y + h * 0.80, z - 0.45, h * 0.36, h * 0.23, h * 0.29, "#72894F", near ? 11 : 7);
            shapes.Ellipsoid(x, y + h * 0.97, z, h * 0.32, h * 0.23, h * 0.28, "#839653", near ? 11 : 7);
        }
    }

    internal static Model3DGroup Site(ConflictWorld world, ConflictSite site)
    {
        var x = site.X;
        var z = site.Z;
        var y = world.Height(x, z);
        var stone = world.Highland ? "#879492" : "#A49C87";
        var dark = "#565D59";
        var wood = "#725038";
        var warm = "#F9CC74";
        var violet = "#AB8BE3";
        var blocks = new Blocks();
        var shapes = new Shapes(24);
        var glow = new Shapes(16);
        switch (site.Kind)
        {
            case ConflictSiteKind.Order:
                Arch(x, z, 3.1, 2.9, 0.67, stone);
                blocks.Box(x - 11, y - 1.2, z - 0.45, 8.05, 4, 1.55, stone);
                blocks.Box(x + 2.95, y - 1.2, z - 0.45, 8.05, 4, 1.55, stone);
                for (var column = 0; column < 8; column++)
                {
                    var angle = column * Math.Tau / 8;
                    var u = x + 6.2 * Math.Cos(angle);
                    var v = z - 4 + 6.2 * Math.Sin(angle);
                    shapes.Rounded(u, y + 0.6, v, 0.53, 9.5, 0.55, stone, 16);
                }
                Ring(x, y + 9.6, z - 4, 5.7, 6.7, 0.48, "#D5C099");
                break;
            case ConflictSiteKind.Village:
                Cottage(x, z, 0);
                Cottage(x - 5.9, z + 5.4, 1);
                Cottage(x + 4.9, z + 5.9, 2);
                break;
            case ConflictSiteKind.Ruin:
                Arch(x, z, 2.3, 1.8, 0.56, dark);
                Arch(x + 1.5, z + 3.3, 1.12, 0.96, 0.38, stone);
                blocks.Box(x - 4, y - 0.28, z, 2.1, 0.53, 0.7, stone);
                glow.Ellipsoid(x - 1.55, y + 0.25, z - 0.14, 0.22, 0.34, 0.17, violet, 8);
                break;
            case ConflictSiteKind.Quarry:
                shapes.Form(x, y - 0.45, z, 2.6, 3.25, 2.03, dark, 10);
                shapes.Form(x + 2.5, y - 0.40, z + 0.8, 1.33, 2.34, 1.62, stone, 10);
                for (var i = 0; i < 5; i++)
                    glow.Ellipsoid(x - 0.65 + i * 0.38, y + 0.65 + i * 0.32, z - 1.44,
                        0.21, 0.40, 0.17, i % 2 == 0 ? violet : "#89B3D3", 8);
                break;
            case ConflictSiteKind.Portal:
            case ConflictSiteKind.PortalExit:
                Arch(x, z, 1.8, 2.05, 0.55, stone);
                glow.Ellipsoid(x, y + 1.48, z, 1.18, 1.61, 0.075, "#4455A6", 24);
                glow.Ellipsoid(x + 0.38, y + 1.66, z - 0.083, 0.52, 1.20, 0.027, "#7255B4", 20);
                if (site.Kind == ConflictSiteKind.Portal)
                {
                    Cottage(x + (x > world.Road(z) ? 4.3 : -4.3), z + 3, 0, 0.65);
                    blocks.Box(x - 0.35, y - 0.1, z - 3, 0.16, 2.16, 0.16, wood);
                    glow.Ellipsoid(x - 0.27, y + 2.1, z - 2.93, 0.20, 0.24, 0.18, warm, 9);
                }
                break;
            case ConflictSiteKind.Chaos:
                shapes.Form(x - 5.2, y - 1.4, z + 2, 4.6, 10, 4.1, dark, 10);
                shapes.Form(x + 5.2, y - 1.4, z + 2, 4.5, 9, 4.3, dark, 10);
                shapes.Ellipsoid(x, y + 5, z + 0.7, 3.85, 3.64, 2.65, "#ACA29A", 24);
                shapes.Ellipsoid(x, y + 2.76, z - 0.03, 2.65, 1.48, 2.0, "#ACA29A", 22);
                shapes.Ellipsoid(x, y + 1.8, z - 1.7, 2.10, 1.58, 0.72, "#302D33", 20);
                for (var side = -1; side <= 1; side += 2)
                {
                    shapes.Ellipsoid(x + side * 1.43, y + 5.5, z - 1.52, 0.97, 0.99, 0.58, "#302D33", 18);
                    glow.Ellipsoid(x + side * 1.40, y + 3.70, z - 2.0, 0.34, 2.0, 0.27, "#F28448", 14);
                }
                shapes.Ellipsoid(x, y + 4.56, z - 1.75, 0.40, 0.46, 0.28, "#452E30", 12);
                break;
        }
        var result = new Model3DGroup { Children = { blocks.Build(), shapes.Build(), glow.Build(emissive: true) } };
        result.Freeze();
        return result;

        void Cottage(double cx, double cz, int variation, double scale = 1)
        {
            var baseY = world.Height(cx, cz);
            var w = 2.0 * scale;
            var d = 1.5 * scale;
            var wall = variation == 1 ? "#B39980" : "#B7A590";
            blocks.Box(cx - w, baseY - 0.7, cz - d, 2 * w, 1.07 * scale + 0.7, 2 * d, stone);
            blocks.Box(cx - w + 0.10, baseY + 0.26 * scale, cz - d + 0.08, 2 * w - 0.2, 1.9 * scale, 2 * d - 0.16, wall);
            for (var course = 0; course < 2; course++)
            for (var brick = 0; brick < 6; brick++)
            {
                var u = cx - w + (brick * 0.65 + 0.07 + course * 0.10) * scale;
                blocks.Box(u, baseY + (-0.12 + course * 0.23) * scale, cz - d - 0.055, 0.60 * scale,
                    0.19 * scale, 0.11, (brick + course) % 3 == 0 ? "#94918B" : "#B3A99A");
            }
            foreach (var u in new[] { -w, w - 0.16 })
                blocks.Box(cx + u, baseY + 0.14, cz - d - 0.08, 0.18, 2.23 * scale, 2 * d + 0.16, wood);
            blocks.Box(cx - w, baseY + 1.97 * scale, cz - d - 0.09, 2 * w, 0.17, 2 * d + 0.18, wood);
            var roofColor = variation == 2 ? "#565E66" : "#885B46";
            var warmRoof = variation == 2 ? "#65717D" : "#A57252";
            var roofHalf = w + 0.16;
            var eave = baseY + 2.16 * scale;
            var peak = baseY + 3.35 * scale;
            shapes.Roof(cx - roofHalf, cx + roofHalf, cz - d - 0.26, cz + d + 0.26, eave, peak, roofColor, warmRoof, wood);
            for (var side = -1; side <= 1; side += 2)
            for (var strip = 0; strip < 5; strip++)
            {
                var t = (strip + 0.48) / 5.0;
                var outer = t + 0.045;
                var startX = cx + side * (1 - t) * roofHalf;
                var endX = cx + side * (1 - outer) * roofHalf;
                var startY = eave + (peak - eave) * t + 0.021;
                var endY = eave + (peak - eave) * outer + 0.021;
                var front = cz - d - 0.27;
                var rear = cz + d + 0.27;
                var a = new Point3D(startX, startY, front);
                var b = new Point3D(startX, startY, rear);
                var c = new Point3D(endX, endY, rear);
                var f = new Point3D(endX, endY, front);
                if (side == -1) shapes.Quad(a, b, c, f, warmRoof);
                else shapes.Quad(f, c, b, a, roofColor);
            }
            blocks.Box(cx - 0.35 * scale, baseY + 0.12, cz - d - 0.105, 0.70 * scale, 1.30 * scale, 0.16, wood);
            blocks.Box(cx - 0.55 * scale, baseY - 0.16, cz - d - 0.58 * scale, 1.10 * scale, 0.23 * scale, 0.68 * scale, stone);
            blocks.Box(cx + 0.72 * scale, baseY + 2.55 * scale, cz + 0.42 * scale, 0.48 * scale, 0.88 * scale, 0.48 * scale, stone);
            foreach (var offset in new[] { -1.04, 1.04 })
            {
                var wx = cx + offset * scale;
                blocks.Box(wx - 0.29 * scale, baseY + 0.96 * scale, cz - d - 0.11, 0.58 * scale, 0.64 * scale, 0.12, wood);
                glow.Quad(new(wx - 0.22 * scale, baseY + 1.03 * scale, cz - d - 0.13),
                    new(wx - 0.22 * scale, baseY + 1.52 * scale, cz - d - 0.13),
                    new(wx + 0.22 * scale, baseY + 1.52 * scale, cz - d - 0.13),
                    new(wx + 0.22 * scale, baseY + 1.03 * scale, cz - d - 0.13), warm);
                blocks.Box(wx - 0.035 * scale, baseY + 1.00 * scale, cz - d - 0.18, 0.07 * scale, 0.57 * scale, 0.08, wood);
                blocks.Box(wx - 0.25 * scale, baseY + 1.27 * scale, cz - d - 0.19, 0.50 * scale, 0.058 * scale, 0.08, wood);
            }
        }

        void Arch(double cx, double cz, double radius, double spring, double wall, string color)
        {
            for (var side = -1; side <= 1; side += 2)
                blocks.Box(cx + side * radius - (side < 0 ? wall : 0), y - 0.80, cz - 0.45, wall, spring + 0.80, 0.90, color);
            for (var i = 0; i < 14; i++)
            {
                var a = i * Math.PI / 14;
                var b = (i + 1) * Math.PI / 14;
                AddArc(a, b, radius, radius + wall, cz - 0.45);
                AddArc(b, a, radius, radius + wall, cz + 0.45);
                shapes.Quad(At(a, radius, cz + 0.45), At(a, radius, cz - 0.45),
                    At(b, radius, cz - 0.45), At(b, radius, cz + 0.45), color);
                shapes.Quad(At(b, radius + wall, cz + 0.45), At(b, radius + wall, cz - 0.45),
                    At(a, radius + wall, cz - 0.45), At(a, radius + wall, cz + 0.45), color);
            }
            void AddArc(double a, double b, double inner, double outer, double depth) =>
                shapes.Quad(At(a, inner, depth), At(a, outer, depth), At(b, outer, depth), At(b, inner, depth), color);
            Point3D At(double angle, double r, double depth) =>
                new(cx + Math.Cos(angle) * r, y + spring + Math.Sin(angle) * r, depth);
        }

        void Ring(double cx, double height, double cz, double inner, double outer, double thickness, string color)
        {
            for (var i = 0; i < 44; i++)
            {
                var a = i * Math.Tau / 44;
                var b = (i + 1) * Math.Tau / 44;
                Point3D At(double angle, double radius, double dy) =>
                    new(cx + Math.Cos(angle) * radius, height + dy, cz + Math.Sin(angle) * radius);
                shapes.Quad(At(a, inner, thickness), At(b, inner, thickness), At(b, outer, thickness), At(a, outer, thickness), color);
                shapes.Quad(At(a, outer, 0), At(a, outer, thickness), At(b, outer, thickness), At(b, outer, 0), color);
                shapes.Quad(At(b, inner, 0), At(b, inner, thickness), At(a, inner, thickness), At(a, inner, 0), color);
            }
        }
    }

    internal static Point3D Ground(ConflictWorld world, double x, double z) => new(x, world.Height(x, z), z);
}
