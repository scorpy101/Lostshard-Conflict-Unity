using System.Collections.Concurrent;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static Model3DGroup Terrain()
    {
        var model = new Shapes();
        var random = new Random(31);
        // Keep the authored flowers at their original positions.
        for (var tree = 0; tree < 25; tree++)
            random.NextDouble();

        var petals = new[] { "#F2CC63", "#EAA0B9", "#F2E5BC", "#A492CD" };
        for (var plant = 0; plant < 290; plant++)
        {
            var x = random.NextDouble() * 40 - 19;
            var z = random.NextDouble() * 25 - 12;
            if ((x is > 0.8 and < 10 && z is > 0 and < 7) ||
                Math.Abs(x - 2.6) < 1.12 || Math.Abs(z - River(x)) < 2.1)
                continue;
            var y = TerrainHeight(x, z);
            var height = 0.15 + random.NextDouble() * 0.20;
            var tip = new Point3D(x + 0.014, y + height, z);
            var root = new Point3D(x, y - 0.02, z);
            AddBlade(root, tip, new Vector3D(0.037, 0, 0), "#658A56");
            AddBlade(root, tip, new Vector3D(0, 0, 0.035), "#719A61");
            if (plant % 3 == 0)
            {
                var color = petals[plant % petals.Length];
                for (var petal = 0; petal < 5; petal++)
                {
                    var angle = petal * Math.Tau / 5;
                    model.Ellipsoid(tip.X + Math.Sin(angle) * 0.057, tip.Y + 0.04,
                        tip.Z + Math.Cos(angle) * 0.057, 0.047, 0.019, 0.047, color, 6);
                }
                model.Ellipsoid(tip.X, tip.Y + 0.052, tip.Z, 0.037, 0.024, 0.037, "#E9B970", 6);
            }
        }

        // River foundations are protected. Place fixed riverbank details outside the bridge's walkable deck.
        var banks = new Random(57);
        for (var i = 0; i < 24; i++)
        {
            var x = -5.4 + i * 0.69 + banks.NextDouble() * 0.24;
            if (x is > 0.7 and < 5.15)
                continue;
            var z = River(x) + (i % 2 == 0 ? -1 : 1) * (1.84 + banks.NextDouble() * 0.34);
            var ground = TerrainHeight(x, z);
            if (ground < Lostshard.Protocol.WorldTerrain.WaterLevel)
                continue;
            var radius = 0.17 + banks.NextDouble() * 0.12;
            model.Ellipsoid(x, ground + radius * 0.16, z, radius, radius * 0.64, radius * 0.79, "#9F9B8D", 10);
            model.Ellipsoid(x + radius * 0.87, TerrainHeight(x + radius * 0.87, z) + 0.033, z + 0.035,
                radius * 0.61, radius * 0.45, radius * 0.54, "#BCAD95", 8);
            for (var blade = -1; blade <= 1; blade++)
            {
                var basePoint = new Point3D(x - 0.22, ground - 0.06, z + blade * 0.045);
                var top = basePoint + new Vector3D(blade * 0.10, 0.38 - Math.Abs(blade) * 0.09, 0.08);
                AddBlade(basePoint, top, new Vector3D(0.034, 0, 0.015), "#778E63");
            }
        }

        void AddBlade(Point3D root, Point3D tip, Vector3D side, string color)
        {
            model.Triangle(root - side, root + side, tip, color);
            model.Triangle(root + side, root - side, tip, color);
        }

        var structures = new Blocks();
        const double deckWidth = Lostshard.Protocol.WorldTerrain.BridgeRight - Lostshard.Protocol.WorldTerrain.BridgeLeft;
        const double deckLength = Lostshard.Protocol.WorldTerrain.BridgeEnd - Lostshard.Protocol.WorldTerrain.BridgeStart;
        const double plankWidth = deckLength / 11;
        const double deckBottom = Lostshard.Protocol.WorldTerrain.BridgeBottom;
        structures.Box(Lostshard.Protocol.WorldTerrain.BridgeLeft, deckBottom,
            Lostshard.Protocol.WorldTerrain.BridgeStart, deckWidth, -deckBottom - 0.028, deckLength, "#82664E");
        for (var board = 0; board < 11; board++)
            structures.Box(Lostshard.Protocol.WorldTerrain.BridgeLeft, -0.027,
                Lostshard.Protocol.WorldTerrain.BridgeStart + board * plankWidth, deckWidth, 0.027, plankWidth - 0.011,
                board % 3 == 0 ? "#B98F68" : "#C5A275");

        var world = new Model3DGroup();
        world.Children.Add(model.Build());
        world.Children.Add(structures.Build());
        world.Freeze();
        return world;
    }

    private static Point3D GroundPoint(double x, double z) => new(x, TerrainHeight(x, z), z);

    private static double River(double x) => Lostshard.Protocol.WorldTerrain.River(x);
    private static double TerrainHeight(double x, double z) => Lostshard.Protocol.WorldTerrain.Height(x, z);

}

