using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly ModelVisual3D wildernessVisual = new();
    private WildernessLayout wilderness = new(default);
    private readonly Dictionary<int, Model3D> wildernessMeshes = [];
    private ((int X, int Z) Chunk, int VisibleMask)? wildernessView;

    private void SetWilderness(WorldGeneration generation)
    {
        if (wilderness.Generation == generation)
            return;
        wilderness = new WildernessLayout(generation);
        wildernessView = null;
        wildernessMeshes.Clear();
        wildernessVisual.Content = null;
        foreach (var mesh in visibleTerrain.Values)
            landscape.Children.Remove(mesh);
        visibleTerrain.Clear();
        retainedTerrain.Clear();
        foreach (var chunk in preparingTerrain.Keys.ToArray())
            preparingTerrain[chunk] = (preparingTerrain[chunk].Build, true);
        activeChunk = null;
        distantView = null;
    }

    private void PresentWilderness()
    {
        if (!playing || renderingUnderworld || wilderness.Ruins.IsEmpty || activeChunk is not { } chunk)
        {
            if (wildernessVisual.Content is not null)
                wildernessVisual.Content = null;
            wildernessView = null;
            return;
        }
        var mask = 0;
        foreach (var ruin in wilderness.Ruins)
            if (visibleTerrain.ContainsKey(ForestRules.ChunkAt(ruin.X, ruin.Z)))
                mask |= 1 << ruin.Id;
        var view = (chunk, mask);
        if (view == wildernessView)
            return;
        wildernessView = view;
        var visible = new Model3DGroup();
        foreach (var ruin in wilderness.Ruins)
        {
            if ((mask & (1 << ruin.Id)) == 0)
                continue;
            if (!wildernessMeshes.TryGetValue(ruin.Id, out var model))
                wildernessMeshes[ruin.Id] = model = DrawWildernessRuin(ruin);
            visible.Children.Add(model);
        }
        visible.Freeze();
        wildernessVisual.Content = visible;
    }

    private static Model3D DrawWildernessRuin(WildernessRuin ruin)
    {
        var stone = new Blocks();
        var flora = new Shapes(10);
        string[] colors = ["#8E887F", "#9E998B", "#888581", "#A7A193", "#7C7973"];
        var walls = ruin.Walls;
        for (var id = 0; id < walls.Length; id++)
        {
            var wall = walls[id];
            stone.Box(wall.Left + 0.035, -0.8, wall.Near + 0.035,
                wall.Right - wall.Left - 0.07, wall.Height + 0.79, wall.Far - wall.Near - 0.07, "#706A61");
            var horizontal = wall.Right - wall.Left > wall.Far - wall.Near;
            var length = horizontal ? wall.Right - wall.Left : wall.Far - wall.Near;
            const double course = 0.34;
            for (var layer = 0; layer * course <= wall.Height + 0.8; layer++)
            {
                var bottom = -0.8 + layer * course;
                var height = Math.Min(wall.Height - bottom, course);
                if (height <= 0)
                    break;
                var offset = layer % 2 == 0 ? 0.0 : -0.38;
                for (var block = 0; offset + block * 0.77 < length; block++)
                {
                    var start = Math.Max(0, offset + block * 0.77 + 0.009);
                    var end = Math.Min(length, offset + (block + 1) * 0.77 - 0.009);
                    if (end <= start)
                        continue;
                    var color = colors[(id * 2 + layer + block * 3) % colors.Length];
                    stone.Box(wall.Left + (horizontal ? start : 0), bottom, wall.Near + (horizontal ? 0 : start),
                        horizontal ? end - start : wall.Right - wall.Left, Math.Max(0.01, height - 0.014),
                        horizontal ? wall.Far - wall.Near : end - start, color);
                }
            }
        }
        var random = new Random(4011 + ruin.Id);
        for (var stem = 0; stem < 7; stem++)
        {
            var wall = walls[stem % 2 + 1];
            var x = wall.Left + 0.23 + random.NextDouble() * (wall.Right - wall.Left - 0.46);
            var start = wall.Height + 0.015;
            var length = 0.45 + random.NextDouble() * 0.91;
            var previous = new Point3D(x, start, wall.Far + 0.027);
            for (var node = 1; node <= 9; node++)
            {
                var t = node / 9d;
                var next = new Point3D(x + Math.Sin(t * 6.7 + stem) * 0.17, start - length * t, wall.Far + 0.034);
                var width = new Vector3D(0.012, 0, 0);
                flora.Quad(previous - width, previous + width, next + width, next - width, "#4C5033");
                flora.Quad(previous + width, previous - width, next - width, next + width, "#4C5033");
                var leafX = next.X + (node % 2 == 0 ? -0.093 : 0.093);
                flora.Ellipsoid(leafX, next.Y, next.Z + 0.018, 0.12, 0.066, 0.043,
                    node % 3 == 0 ? "#7F8B56" : "#556945", 7);
                previous = next;
            }
        }
        for (var tuft = 0; tuft < 21; tuft++)
        {
            var localX = random.NextDouble() * 7.4 - 3.7;
            var localZ = random.NextDouble() * 6.5 - 3.35;
            var (x, z) = ruin.LocalToWorld(localX, localZ);
            var y = GroundAt(x, z) - ruin.Ground;
            if (ruin.Solid(x, y + ruin.Ground + 0.25, z, 0.12))
                continue;
            var radius = 0.09 + random.NextDouble() * 0.14;
            flora.Ellipsoid(localX, y + 0.055, localZ, radius, 0.12, radius * 1.34,
                tuft % 3 == 0 ? "#676E51" : "#918878", 6);
        }
        var group = new Model3DGroup
        {
            Children = { stone.Build(), flora.Build() },
            Transform = new Transform3DGroup
            {
                Children =
                {
                    new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), ruin.FacesEast ? 90 : 0)),
                    new TranslateTransform3D(ruin.X, ruin.Ground, ruin.Z)
                }
            }
        };
        group.Freeze();
        return group;
    }
}
