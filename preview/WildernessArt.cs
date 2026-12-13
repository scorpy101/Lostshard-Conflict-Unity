using System.Windows.Media.Media3D;
using System.Windows;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly ModelVisual3D wildernessVisual = new();
    private WildernessLayout wilderness = new(default);
    private readonly Dictionary<int, Model3D> wildernessMeshes = [];
    private static readonly Model3D guardedRelic = DrawRuinRelic(ready: false);
    private static readonly Model3D readyRelic = DrawRuinRelic(ready: true);
    private ((int X, int Z) Chunk, int VisibleMask, int Claimed, int Cleared)? wildernessView;

    private WildernessRuin? NearbyRuinRelic => wilderness.RelicWithinReach(HallPosition());

    private string? RuinRelicPrompt()
    {
        if (NearbyRuinRelic is not { } ruin)
            return null;
        var flag = 1 << ruin.Id;
        if ((huntStatus.RecoveredRelics & flag) != 0)
            return "Relic already recovered";
        return (huntStatus.ClearedRuins & flag) != 0
            ? $"E  Recover relic · {ruin.RewardGold} gold"
            : $"Defeat the {HuntRules.Name(ruin.Id % 2 == 0 ? CreatureKind.Cragwolf : CreatureKind.Emberwisp)} guarding this relic";
    }

    private void SetWilderness(WorldGeneration generation)
    {
        if (wilderness.Generation == generation)
            return;
        wilderness = new WildernessLayout(generation);
        wildernessView = null;
        wildernessMeshes.Clear();
        groundMaterials.Clear();
        wildernessVisual.Content = null;
        foreach (var mesh in visibleTerrain.Values)
            landscape.Children.Remove(mesh);
        visibleTerrain.Clear();
        retainedTerrain.Clear();
        CancelTerrainBuilds();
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
        var claimed = huntStatus.RecoveredRelics & mask;
        var cleared = huntStatus.ClearedRuins & mask & ~claimed;
        var view = (chunk, mask, claimed, cleared);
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
            if ((claimed & (1 << ruin.Id)) != 0)
                continue;
            var relic = ruin.Relic;
            visible.Children.Add(new Model3DGroup
            {
                Children = { (cleared & (1 << ruin.Id)) != 0 ? readyRelic : guardedRelic },
                Transform = new TranslateTransform3D(relic.X, relic.Y, relic.Z)
            });
        }
        visible.Freeze();
        wildernessVisual.Content = visible;
    }

    private static Model3D DrawRuinRelic(bool ready)
    {
        var stones = new Shapes(8, shareVertices: false);
        var light = new Shapes(8);
        var purple = ready ? "#AC94CF" : "#795D92";
        var violet = ready ? "#D6B4F3" : "#A37CB7";
        var basePoint = new Point3D(0, -0.24, 0);
        var tip = new Point3D(0.05, 0.29, 0.02);
        for (var facet = 0; facet < 6; facet++)
        {
            var a = Math.Tau * facet / 6;
            var b = Math.Tau * (facet + 1) / 6;
            var left = new Point3D(0.14 * Math.Cos(a), 0.015, 0.14 * Math.Sin(a));
            var right = new Point3D(0.14 * Math.Cos(b), 0.015, 0.14 * Math.Sin(b));
            stones.Triangle(left, tip, right, facet % 2 == 0 ? violet : purple);
            stones.Triangle(left, right, basePoint, purple);
        }
        if (ready)
            light.Ellipsoid(-0.027, 0.17, -0.035, 0.038, 0.063, 0.025, "#C29BE2", 8);
        var group = new Model3DGroup { Children = { stones.Build(), light.Build(emissive: true) } };
        group.Freeze();
        return group;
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
        var arch = new Shapes(shareVertices: false);
        DrawRuinArch(stone, arch, flora);
        DrawRuinStandards(flora);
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
            Children =
            {
                stone.Build(ArchitectureMaterials.Stone, tileBySize: true),
                arch.Build(surfaceMaterial: ArchitectureMaterials.Stone,
                    project: point => new Point(point.X + 0.6 * point.Z, -point.Y)),
                flora.Build()
            },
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

    private static void DrawRuinStandards(Shapes shapes)
    {
        const double halfWidth = 0.26;
        const double top = 2.10;
        const double front = WildernessRuin.ArchFar;
        ReadOnlySpan<double> hem = [0.86, 0.83, 0.79, 0.68, 0.78, 0.80, 0.93];
        string[] cloth = ["#6E3E42", "#86504F", "#754349", "#975852", "#824947", "#683D43"];
        foreach (var side in new[] { -1, 1 })
        {
            var center = side * (WildernessRuin.ArchInner + WildernessRuin.ArchOuter) / 2;
            var left = new Point3D(center - 0.33, top + 0.061, front + 0.092);
            var right = new Point3D(center + 0.33, top + 0.061, front + 0.092);
            ConflictScenery.Branch(shapes, left, right, 0.042, 0.042, "#544038");

            for (var strip = 0; strip < cloth.Length; strip++)
            {
                var u = -halfWidth + 2 * halfWidth * strip / cloth.Length;
                var v = -halfWidth + 2 * halfWidth * (strip + 1) / cloth.Length;
                shapes.Quad(Point(u, hem[strip]), Point(v, hem[strip + 1]), Point(v, top), Point(u, top), cloth[strip]);
            }
            foreach (var edge in new[] { -halfWidth + 0.027, halfWidth - 0.027 })
                shapes.Quad(Point(edge - 0.008, 0.96, 0.004), Point(edge + 0.008, 0.96, 0.004),
                    Point(edge + 0.008, top - 0.04, 0.004), Point(edge - 0.008, top - 0.04, 0.004), "#A47453");

            var emblem = Point(0, 1.54, 0.018);
            for (var ray = 0; ray < 8; ray++)
            {
                var angle = ray * Math.Tau / 8;
                var tip = EmblemPoint(angle, ray % 2 == 0 ? 0.13 : 0.098);
                shapes.Triangle(EmblemPoint(angle - 0.19, 0.042), tip, EmblemPoint(angle + 0.19, 0.042), "#C4A275");
                shapes.Triangle(emblem, EmblemPoint(angle, 0.049), EmblemPoint(angle + Math.Tau / 8, 0.049), "#C4A275");
            }

            Point3D Point(double x, double y, double offset = 0) =>
                new(center + x, y, front + 0.084 + 0.013 * Math.Cos(x * 25) +
                    0.014 * (top - y) + offset);

            Point3D EmblemPoint(double angle, double radius) =>
                Point(Math.Cos(angle) * radius, 1.54 + Math.Sin(angle) * radius, 0.018);
        }
    }

    private static void DrawRuinArch(Blocks columns, Shapes arch, Shapes plants)
    {
        const double near = WildernessRuin.ArchNear, far = WildernessRuin.ArchFar;
        const double spring = WildernessRuin.ArchSpring, inner = WildernessRuin.ArchInner, outer = WildernessRuin.ArchOuter;
        const int count = 13;
        string[] stones = ["#A39B8E", "#958C80", "#B6AA95", "#8E857A", "#A69B87"];
        foreach (var direction in new[] { -1, 1 })
        {
            var left = direction < 0 ? -outer : inner;
            columns.Box(left + 0.018, -0.8, near + 0.028, outer - inner - 0.036, spring + 0.8, far - near - 0.056, "#71695E");
            const int courses = 7;
            for (var row = 0; row < courses; row++)
            {
                var course = (spring + 0.8) / courses;
                var baseY = -0.8 + row * course;
                columns.Box(left, baseY, near, outer - inner, course - 0.012, far - near,
                    stones[(row * 3 + (direction > 0 ? 2 : 0)) % stones.Length]);
            }
        }
        for (var block = 0; block < count; block++)
        {
            var start = block * Math.PI / count;
            var end = (block + 1) * Math.PI / count;
            var inset = 0.008;
            Wedge(start, end, inner + 0.009, outer - 0.016, near + 0.024, far - 0.024, "#736A60");
            Wedge(start + inset, end - inset, inner, outer, near, far,
                block == count / 2 ? "#BDB29E" : stones[(block * 3) % stones.Length]);
        }
        for (var strand = 0; strand < 4; strand++)
        {
            var start = Math.PI * (0.19 + strand * 0.055);
            var x = Math.Cos(start) * (outer - 0.03);
            var y = spring + Math.Sin(start) * (outer - 0.03);
            var previous = new Point3D(x, y, far + 0.021);
            for (var i = 1; i <= 8; i++)
            {
                var t = i / 8d;
                var next = new Point3D(x + t * 0.18 + Math.Sin(t * 9 + strand) * 0.09,
                    y - t * (0.58 + strand * 0.17), far + 0.023);
                var width = new Vector3D(0.014, 0, 0);
                plants.Quad(previous - width, previous + width, next + width, next - width, "#4D5238");
                plants.Quad(previous + width, previous - width, next - width, next + width, "#4D5238");
                plants.Ellipsoid(next.X + (i % 2 == 0 ? 0.076 : -0.076), next.Y, next.Z + 0.020,
                    0.092, 0.052, 0.037, i % 3 == 0 ? "#82915A" : "#5B704A", 7);
                previous = next;
            }
        }

        void Wedge(double start, double end, double low, double high, double back, double front, string color)
        {
            var a = Point(start, low, front);
            var b = Point(start, high, front);
            var c = Point(end, high, front);
            var d = Point(end, low, front);
            var e = Point(start, low, back);
            var f = Point(start, high, back);
            var g = Point(end, high, back);
            var h = Point(end, low, back);
            arch.Quad(a, b, c, d, color);
            arch.Quad(h, g, f, e, color);
            arch.Quad(b, f, g, c, color);
            arch.Quad(e, a, d, h, color);
            arch.Quad(a, e, f, b, color);
            arch.Quad(d, c, g, h, color);
        }

        static Point3D Point(double angle, double radius, double z) =>
            new(Math.Cos(angle) * radius, spring + Math.Sin(angle) * radius, z);
    }
}
