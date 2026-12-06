using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static Model3D DrawChaosSkull()
    {
        const int width = ChaosRelics.SkullHalfWidth;
        const int depth = ChaosRelics.SkullHalfDepth;
        const int rows = ChaosRelics.SkullRows;
        const double cell = ChaosRelics.SkullCell;
        var origin = new Point3D(ChaosRelics.SkullX - cell / 2, ChaosRelics.SkullBase,
            ChaosRelics.SkullZ - cell / 2);
        var volume = new SkullStone[width * 2 + 3, rows + 2, depth * 2 + 3];
        for (var y = 0; y < rows; y++)
        for (var x = -width; x <= width; x++)
        for (var z = -depth; z <= depth; z++)
            volume[x + width + 1, y + 1, z + depth + 1] = ChaosRelics.SkullMaterial(x, y, z);

        var stone = new Shapes();
        for (var y = 0; y < rows; y++)
        for (var x = -width; x <= width; x++)
        for (var z = -depth; z <= depth; z++)
        {
            var material = volume[x + width + 1, y + 1, z + depth + 1];
            if (material == SkullStone.Air)
                continue;
            foreach (var (dx, dy, dz, a, b, c, d) in landmarkFaces)
            {
                if (volume[x + width + 1 + dx, y + 1 + dy, z + depth + 1 + dz] != SkullStone.Air)
                    continue;
                var color = material switch
                {
                    SkullStone.Tooth => "#EFE4C8",
                    SkullStone.Socket => z < 13 ? "#39313C" : "#554956",
                    SkullStone.Seam => "#777075",
                    SkullStone.Weathered => dy == 1 ? "#C4AE98" : "#B59D86",
                    _ => dy == 1 ? "#DDD3BC" : dz == 1 ? "#C9BCA6" : "#C3B29F"
                };
                stone.Quad(Corner(a), Corner(b), Corner(c), Corner(d), color);
            }

            Point3D Corner(int i) => origin + new Vector3D((x + (i & 1)) * cell,
                (y + ((i >> 1) & 1)) * cell, (z + ((i >> 2) & 1)) * cell);
        }

        var lava = new Shapes();
        var hot = new Shapes();
        foreach (var side in new[] { -1, 1 })
        for (var segment = 0; segment < 40; segment++)
        {
            var start = segment / 40.0;
            var end = (segment + 1) / 40.0;
            Layer(lava, 0, 1, 0, "#A93A20");
            Layer(lava, 0.07, 0.95, 0.012, "#EC531D");
            Layer(lava, 0.18, 0.80, 0.026, segment % 5 == 1 ? "#FB8A27" : "#E9671A");
            Layer(hot, 0.33, 0.43, 0.035, "#F87922");
            Layer(hot, 0.63, 0.74, 0.040, segment % 5 == 0 ? "#FFAB40" : "#FA831D");

            void Layer(Shapes model, double left, double right, double offset, string color)
            {
                var a = Flow(side, start, left, offset);
                var b = Flow(side, end, left, offset);
                var c = Flow(side, end, right, offset);
                var d = Flow(side, start, right, offset);
                model.Quad(a, b, c, d, color);
                model.Quad(d, c, b, a, color);
            }
        }

        Point3D Flow(int side, double progress, double across, double offset)
        {
            // The banks spread away from the open center lane after the fall.
            var fan = Math.Clamp((progress - 0.52) / 0.48, 0, 1);
            var runout = Math.Clamp((progress - 0.64) / 0.36, 0, 1);
            var localX = side * (2.30 + 1.52 * fan + (across - 0.5) * (1.05 + 1.75 * fan));
            var x = ChaosRelics.SkullX + localX;
            var height = 5.09 - 4.89 * Math.Min(1, progress / 0.66);
            var row = (int)(height / cell);
            var column = (int)Math.Round(localX / cell);
            var front = depth;
            while (front > 0 && volume[column + width + 1, row + 1, front + depth + 1] == SkullStone.Air)
                front--;
            var localZ = Math.Max(progress < 0.065 ? 3.69 : 4.39, (front + 0.76) * cell);
            var z = ChaosRelics.SkullZ + localZ + 3.12 * runout + offset;
            var y = Math.Max(ChaosRelics.SkullBase + height, GroundAt(x, z) + 0.050) + offset;
            return new Point3D(x, y, z);
        }

        var scene = new Model3DGroup { Children = { stone.Build(), lava.Build(), hot.Build(emissive: true) } };
        scene.Freeze();
        return scene;
    }
}
