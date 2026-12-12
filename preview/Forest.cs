using System.Windows.Input;
using System.Numerics;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly ModelVisual3D forestVisual = new();
    private readonly Model3DGroup forestChunks = new();
    private readonly Dictionary<(int X, int Z), (Model3D Model, bool Detailed)> renderedForest = [];
    private readonly Dictionary<((int X, int Z) Chunk, bool Detailed), (Model3D Model, long Used)> forestCache = [];
    private const int ForestCacheLimit = 40;
    private long forestCacheClock;
    private readonly Dictionary<ushort, TreeState> treeStates = [];
    private readonly List<(Model3DGroup Model, Point3D Pivot, Vector3D Axis, double Start)> fallingTrees = [];

    private bool TimberInReach => ForestRules.NearbyDrop(position.X, position.Y, position.Z, treeStates) is not null;

    private void ClearForest()
    {
        treeStates.Clear();
        fallingTrees.Clear();
        renderedForest.Clear();
        forestCache.Clear();
        forestChunks.Children.Clear();
        forestVisual.Content = null;
    }

    private void UpdateForest()
    {
        forestVisual.Content = renderingUnderworld ? null : forestChunks;
        if (renderingUnderworld)
            return;
        foreach (var chunk in renderedForest.Keys.Where(key => !visibleTerrain.ContainsKey(key)).ToArray())
        {
            forestChunks.Children.Remove(renderedForest[chunk].Model);
            renderedForest.Remove(chunk);
        }
        foreach (var chunk in visibleTerrain.Keys)
        {
            var detail = ForestDetail(chunk);
            if (renderedForest.TryGetValue(chunk, out var previous))
            {
                if (previous.Detailed == detail)
                    continue;
                forestChunks.Children.Remove(previous.Model);
            }
            DrawForestChunk(chunk, detail);
        }
    }

    private void PresentTrees(TreeState[] states)
    {
        if (treeStates.Count == states.Length && states.All(state => treeStates.GetValueOrDefault(state.Id) == state))
            return;
        var previous = new Dictionary<ushort, TreeState>(treeStates);
        treeStates.Clear();
        foreach (var state in states)
            treeStates.Add(state.Id, state);

        foreach (var chunk in renderedForest.Keys.ToArray())
        {
            var redraw = false;
            foreach (var tree in ForestRules.InChunk(chunk))
            {
                var old = previous.GetValueOrDefault(tree.Id);
                var next = treeStates.GetValueOrDefault(tree.Id);
                if (old.IsTopFelled != next.IsTopFelled || old.IsBaseFelled != next.IsBaseFelled ||
                    old.LowerDrop != next.LowerDrop || old.UpperDrop != next.UpperDrop)
                    redraw = true;
                if (!old.IsTopFelled && next.IsTopFelled)
                    StartFallingTree(tree, upper: !next.IsBaseFelled, hasCrown: true);
                else if (!old.IsBaseFelled && next.IsBaseFelled)
                    StartFallingTree(tree, upper: false, hasCrown: false);
            }
            if (!redraw)
                continue;
            forestCache.Remove((chunk, false));
            forestCache.Remove((chunk, true));
            forestChunks.Children.Remove(renderedForest[chunk].Model);
            DrawForestChunk(chunk, ForestDetail(chunk));
        }
        // A retained chunk can change while its forest is out of view.
        foreach (var chunk in forestCache.Keys.Select(key => key.Chunk).Distinct().ToArray())
        {
            if (renderedForest.ContainsKey(chunk))
                continue;
            foreach (var tree in ForestRules.InChunk(chunk))
            {
                var old = previous.GetValueOrDefault(tree.Id);
                var next = treeStates.GetValueOrDefault(tree.Id);
                if (old.IsTopFelled == next.IsTopFelled && old.IsBaseFelled == next.IsBaseFelled &&
                    old.LowerDrop == next.LowerDrop && old.UpperDrop == next.UpperDrop)
                    continue;
                forestCache.Remove((chunk, false));
                forestCache.Remove((chunk, true));
                break;
            }
        }
    }

    private bool ForestDetail((int X, int Z) chunk)
    {
        var radius = options.ShortView ? 0 : 1;
        return activeChunk is not { } center ||
            Math.Abs(chunk.X - center.X) <= radius && Math.Abs(chunk.Z - center.Z) <= radius;
    }

    private void DrawForestChunk((int X, int Z) chunk, bool detailed)
    {
        var key = (chunk, detailed);
        var model = forestCache.TryGetValue(key, out var cached) ? cached.Model : BuildForestChunk(chunk, detailed);
        forestCache[key] = (model, ++forestCacheClock);
        if (forestCache.Count > ForestCacheLimit)
            forestCache.Remove(forestCache.MinBy(pair => pair.Value.Used).Key);
        renderedForest[chunk] = (model, detailed);
        forestChunks.Children.Add(model);
    }

    private Model3D BuildForestChunk((int X, int Z) chunk, bool detailed)
    {
        var shapes = new Shapes();
        foreach (var tree in ForestRules.InChunk(chunk))
        {
            var state = treeStates.GetValueOrDefault(tree.Id);
            if (!state.IsTopFelled)
                DrawTreeSection(shapes, tree, upper: false, hasCrown: true, detailed: detailed);
            else
            {
                var height = state.IsBaseFelled ? 0.28 * tree.Size : tree.UpperCut;
                shapes.Form(tree.X, tree.Y - 0.10, tree.Z, tree.Radius, height + 0.10, tree.Radius, "#826454", 7);
                shapes.Form(tree.X, tree.Y + height - 0.06, tree.Z, tree.Radius * 0.69, 0.07, tree.Radius * 0.69, "#CCAE7F", 7);
            }
            if (state.LowerDrop)
                DrawTimberBundle(shapes, tree, upper: false);
            if (state.UpperDrop)
                DrawTimberBundle(shapes, tree, upper: true);
        }
        return shapes.Build();
    }

    private static void DrawTreeSection(Shapes shapes, ForestTree tree, bool upper, bool hasCrown, bool detailed = true)
    {
        var x = tree.X;
        var z = tree.Z;
        var y = tree.Y;
        var size = tree.Size;
        var ash = ChaosHighlands.AshCover(x, z);
        var pine = ash > 0.28 + tree.Id % 4 * 0.085;
        var scorched = ash > 0.77 && tree.Id % 5 == 0;
        var bottom = upper ? tree.UpperCut : -0.16;
        var height = hasCrown ? tree.TrunkHeight + 0.25 : tree.UpperCut;
        shapes.Form(x, y + bottom, z, tree.Radius, height - bottom, tree.Radius,
            scorched ? "#453C41" : pine ? "#574B47" : "#826454", detailed ? 9 : 5);
        if (!hasCrown)
            return;
        if (pine)
        {
            if (scorched)
                DrawSnag();
            else
                DrawPine();
            return;
        }
        if (!detailed)
        {
            shapes.Rounded(x, y + size * 3.6, z, size * 2.55, size * 3.32, size * 2.12, "#677D49", 8);
            shapes.Form(x + size * 0.22, y + size * 4.97, z - size * 0.35,
                size * 2.06, size * 3.15, size * 1.89, "#899A55", 6);
            return;
        }
        var phase = tree.Id * 2.399963;
        var fork = new Point3D(x, y + Math.Max(bottom + 0.14, tree.TrunkHeight * 0.63), z);
        for (var branch = 0; branch < 5; branch++)
        {
            var angle = phase + branch * Math.Tau / 5;
            var dx = Math.Cos(angle) * size;
            var dz = Math.Sin(angle) * size;
            var tip = new Point3D(x + dx * 1.75, y + size * (4.88 + branch % 2 * 0.49), z + dz * 1.75);
            ConflictScenery.Branch(shapes, fork, tip, tree.Radius * 0.54, tree.Radius * 0.20, "#765942");
            shapes.Rounded(tip.X, tip.Y - 0.86 * size, tip.Z, 1.22 * size, 2.15 * size, 1.16 * size,
                branch % 2 == 0 ? "#687F48" : "#819553", 10);
            shapes.Rounded(tip.X + dx * 0.24, tip.Y + 0.30 * size, tip.Z + dz * 0.24, 0.87 * size, 1.56 * size,
                0.84 * size, branch % 2 == 0 ? "#95A45B" : "#A1AB62", 9);
        }
        shapes.Rounded(x, y + size * 5.17, z - size * 0.36, 1.64 * size, 2.85 * size, 1.45 * size, "#8A9F56", 13);

        void DrawPine()
        {
            var tiers = detailed ? 5 : 3;
            var twist = tree.Id * 2.399963;
            for (var tier = 0; tier < tiers; tier++)
            {
                var t = tier / (double)(tiers - 1);
                var angle = twist + tier * 1.24;
                var branchRadius = size * (2.06 - t * 1.54);
                var crownY = y + size * (2.35 + 4.48 * t);
                var drift = size * (0.10 + t * 0.14);
                var branchX = x + Math.Cos(angle) * drift;
                var branchZ = z + Math.Sin(angle) * drift;
                ConflictScenery.PineBough(shapes, branchX, crownY, branchZ, branchRadius, size * (2.23 - 0.92 * t),
                    angle, tier % 2 == 0 ? "#414F49" : "#56675B", detailed ? 11 : 7);
            }
        }

        void DrawSnag()
        {
            var count = detailed ? 5 : 3;
            for (var branch = 0; branch < count; branch++)
            {
                var angle = tree.Id * 2.399963 + branch * 2.399963;
                var baseY = y + size * (2.34 + 1.71 * branch / (count - 1.0));
                var reach = size * (1.18 - branch * 0.12);
                var dx = Math.Cos(angle) * reach;
                var dz = Math.Sin(angle) * reach;
                var root = new Point3D(x, baseY, z);
                var bend = new Point3D(x + dx * 0.58, baseY + 0.25 * size, z + dz * 0.58);
                var tip = new Point3D(x + dx, baseY + 0.97 * size, z + dz);
                ConflictScenery.Branch(shapes, root, bend, 0.135 * size, 0.073 * size, "#4B4244");
                ConflictScenery.Branch(shapes, bend, tip, 0.073 * size, 0.016 * size, "#53484A");
            }
        }
    }

    private static void DrawTimberBundle(Shapes shapes, ForestTree tree, bool upper)
    {
        var at = ForestRules.DropPosition(tree, upper);
        for (var i = -1; i <= 1; i++)
        {
            var x = at.X + i * 0.22;
            shapes.Form(x, at.Y + 0.08 + Math.Abs(i) * 0.015, at.Z, 0.22, 0.28, 0.40, "#855F48", 7);
            shapes.Form(x, at.Y + 0.07, at.Z + 0.22, 0.14, 0.21, 0.14, "#D4AB76", 7);
        }
    }

    private void StartFallingTree(ForestTree tree, bool upper, bool hasCrown)
    {
        var shapes = new Shapes();
        DrawTreeSection(shapes, tree, upper, hasCrown);
        var animated = new Model3DGroup { Children = { shapes.Build() } };
        forestChunks.Children.Add(animated);
        var landing = ForestRules.DropPosition(tree, upper);
        var pivot = new Point3D(tree.X, tree.Y + (upper ? tree.UpperCut : 0.18), tree.Z);
        var axis = new Vector3D(landing.Z - tree.Z, 0, tree.X - landing.X);
        fallingTrees.Add((animated, pivot, axis, animationTime));
    }

    private void AnimateFallingTrees()
    {
        for (var i = fallingTrees.Count - 1; i >= 0; i--)
        {
            var (model, pivot, axis, start) = fallingTrees[i];
            var t = (animationTime - start) / 0.72;
            if (t >= 1)
            {
                forestChunks.Children.Remove(model);
                fallingTrees.RemoveAt(i);
                continue;
            }
            var motion = new Transform3DGroup
            {
                Children =
                {
                    new RotateTransform3D(new AxisAngleRotation3D(axis, t * t * 91), pivot),
                    new TranslateTransform3D(0, -0.48 * t * t, 0)
                }
            };
            model.Transform = motion;
        }
    }

    private bool repeatingChop;
    private long nextChopSwing;

    private bool TryChopTree()
    {
        if (AimTree() is not { } hit)
            return false;
        var tool = SelectedTool;
        if (tool is not (ToolsOwned.WoodenAxe or ToolsOwned.StoneAxe))
            tool = ToolsOwned.None;
        if (tool == ToolsOwned.None && hit.Distance > ForestRules.HandReach)
        {
            ShowCommandNotice("Move closer to punch the trunk.");
            return false;
        }
        if (Environment.TickCount64 < nextChopSwing || pendingCombatIntent != CombatIntent.None)
            return true;

        harvestTool = tool == ToolsOwned.None ? bareHand : HeldItemModel();
        harvestSwing = 0.48;
        nextChopSwing = Environment.TickCount64 + 500;
        QueueCombat(CombatIntent.ChopTree, tool.ToString());
        return true;
    }

    private void RepeatChop()
    {
        if (!repeatingChop)
            return;
        if (Mouse.LeftButton != MouseButtonState.Pressed)
        {
            repeatingChop = false;
            return;
        }
        if (Environment.TickCount64 >= nextChopSwing)
            TryChopTree();
    }

    private TreeHit? AimTree()
    {
        var eye = CombatEye();
        var look = LookDirection();
        var origin = new Vector3((float)eye.X, (float)eye.Y, (float)eye.Z);
        var forward = new Vector3((float)look.X, (float)look.Y, (float)look.Z);
        if (ForestRules.Aim(origin, forward, treeStates) is not { } hit ||
            !GatheringSightClear(eye, look, hit.Distance - 0.08))
            return null;
        return hit;
    }

    private bool GatheringSightClear(Point3D eye, Vector3D look, double reach)
    {
        for (var distance = 0.15; distance < reach; distance += 0.15)
        {
            var point = eye + look * distance;
            if (WorldSites.InWillowbankShelter(point.X, point.Y, point.Z) ||
                TownLayout.SolidStructure(point.X, point.Y, point.Z) ||
                NaturalSolid(point.X, point.Y, point.Z) || SolidPlacedBlock(CellAt(point)))
                return false;
        }
        return true;
    }
}
