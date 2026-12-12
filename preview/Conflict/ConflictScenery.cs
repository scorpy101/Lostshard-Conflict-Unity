using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal static class ConflictScenery
{
    private const int PersistentTrees = 20;

    private readonly record struct CastShadow(double X, double Z, double Length, double Width, double Strength)
    {
        internal double Opacity(double x, double z)
        {
            var dx = x - X;
            var dz = z - Z;
            var ray = (-dx * 0.85 + dz * 0.53) / Length;
            var across = (dx * 0.53 + dz * 0.85) / Width;
            var distance = 1 - ray * ray - across * across;
            return distance > 0 ? distance * distance * Strength : 0;
        }
    }

    internal static Model3DGroup Chunk(ConflictWorld world, int cx, int cz, bool near)
    {
        var size = world.Settings.ChunkSize;
        var decor = new Shapes(12);
        var left = cx * size;
        var back = cz * size;
        var shadows = LandscapeShadows(world, cx, cz);

        var count = near ? 38 : PersistentTrees;
        for (var i = 0; i < count; i++)
        {
            var key = cx * 97 + i;
            var (x, z, roll) = PlantSite(world, cx, cz, i);
            if (Occupied(world, x, z))
                continue;
            var y = world.Height(x, z);
            if (roll > 0.57 && i < PersistentTrees)
            {
                var conifer = world.Highland && world.Sample(key, cz * 79 + 11) > 0.42;
                Tree(decor, x, y, z, conifer, roll, near);
            }
            else if (roll < 0.30)
            {
                var radius = 0.37 + roll * 3.8;
                var height = 0.46 + roll * 4.1;
                var rotation = world.Sample(key, cz * 79 + 13) * Math.Tau;
                Boulder(decor, x, y - 0.27, z, radius, height, rotation, world.Highland, near);
                if (near && roll > 0.22)
                    Boulder(decor, x + Math.Sin(rotation) * radius * 1.01, y - 0.16, z + Math.Cos(rotation) * radius / 2,
                        radius * 0.67, height * 0.57, rotation + 2, world.Highland, near);
            }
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

        if (near)
        {
            ScatterVerge(world, cx, cz, decor);
            RiverPlants(world, cx, cz, decor);
        }
        var model = new Model3DGroup
        {
            Children = { GroundMesh(world, left, back, near, shadows), decor.Build(), ConflictWaterside.Stream(world, cx, cz, near) }
        };
        model.Freeze();
        return model;
    }

    private static (double X, double Z, double Roll) PlantSite(ConflictWorld world, int cx, int cz, int index)
    {
        var size = world.Settings.ChunkSize;
        var key = cx * 97 + index;
        return (size * (cx + world.Sample(key, cz * 79 + 8)), size * (cz + world.Sample(key, cz * 79 + 9)),
            world.Sample(key, cz * 79 + 10));
    }

    private static bool Occupied(ConflictWorld world, double x, double z) =>
        Math.Abs(x - world.Road(z)) < 4.6 || Math.Abs(z - world.RiverZ(x)) < 3.5 ||
        world.ForkRoad(z) is { } branch && Math.Abs(x - branch) < 3.7 ||
        world.Sites.Any(site => site.Distance(x, z) < 8);

    private static IReadOnlyList<CastShadow> LandscapeShadows(ConflictWorld world, int cx, int cz)
    {
        var shadows = new List<CastShadow>();
        var size = world.Settings.ChunkSize;
        for (var dx = -1; dx <= 1; dx++)
        for (var dz = -1; dz <= 1; dz++)
        for (var plant = 0; plant < PersistentTrees; plant++)
        {
            var (x, z, roll) = PlantSite(world, cx + dx, cz + dz, plant);
            if (roll < 0.57 || Occupied(world, x, z))
                continue;
            var h = 4.1 + 4.6 * (roll - 0.57) / 0.43;
            var centerX = x - 0.61 * h;
            var centerZ = z + 0.37 * h;
            if (Touches(centerX, centerZ, h))
                shadows.Add(new(centerX, centerZ, h * 0.76, h * (world.Highland ? 0.30 : 0.38), 0.59));
        }
        foreach (var site in world.Sites)
        {
            var village = site.Kind is ConflictSiteKind.Village or ConflictSiteKind.RemoteVillage;
            if (Touches(site.X - 1.5, site.Z + 0.85, 10))
                shadows.Add(new(site.X - 1.5, site.Z + 0.85, village ? 7.0 : 4.8, village ? 5.0 : 2.7, 0.46));
        }
        return shadows;

        bool Touches(double x, double z, double radius) =>
            x + radius >= cx * size && x - radius <= (cx + 1) * size &&
            z + radius >= cz * size && z - radius <= (cz + 1) * size;
    }

    private static GeometryModel3D GroundMesh(ConflictWorld world, int left, int back, bool near, IReadOnlyList<CastShadow> shadows)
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

    private static DiffuseMaterial TerrainTexture(ConflictWorld world, int left, int back, bool near, IReadOnlyList<CastShadow> shadows)
    {
        var pixels = near ? 112 : 48;
        var size = world.Settings.ChunkSize;
        var palette = (world.Highland ? world.Settings.HighlandGrass : world.Settings.MeadowGrass)
            .Select(color => (Color)ColorConverter.ConvertFromString(color)).ToArray();
        var road = world.Highland ? Color.FromRgb(132, 117, 96) : Color.FromRgb(157, 125, 88);
        var rgb = new byte[pixels * pixels * 3];
        for (var row = 0; row < pixels; row++)
        {
            var z = back + size * row / (double)(pixels - 1);
            var roadX = world.Road(z);
            var forkX = world.ForkRoad(z);
            for (var column = 0; column < pixels; column++)
            {
                var x = left + size * column / (double)(pixels - 1);
                var noise = world.Detail(x, z);
                var shade = Math.Clamp(noise * (palette.Length - 1), 0, palette.Length - 1.001);
                var color = Blend(palette[(int)shade], palette[(int)shade + 1], shade % 1);
                var verge = world.Settings.RoadHalfWidth - Math.Abs(x - roadX);
                if (forkX is { } fork)
                    verge = Math.Max(verge, world.Settings.RoadHalfWidth * 0.72 - Math.Abs(x - fork));
                var edge = Math.Clamp((verge +
                    0.9 * (noise - 0.5)) / 0.64 + 0.50, 0, 1);
                color = Blend(color, road, edge);
                var shore = 1 - Math.Clamp((Math.Abs(z - world.RiverZ(x)) - 2.1) / 1.65, 0, 1);
                color = Blend(color, Color.FromRgb(105, 103, 79), shore * 0.85);
                var grit = (world.Sample((int)Math.Floor(x * 19), (int)Math.Floor(z * 19)) - 0.5) * 15;
                var grain = (world.SurfaceGrain(x, z) - 0.5) * 32 + grit;
                var shadow = 0.0;
                foreach (var center in shadows)
                    shadow = Math.Max(shadow, center.Opacity(x, z));
                var brightness = grain - shadow * 71;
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

    private static void Boulder(Shapes shapes, double x, double y, double z, double radius, double height,
        double phase, bool highland, bool near)
    {
        var sides = near ? 10 : 7;
        var rings = new Point3D[3, sides];
        for (var ring = 0; ring < 3; ring++)
        for (var side = 0; side < sides; side++)
        {
            var angle = side * Math.Tau / sides + phase;
            var outline = 0.81 + Math.Sin(side * 2.9 + phase) * 0.15 + (ring == 1 ? 0.17 : 0);
            var r = radius * outline * (ring == 2 ? 0.68 : 1);
            rings[ring, side] = new Point3D(x + r * Math.Cos(angle) + ring * radius * 0.13,
                y + height * (ring * 0.36 + 0.10 * Math.Sin(side * 1.9 + phase)),
                z + r * Math.Sin(angle) * 0.76);
        }
        shapes.SmoothRings(rings, highland ? "#697D7A" : "#918779", null,
            new Point3D(x + radius * 0.27, y + height * 0.88, z));
    }

    private static void ScatterVerge(ConflictWorld world, int cx, int cz, Shapes foliage)
    {
        var size = world.Settings.ChunkSize;
        var flowers = world.Highland
            ? new[] { "#9A9EC4", "#B5BAC9", "#C8B4D1" }
            : new[] { "#E6B465", "#D5B3DF", "#E8DDBA" };
        for (var strand = 0; strand < size * 3; strand++)
        {
            var z = cz * size + (strand + 0.5) / 3;
            var side = strand % 2 == 0 ? -1 : 1;
            var x = world.Road(z) + side * (world.Settings.RoadHalfWidth + 0.33 + world.Sample(cz, strand) * 3.8);
            if (world.Chunk(x) != cx || Math.Abs(z - world.RiverZ(x)) < 2.6)
                continue;
            var roll = world.Sample(cz + 291, strand);
            var floor = world.Height(x, z);
            for (var blade = 0; blade < 4; blade++)
            {
                var foot = new Point3D(x + blade * 0.075, floor, z + blade * 0.05);
                var tip = foot + new Vector3D(side * 0.12, 0.18 + roll * 0.31, 0.09);
                var width = new Vector3D(0.032, 0, 0.026);
                var color = blade % 2 == 0 ? "#8A9855" : "#677E49";
                foliage.Triangle(foot + width, foot - width, tip, color);
                foliage.Triangle(foot - width, foot + width, tip, color);
                if (blade == 2 && roll > 0.67)
                    Blossom(foliage, tip, flowers[(strand / 6) % flowers.Length], 0.091, roll > 0.91);
            }
        }
    }

    private static void RiverPlants(ConflictWorld world, int cx, int cz, Shapes foliage)
    {
        var size = world.Settings.ChunkSize;
        for (var step = 0; step < size * 2; step++)
        {
            var x = cx * size + (step + 0.5) / 2;
            var side = step % 2 == 0 ? -1 : 1;
            var bend = world.RiverZ(x);
            var spread = world.Sample(cx + 941, step);
            var z = bend + side * (2.35 + spread * 1.45);
            if (world.Chunk(z) != cz || world.OnBridge(x, z) || Math.Abs(x - world.Road(z)) < 2.8)
                continue;
            var floor = world.Height(x, z);
            for (var sprig = 0; sprig < 4; sprig++)
            {
                var foot = new Point3D(x + sprig * 0.064, floor - 0.025, z + sprig * 0.073);
                var tip = foot + new Vector3D((sprig - 1.4) * 0.18, 0.26 + spread * 0.42 + sprig * 0.054, side * 0.12);
                var blade = new Vector3D(0.045, 0, 0.032);
                var tint = sprig % 2 == 0 ? "#7F9655" : "#54764D";
                foliage.Triangle(foot - blade, foot + blade, tip, tint);
                foliage.Triangle(foot + blade, foot - blade, tip, tint);
                if (sprig == 2 && spread > 0.65)
                    Blossom(foliage, tip, spread > 0.87 ? "#DBB9E3" : "#EBCD82", 0.105, spread > 0.86);
            }
        }
    }

    private static void Blossom(Shapes shapes, Point3D center, string color, double size, bool petals)
    {
        if (petals)
        {
            for (var i = 0; i < 5; i++)
            {
                var angle = i * Math.Tau / 5;
                var point = center + new Vector3D(Math.Sin(angle) * size * 0.60, 0.011, Math.Cos(angle) * size * 0.60);
                shapes.Ellipsoid(point.X, point.Y, point.Z, size * 0.43, 0.029, size * 0.39, color, 6);
            }
            color = "#DCAC60";
        }
        shapes.Ellipsoid(center.X, center.Y, center.Z, size * 0.51, 0.033, size * 0.47, color, 7);
    }

    private static void Tree(Shapes shapes, double x, double y, double z, bool pine, double roll, bool near)
    {
        var h = 4.1 + 4.6 * (roll - 0.57) / 0.43;
        var wood = pine ? "#58483F" : "#745541";
        var lean = Math.Sin(roll * 38) * 0.72;
        var basePoint = new Point3D(x, y - 0.24, z);
        var shoulder = basePoint + new Vector3D(lean * 0.48, h * 0.49, -lean * 0.3);
        var crown = basePoint + new Vector3D(lean, h * 0.90, -lean * 0.55);
        Branch(shapes, basePoint, shoulder, pine ? 0.29 : 0.36, pine ? 0.16 : 0.22, wood);
        Branch(shapes, shoulder, crown, pine ? 0.16 : 0.22, 0.063, wood);
        if (pine)
        {
            var tiers = near ? 5 : 4;
            for (var i = 0; i < tiers; i++)
            {
                var t = i / (double)tiers;
                var radius = 1.55 * (h / 6) * (1 - t * 0.86);
                PineBough(shapes, x + lean * t, y + h * (0.31 + t * 0.53), z - lean * t * 0.35,
                    radius, h * 0.32, roll * Math.Tau + t,
                    i % 2 == 0 ? "#385F50" : "#477360", near ? 11 : 8);
            }
        }
        else
        {
            var leaves = new[] { "#526F35", "#64823B", "#779642", "#8EAA4D", "#A0B659", "#738C3D" };
            var count = near ? 9 : 5;
            for (var i = 0; i < count; i++)
            {
                var angle = i * 2.39996 + roll * 13;
                var s = i == 0 ? 0.16 : 0.65 + (i % 3) * 0.13;
                var vertical = i == 0 ? 0.06 : (i % 3 - 1) * 0.055;
                var arm = new Vector3D(Math.Cos(angle) * h * 0.31 * s, -h * vertical,
                    Math.Sin(angle) * h * 0.28 * s);
                var tip = crown + arm;
                if (near && i is >= 1 and <= 4)
                    Branch(shapes, shoulder, tip - new Vector3D(0, 0.25, 0), 0.115, 0.036, wood);
                var radius = h * (0.215 - (i % 3) * 0.014);
                var shade = (i + (int)(roll * 14)) % leaves.Length;
                shapes.Ellipsoid(tip.X, tip.Y, tip.Z, radius * 1.28, radius * 0.83, radius * 1.13, leaves[shade],
                    near ? 11 : 7);
                if (near && i is > 0 and < 6 && i % 2 == 0)
                {
                    var edge = tip + new Vector3D(Math.Cos(angle + 0.8) * radius * 0.66,
                        radius * 0.22, Math.Sin(angle + 0.8) * radius * 0.60);
                    shapes.Ellipsoid(edge.X, edge.Y, edge.Z, radius * 0.61, radius * 0.49, radius * 0.56,
                        leaves[(shade + 2) % leaves.Length], 8);
                }
            }
        }
    }

    internal static void Branch(Shapes shapes, Point3D bottom, Point3D top, double foot, double tip, string color)
    {
        var axis = top - bottom;
        axis.Normalize();
        var reference = Math.Abs(axis.Z) < 0.9 ? new Vector3D(0, 0, 1) : new Vector3D(1, 0, 0);
        var tangent = Vector3D.CrossProduct(axis, reference);
        tangent.Normalize();
        var bitangent = Vector3D.CrossProduct(axis, tangent);
        const int faces = 8;
        for (var i = 0; i < faces; i++)
        {
            var a = At(i);
            var b = At(i + 1);
            shapes.Quad(bottom + a * foot, bottom + b * foot, top + b * tip, top + a * tip, color);
        }
        Vector3D At(int i)
        {
            var angle = i * Math.Tau / faces;
            return tangent * Math.Cos(angle) + bitangent * Math.Sin(angle);
        }
    }

    internal static void PineBough(Shapes shapes, double x, double y, double z, double radius, double height,
        double phase, string color, int sides)
    {
        var apex = new Point3D(x + Math.Cos(phase) * radius * 0.14, y + height, z);
        var ribs = new Point3D[3, sides];
        for (var side = 0; side < sides; side++)
        {
            var angle = side * Math.Tau / sides;
            var ripple = 0.85 + 0.16 * Math.Sin(side * 3.4 + phase);
            for (var ring = 0; ring < 3; ring++)
            {
                var t = ring / 3.0;
                var r = radius * ripple * (ring == 0 ? 0.77 : 1 - t * 0.82);
                ribs[ring, side] = new Point3D(x + Math.Cos(angle) * r, y + height * (t + 0.07 * Math.Sin(side * 2 + phase)),
                    z + Math.Sin(angle) * r);
            }
        }
        shapes.SmoothRings(ribs, color, new Point3D(x, y + height * 0.08, z), apex);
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
        Model3D? mainBuilding = null;
        switch (site.Kind)
        {
            case ConflictSiteKind.Order:
                Arch(x, z, 3.1, 2.9, 0.86, stone, separateStones: true);
                mainBuilding = ConflictOrderGate.Build(world, site);
                for (var column = 0; column < 8; column++)
                {
                    var angle = (column + 0.5) * Math.Tau / 8;
                    var u = x + 6.2 * Math.Cos(angle);
                    var v = z - 6.2 + 6.2 * Math.Sin(angle);
                    var pedestal = Math.Min(y, world.Height(u, v)) - 0.32;
                    shapes.Rounded(u, pedestal, v, 0.46, y + 9.7 - pedestal, 0.50, stone, 16);
                }
                Ring(x, y + 9.6, z - 6.2, 5.7, 6.7, 0.48, "#D5C099");
                break;
            case ConflictSiteKind.Village:
                mainBuilding = ConflictWayhouse.Build(world, site);
                Cottage(x - 5.9, z + 5.4, 1);
                Cottage(x + 4.9, z + 5.9, 2);
                break;
            case ConflictSiteKind.RemoteVillage:
                Cottage(x, z, 2, 1.08);
                Cottage(x + (x > world.Road(z) ? 5 : -5), z + 3.72, 1, 0.86);
                var markerX = (world.ForkRoad(z) ?? world.Road(z)) + (x > world.Road(z) ? 2.1 : -2.1);
                var lanternFloor = world.Height(markerX, z - 2.1);
                blocks.Box(markerX - 0.12, lanternFloor - 0.11, z - 2.25, 0.23, 2.19, 0.22, wood);
                glow.Ellipsoid(markerX, lanternFloor + 2.05, z - 2.2, 0.14, 0.22, 0.14, warm, 12);
                break;
            case ConflictSiteKind.Ruin:
                Arch(x, z, 2.55, 2.08, 0.74, dark, separateStones: true);
                Arch(x + 1.5, z + 3.3, 1.12, 0.96, 0.38, stone, separateStones: true);
                for (var side = -1; side <= 1; side += 2)
                {
                    var buttress = x + side * 3.95;
                    for (var course = 0; course < 7; course++)
                    {
                        var width = 1.24 - course * 0.055;
                        blocks.Box(buttress - width / 2, y + course * 0.53 - 0.43, z - 1.11 + course * 0.074,
                            width, 0.50, 1.60, course % 2 == 0 ? "#929180" : "#A39985");
                    }
                    Boulder(shapes, x + side * 4.25, world.Height(x + side * 4.25, z - 3.6) - 0.24,
                        z - 3.6, 1.1, 1.23, side * 1.37, world.Highland, near: true);
                    var pole = x + side * 3.02;
                    blocks.Box(pole - 0.52, y + 2.60, z - 0.79, 1.04, 0.081, 0.11, "#795E48");
                    var a = new Point3D(pole - 0.38, y + 2.57, z - 0.80);
                    var b = new Point3D(pole + 0.38, y + 2.57, z - 0.80);
                    var c = new Point3D(pole + 0.32, y + 1.54, z - 0.88);
                    var d = new Point3D(pole - 0.32, y + 1.62, z - 0.84);
                    shapes.Quad(a, b, c, d, "#674950");
                    shapes.Quad(d, c, b, a, "#674950");
                }
                for (var slab = 0; slab < 34; slab++)
                {
                    var u = x + (world.Sample(slab, 783) - 0.5) * 6.5;
                    var v = z - 0.65 - world.Sample(slab, 784) * 6.8;
                    var groundY = world.Height(u, v);
                    blocks.Box(u - 0.23, groundY - 0.075, v - 0.21, 0.46, 0.13, 0.42,
                        slab % 3 == 0 ? "#7F806B" : "#A8A28D");
                }
                for (var course = 0; course < 6; course++)
                for (var brick = -7; brick <= 7; brick++)
                {
                    var u = x + brick * 0.61 + (course % 2) * 0.24;
                    if (Math.Abs(u - x) < 2.54 || world.Sample(course + 31, brick + 83) < course * 0.12 - 0.10)
                        continue;
                    blocks.Box(u - 0.28, y - 0.38 + course * 0.46, z - 0.47 - world.Sample(brick, course) * 0.15,
                        0.55, 0.43, 0.93, (brick + course) % 4 == 0 ? "#777E6C" : stone);
                }
                for (var leaf = 0; leaf < 41; leaf++)
                {
                    var u = x + (world.Sample(leaf, 771) - 0.5) * 7.5;
                    var distance = Math.Abs(u - x);
                    var v = z - 0.59 - world.Sample(leaf, 772) * 0.16;
                    var top = distance < 2.55 ? Math.Sqrt(Math.Max(0, 2.95 * 2.95 - distance * distance)) + 2.06 : 2.65;
                    var height = top - world.Sample(leaf, 773) * (distance < 2.55 ? 0.45 : 1.8);
                    shapes.Ellipsoid(u, y + height, v, 0.095 + world.Sample(leaf, 774) * 0.17, 0.22, 0.058,
                        leaf % 3 == 0 ? "#809058" : "#567346", 8);
                }
                for (var glimmer = 0; glimmer < 8; glimmer++)
                {
                    var u = x - 1.64 + glimmer * 0.46;
                    var height = 0.12 + world.Sample(glimmer, 775) * 0.28;
                    glow.Ellipsoid(u, y + height, z + glimmer % 3 * 0.64, 0.10, height, 0.08, violet, 8);
                }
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
                if (site.Kind == ConflictSiteKind.Portal)
                {
                    Cottage(x + (x > world.Road(z) ? 4.3 : -4.3), z + 3, 0, 0.65);
                    blocks.Box(x - 0.35, y - 0.1, z - 3, 0.16, 2.16, 0.16, wood);
                    glow.Ellipsoid(x - 0.27, y + 2.1, z - 2.93, 0.20, 0.24, 0.18, warm, 9);
                }
                break;
            case ConflictSiteKind.Homestead:
                var marker = x + (x > world.Road(z) ? -5.7 : 5.7);
                var verge = world.Height(marker, z - 2.3);
                blocks.Box(marker - 0.115, verge - 0.20, z - 2.43, 0.23, 1.85, 0.25, wood);
                blocks.Box(marker - 0.59, verge + 1.09, z - 2.48, 1.18, 0.38, 0.13, "#B8895A");
                glow.Ellipsoid(marker, verge + 1.71, z - 2.3, 0.093, 0.125, 0.081, "#EDA55F", 10);
                break;
            case ConflictSiteKind.Chaos:
                mainBuilding = ConflictChaosArt.Build(world, site);
                break;
        }
        var walls = site.Kind == ConflictSiteKind.Ruin ? blocks.Build(color => ConflictMaterials.Surface(color, false)) : blocks.Build();
        var result = new Model3DGroup { Children = { walls, shapes.Build(), glow.Build(emissive: true) } };
        if (mainBuilding is not null)
            result.Children.Add(mainBuilding);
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

        void Arch(double cx, double cz, double radius, double spring, double wall, string color, bool separateStones = false)
        {
            for (var side = -1; side <= 1; side += 2)
                blocks.Box(cx + side * radius - (side < 0 ? wall : 0), y - 0.80, cz - 0.45, wall, spring + 0.80, 0.90, color);
            for (var i = 0; i < 14; i++)
            {
                var joint = separateStones ? 0.008 : 0;
                var a = i * Math.PI / 14 + joint;
                var b = (i + 1) * Math.PI / 14 - joint;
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