internal sealed class Shapes(int roundedLimit = 32, bool shareVertices = false)
{
    public int RoundedLimit { get; } = roundedLimit;
    private readonly Dictionary<string, MeshGeometry3D> meshes = new();
    private readonly Dictionary<(string Color, Point3D Point), int>? vertices = shareVertices ? new() : null;

    public void Triangle(Point3D a, Point3D b, Point3D c, string color)
    {
        if (!meshes.TryGetValue(color, out var mesh))
        {
            mesh = new MeshGeometry3D();
            meshes.Add(color, mesh);
        }

        mesh.TriangleIndices.Add(Vertex(mesh, color, a));
        mesh.TriangleIndices.Add(Vertex(mesh, color, b));
        mesh.TriangleIndices.Add(Vertex(mesh, color, c));
    }

    public void Quad(Point3D a, Point3D b, Point3D c, Point3D d, string color)
    {
        if (!meshes.TryGetValue(color, out var mesh))
        {
            mesh = new MeshGeometry3D();
            meshes.Add(color, mesh);
        }
        var first = Vertex(mesh, color, a);
        var second = Vertex(mesh, color, b);
        var third = Vertex(mesh, color, c);
        var fourth = Vertex(mesh, color, d);
        mesh.TriangleIndices.Add(first);
        mesh.TriangleIndices.Add(second);
        mesh.TriangleIndices.Add(third);
        mesh.TriangleIndices.Add(first);
        mesh.TriangleIndices.Add(third);
        mesh.TriangleIndices.Add(fourth);
    }

    private int Vertex(MeshGeometry3D mesh, string color, Point3D point)
    {
        if (vertices is not null && vertices.TryGetValue((color, point), out var existing))
            return existing;
        var index = mesh.Positions.Count;
        mesh.Positions.Add(point);
        vertices?.Add((color, point), index);
        return index;
    }

    public void Form(double x, double y, double z, double rx, double height, double rz, string color, int sides = 8)
    {
        ReadOnlySpan<double> elevations = [0, 0.24, 0.68, 1];
        ReadOnlySpan<double> widths = [0.52, 0.96, 1, 0.58];
        var rings = new Point3D[elevations.Length, sides];
        for (var row = 0; row < elevations.Length; row++)
        for (var side = 0; side < sides; side++)
        {
            var angle = (side + 0.5) * 2 * Math.PI / sides;
            rings[row, side] = new Point3D(x + Math.Cos(angle) * rx * widths[row],
                y + elevations[row] * height, z + Math.Sin(angle) * rz * widths[row]);
        }

        var bottom = new Point3D(x, y, z);
        var top = new Point3D(x, y + height, z);
        for (var side = 0; side < sides; side++)
        {
            var next = (side + 1) % sides;
            Triangle(bottom, rings[0, side], rings[0, next], color);
            Triangle(top, rings[3, next], rings[3, side], color);
            for (var row = 0; row < 3; row++)
            {
                Triangle(rings[row, side], rings[row + 1, side], rings[row + 1, next], color);
                Triangle(rings[row, side], rings[row + 1, next], rings[row, next], color);
            }
        }
    }

    public void Rounded(double x, double y, double z, double rx, double height, double rz, string color, int sides = 24)
    {
        sides = Math.Min(sides, RoundedLimit);
        ReadOnlySpan<double> levels = RoundedLimit <= 12 ? [0, 0.12, 0.40, 0.68, 0.86, 1] :
            [0, 0.037, 0.12, 0.25, 0.42, 0.66, 0.82, 0.94, 1];
        ReadOnlySpan<double> widths = RoundedLimit <= 12 ? [0.36, 0.79, 1, 0.99, 0.84, 0.34] :
            [0.36, 0.60, 0.79, 0.94, 1, 0.99, 0.91, 0.70, 0.34];
        var rings = new Point3D[levels.Length, sides];
        for (var row = 0; row < levels.Length; row++)
        for (var side = 0; side < sides; side++)
        {
            var angle = (side + 0.5) * Math.Tau / sides;
            rings[row, side] = new Point3D(x + Math.Cos(angle) * rx * widths[row],
                y + levels[row] * height, z + Math.Sin(angle) * rz * widths[row]);
        }
        SmoothRings(rings, color, new Point3D(x, y, z), new Point3D(x, y + height, z));
    }

