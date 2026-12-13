using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static void DrawForestTrunk(Shapes shapes, ForestTree tree, double bottom, double top, string wood, bool roots)
    {
        const int sides = 10;
        ReadOnlySpan<double> levels = [0, 0.09, 0.27, 0.62, 1];
        var rings = new Point3D[levels.Length, sides];
        var phase = tree.Id * 2.399963;
        var y = tree.Y;
        for (var ring = 0; ring < levels.Length; ring++)
        for (var side = 0; side < sides; side++)
        {
            var t = levels[ring];
            var angle = side * Math.Tau / sides + phase;
            var ridge = 1 + 0.085 * Math.Sin(side * 2.3 + phase) + 0.035 * Math.Sin(t * 7 + side);
            var baseWidth = roots ? 1.23 - 0.47 * Math.Sqrt(t) : 0.88 - 0.29 * t;
            var radius = tree.Radius * baseWidth * ridge;
            var lean = t * t * tree.Radius * 0.40;
            var x = tree.X + Math.Cos(angle) * radius + Math.Cos(phase) * lean;
            var z = tree.Z + Math.Sin(angle) * radius + Math.Sin(phase) * lean;
            var height = y + bottom + (top - bottom) * t;
            if (roots && ring == 0)
                height = Math.Min(height, TerrainHeight(x, z) - 0.18);
            rings[ring, side] = new Point3D(x, height, z);
        }
        shapes.SmoothRings(rings, wood, new Point3D(tree.X, y + bottom, tree.Z), new Point3D(
            tree.X + Math.Cos(phase) * tree.Radius * 0.4, y + top, tree.Z + Math.Sin(phase) * tree.Radius * 0.4));
        if (!roots)
            return;

        for (var root = 0; root < 4; root++)
        {
            var angle = phase + root * Math.Tau / 4.0;
            var endX = tree.X + Math.Cos(angle) * tree.Radius * 1.65;
            var endZ = tree.Z + Math.Sin(angle) * tree.Radius * 1.65;
            var midX = (tree.X + endX) / 2;
            var midZ = (tree.Z + endZ) / 2;
            var midpoint = new Point3D(midX, TerrainHeight(midX, midZ) + tree.Radius * 0.16, midZ);
            var end = new Point3D(endX, TerrainHeight(endX, endZ) - 0.08, endZ);
            ConflictScenery.Branch(shapes, new Point3D(tree.X, y + tree.Radius * 0.38, tree.Z),
                midpoint, tree.Radius * 0.27, tree.Radius * 0.15, wood);
            ConflictScenery.Branch(shapes, midpoint, end, tree.Radius * 0.15, tree.Radius * 0.05, wood);
        }
    }

    private static void DrawBroadleaf(Shapes shapes, ForestTree tree, double bottom, bool detailed)
    {
        var phase = tree.Id * 2.399963;
        var y = tree.Y;
        var size = tree.Size;
        var tall = tree.Id % 3 == 0;
        var span = size * (tall ? 0.83 : 1.12);
        var crownHeight = size * (tall ? 1.17 : 0.91);
        var forkY = y + Math.Max(bottom + 0.14, tree.TrunkHeight * 0.61);
        var main = new Point3D(tree.X + Math.Cos(phase) * span * 0.24,
            y + size * (tall ? 6.03 : 5.63), tree.Z + Math.Sin(phase) * span * 0.24);
        DrawLeafMass(shapes, main, span * 1.48, crownHeight * 1.50, span * 1.38,
            phase, "#879C56", detailed ? 12 : 8);
        var branches = detailed ? 5 : 3;
        for (var branch = 0; branch < branches; branch++)
        {
            var angle = phase + branch * Math.Tau / branches + 0.21 * Math.Sin(phase + branch);
            var dx = Math.Cos(angle) * span;
            var dz = Math.Sin(angle) * span;
            var rise = 1.95 + 0.71 * Math.Sin(angle * 1.9 + phase);
            var foot = new Point3D(tree.X, forkY + 0.12 * size * (branch % 3), tree.Z);
            var bend = new Point3D(tree.X + dx * 0.94, forkY + 0.51 * size, tree.Z + dz * 0.94);
            var tip = new Point3D(tree.X + dx * 1.80, forkY + rise * size, tree.Z + dz * 1.80);
            if (detailed)
            {
                ConflictScenery.Branch(shapes, foot, bend, tree.Radius * 0.48, tree.Radius * 0.31, "#765A43");
                ConflictScenery.Branch(shapes, bend, tip, tree.Radius * 0.33, tree.Radius * 0.11, "#765A43");
            }
            DrawLeafMass(shapes, tip, span * 1.26, crownHeight * 0.88, span * 1.15,
                angle, branch % 2 == 0 ? "#687E48" : "#788D51", detailed ? 11 : 8);
            if (detailed)
            {
                var cap = tip + new Vector3D(dx * 0.31 - dz * 0.24, size * (0.68 + branch % 2 * 0.12),
                    dz * 0.31 + dx * 0.24);
                DrawLeafMass(shapes, cap, span * 0.87, crownHeight * 0.73, span * 0.79,
                    angle + 1.1, branch % 2 == 0 ? "#94A55D" : "#A3AD64", 10);
            }
        }
    }

    private static void DrawLeafMass(Shapes shapes, Point3D center, double width, double height, double depth,
        double phase, string color, int sides)
    {
        var rings = new Point3D[4, sides];
        ReadOnlySpan<double> heights = [-0.68, -0.26, 0.20, 0.64];
        ReadOnlySpan<double> radii = [0.67, 1, 0.96, 0.70];
        for (var ring = 0; ring < heights.Length; ring++)
        for (var side = 0; side < sides; side++)
        {
            var angle = side * Math.Tau / sides;
            var radius = radii[ring] * (1 + 0.14 * Math.Sin(angle * 3 + phase + ring * 0.47) +
                0.07 * Math.Cos(angle * 5 - phase));
            var lift = heights[ring] + 0.09 * Math.Sin(angle * 2 + phase + ring);
            rings[ring, side] = new Point3D(center.X + Math.Cos(angle) * width * radius, center.Y + lift * height,
                center.Z + Math.Sin(angle) * depth * radius);
        }
        shapes.SmoothRings(rings, color, center - new Vector3D(0, height * 0.89, 0),
            center + new Vector3D(width * 0.14 * Math.Cos(phase), height * 0.94, depth * 0.14 * Math.Sin(phase)));
    }
}