    public void Ellipsoid(double x, double y, double z, double rx, double ry, double rz, string color, int sides = 24)
    {
        sides = Math.Min(sides, RoundedLimit);
        var bands = Math.Max(5, sides / 2);
        var rings = new Point3D[bands - 1, sides];
        for (var row = 1; row < bands; row++)
        {
            var latitude = Math.PI * row / bands;
            var radius = Math.Sin(latitude);
            var height = y - Math.Cos(latitude) * ry;
            for (var side = 0; side < sides; side++)
            {
                var angle = (side + 0.5) * Math.Tau / sides;
                rings[row - 1, side] = new Point3D(x + Math.Cos(angle) * rx * radius, height,
                    z + Math.Sin(angle) * rz * radius);
            }
        }
        SmoothRings(rings, color, new Point3D(x, y - ry, z), new Point3D(x, y + ry, z));
    }

    public void SmoothRings(Point3D[,] rings, string color, Point3D? bottom, Point3D top)
    {
        if (!meshes.TryGetValue(color, out var mesh))
        {
            mesh = new MeshGeometry3D();
            meshes.Add(color, mesh);
        }

        var start = mesh.Positions.Count;
        var rows = rings.GetLength(0);
        var sides = rings.GetLength(1);
        foreach (var position in rings)
            mesh.Positions.Add(position);
        var topIndex = mesh.Positions.Count;
        mesh.Positions.Add(top);
        if (bottom is { } basePoint)
            mesh.Positions.Add(basePoint);

        for (var side = 0; side < sides; side++)
        {
            var next = (side + 1) % sides;
            for (var row = 0; row < rows - 1; row++)
            {
                var first = start + row * sides;
                var upper = first + sides;
                IndexTriangle(first + side, upper + side, upper + next);
                IndexTriangle(first + side, upper + next, first + next);
            }
            var last = start + (rows - 1) * sides;
            IndexTriangle(topIndex, last + next, last + side);
            if (bottom.HasValue)
                IndexTriangle(topIndex + 1, start + side, start + next);
        }

        void IndexTriangle(int a, int b, int c)
        {
            mesh.TriangleIndices.Add(a);
            mesh.TriangleIndices.Add(b);
            mesh.TriangleIndices.Add(c);
        }
    }

    public void Roof(double left, double right, double back, double front, double eave, double ridge,
        string west = "#A15D65", string east = "#BC7471", string gable = "#D4AB88")
    {
        var middle = (left + right) / 2;
        var a = new Point3D(left, eave, back);
        var b = new Point3D(left, eave, front);
        var c = new Point3D(middle, ridge, front);
        var d = new Point3D(middle, ridge, back);
        var e = new Point3D(right, eave, back);
        var f = new Point3D(right, eave, front);
        Triangle(a, b, c, west);
        Triangle(a, c, d, west);
        Triangle(d, c, f, east);
        Triangle(d, f, e, east);
        Triangle(a, c, b, "#734854");
        Triangle(a, d, c, "#734854");
        Triangle(d, f, c, "#734854");
        Triangle(d, e, f, "#734854");
        Triangle(b, f, c, gable);
        Triangle(e, a, d, gable);
        Triangle(b, c, f, gable);
        Triangle(e, d, a, gable);
    }

    public Model3DGroup Build(bool emissive = false, Func<string, Material?>? surfaceMaterial = null,
        Func<Point3D, System.Windows.Point>? project = null, Func<Point3D, Vector3D>? normalAt = null)
    {
        var world = new Model3DGroup();
        foreach (var (color, mesh) in meshes)
        {
            var material = surfaceMaterial?.Invoke(color);
            if (material is not null && project is not null)
                foreach (var point in mesh.Positions)
                    mesh.TextureCoordinates.Add(project(point));
            if (normalAt is not null)
                foreach (var point in mesh.Positions)
                    mesh.Normals.Add(normalAt(point));
            world.Children.Add(new GeometryModel3D(mesh, material ?? TerrainPalette.Material(color, emissive)));
        }
        world.Freeze();
        return world;
    }
}


internal static class TerrainPalette
{
    private static readonly ConcurrentDictionary<(string Color, bool Emissive), Material> materials = new();

    public static Material Material(string color, bool emissive = false) =>
        materials.GetOrAdd((color, emissive), static key =>
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(key.Color));
            Material material = key.Emissive ? new EmissiveMaterial(brush) : new DiffuseMaterial(brush);
            material.Freeze();
            return material;
        });
}
