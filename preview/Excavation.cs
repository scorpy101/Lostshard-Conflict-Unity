using System.IO;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly HashSet<TerrainCell> dugCells = [];
    private readonly Dictionary<(int X, int Z), HashSet<int>> dugColumns = [];
    private readonly Dictionary<(int X, int Z), List<TerrainCell>> digsByChunk = [];

    private void ApplyExcavations(TerrainCell[] actual)
    {
        if (dugCells.SetEquals(actual))
            return;
        var changes = new HashSet<TerrainCell>(dugCells);
        changes.SymmetricExceptWith(actual);
        dugCells.Clear();
        dugCells.UnionWith(actual);
        dugColumns.Clear();
        digsByChunk.Clear();
        foreach (var cell in dugCells)
        {
            if (!dugColumns.TryGetValue((cell.X, cell.Z), out var column))
                dugColumns.Add((cell.X, cell.Z), column = []);
            column.Add(cell.Y);
            var chunk = ChunkAt(cell.X, cell.Z);
            if (!digsByChunk.TryGetValue(chunk, out var cells))
                digsByChunk.Add(chunk, cells = []);
            cells.Add(cell);
        }

        var affected = new HashSet<(int X, int Z)>();
        var shadows = new HashSet<(int X, int Z)>();
        foreach (var cell in changes)
        {
            affected.Add(ChunkAt(cell.X, cell.Z));
            affected.Add(ChunkAt(cell.X - 1, cell.Z));
            affected.Add(ChunkAt(cell.X + 1, cell.Z));
            affected.Add(ChunkAt(cell.X, cell.Z - 1));
            affected.Add(ChunkAt(cell.X, cell.Z + 1));
            const int shadowMargin = 10;
            var (left, near) = ChunkAt(cell.X - shadowMargin, cell.Z - shadowMargin);
            var (right, far) = ChunkAt(cell.X + shadowMargin, cell.Z + shadowMargin);
            for (var x = left; x <= right; x++)
            for (var z = near; z <= far; z++)
                shadows.Add((x, z));
        }
        retainedTerrain.RemoveAll(entry => affected.Contains(entry.Key));
        foreach (var key in affected)
        {
            if (preparingTerrain.TryGetValue(key, out var pending))
                pending.Lifetime.Cancel();
            if (!visibleTerrain.TryGetValue(key, out var previous))
                continue;
            var replacement = BuildTerrainChunk(key.X, key.Z);
            landscape.Children.Remove(previous);
            landscape.Children.Add(replacement);
            visibleTerrain[key] = replacement;
        }
        foreach (var key in shadows)
            InvalidateForestChunk(key, shadowsOnly: true);
    }

    private static (int X, int Z) ChunkAt(int x, int z) =>
        ((int)Math.Floor(x * TerrainCell.Size / ChunkSize), (int)Math.Floor(z * TerrainCell.Size / ChunkSize));

    private bool NaturalSolid(double x, double y, double z) =>
        wilderness.Solid(x, y, z) || ExcavationRules.NaturalAt(x, y, z) && !dugCells.Contains(TerrainCell.At(x, y, z));

    private double NaturalFloor(double x, double z, double ceiling)
    {
        if (ChaosStairs.TryFloor(x, z, ceiling, out var stairFloor))
            return stairFloor;
        if (ChaosCavern.TryFloor(x, z, ceiling, out var caveFloor))
            return caveFloor;
        var slope = WorldTerrain.Height(x, z);
        if (ceiling >= WorldTerrain.BridgeTop && WorldTerrain.OnBridge(x, z))
            slope = Math.Max(slope, WorldTerrain.BridgeTop);
        if (!dugColumns.TryGetValue((TerrainCell.Index(x), TerrainCell.Index(z)), out var column))
            return slope <= ceiling ? slope : double.NegativeInfinity;

        var surfaceCell = TerrainCell.Index(slope - 0.0001);
        if (slope <= ceiling && !column.Contains(surfaceCell))
            return slope;
        var current = Math.Min(surfaceCell, TerrainCell.Index(ceiling - 0.0001));
        while (current >= TerrainCell.MinimumY && column.Contains(current))
            current--;
        return current < TerrainCell.MinimumY ? ExcavationRules.Floor
            : Math.Min(slope, (current + 1) * TerrainCell.Size);
    }

    private bool TerrainBodyBlocked(double x, double foot, double z, bool standing = false)
    {
        // The lower sample allows ordinary slopes while keeping tunnel walls and ceilings solid.
        var top = crouching && !standing ? 1.16 : 1.52;
        var offset = 0.20;
        for (var dy = 0.31; dy <= top + 0.15; dy += 0.23)
        {
            var y = foot + Math.Min(dy, top);
            if (ChaosStairs.Solid(x, y, z, 0.17) || TownLandmarks.Solid(x, y, z, 0.17) ||
                z > 0 && TownLayout.UpperStorySolid(x, y, z, 0.17) || NaturalSolid(x, y, z) || NaturalSolid(x - offset, y, z) || NaturalSolid(x + offset, y, z) ||
                NaturalSolid(x, y, z - offset) || NaturalSolid(x, y, z + offset))
                return true;
        }
        return false;
    }

    private void DigSurface(Shapes mesh, Point3D a, Point3D b, Point3D c, string color, int x, int z)
    {
        if (!dugColumns.TryGetValue((x, z), out var holes))
        {
            mesh.Triangle(a, b, c, color);
            return;
        }

        var minimum = TerrainCell.Index(Math.Min(a.Y, Math.Min(b.Y, c.Y)));
        var maximum = TerrainCell.Index(Math.Max(a.Y, Math.Max(b.Y, c.Y)));
        if (minimum == maximum)
        {
            if (!holes.Contains(minimum))
                mesh.Triangle(a, b, c, color);
            return;
        }

        for (var y = minimum; y <= maximum; y++)
        {
            if (holes.Contains(y))
                continue;
            var lower = y * TerrainCell.Size;
            var upper = lower + TerrainCell.Size;
            var band = ClipPolygon([a, b, c], point => point.Y - lower);
            Paint(mesh, ClipPolygon(band, point => upper - point.Y), color);
        }
    }

    private void DrawDigVoids(Shapes mesh, int chunkX, int chunkZ)
    {
        if (!digsByChunk.TryGetValue((chunkX, chunkZ), out var cells))
            return;
        var size = TerrainCell.Size;
        foreach (var cell in cells)
        {
            var left = cell.X * size;
            var bottom = cell.Y * size;
            var near = cell.Z * size;
            var right = left + size;
            var ceiling = bottom + size;
            var far = near + size;
            var a = new Point3D(left, bottom, near);
            var b = new Point3D(right, bottom, near);
            var c = new Point3D(right, bottom, far);
            var d = new Point3D(left, bottom, far);
            var up = new Vector3D(0, size, 0);
            const string wall = "#807062";
            if (!dugCells.Contains(cell with { Y = cell.Y - 1 }))
                NaturalFace(mesh, [a, d, c, b], "#796858");
            if (!dugCells.Contains(cell with { Y = cell.Y + 1 }))
                NaturalFace(mesh, [a + up, b + up, c + up, d + up], "#62544C");
            if (!dugCells.Contains(cell with { X = cell.X - 1 }))
                NaturalFace(mesh, [a, a + up, d + up, d], wall);
            if (!dugCells.Contains(cell with { X = cell.X + 1 }))
                NaturalFace(mesh, [b, c, c + up, b + up], wall);
            if (!dugCells.Contains(cell with { Z = cell.Z - 1 }))
                NaturalFace(mesh, [a, b, b + up, a + up], wall);
            if (!dugCells.Contains(cell with { Z = cell.Z + 1 }))
                NaturalFace(mesh, [d, d + up, c + up, c], wall);
        }
    }

    private static void NaturalFace(Shapes mesh, Point3D[] face, string color) =>
        Paint(mesh, ClipPolygon(face, point => TerrainHeight(point.X, point.Z) - point.Y), color);

    private static Point3D[] ClipPolygon(Point3D[] polygon, Func<Point3D, double> distance)
    {
        if (polygon.Length == 0)
            return [];
        var result = new List<Point3D>(polygon.Length + 1);
        var previous = polygon[^1];
        var previousDepth = distance(previous);
        foreach (var point in polygon)
        {
            var depth = distance(point);
            if ((previousDepth >= 0) != (depth >= 0))
                result.Add(previous + (point - previous) * (previousDepth / (previousDepth - depth)));
            if (depth >= 0)
                result.Add(point);
            previous = point;
            previousDepth = depth;
        }
        return result.ToArray();
    }

    private static void Paint(Shapes mesh, Point3D[] polygon, string color)
    {
        for (var i = 1; i < polygon.Length - 1; i++)
            mesh.Triangle(polygon[0], polygon[i], polygon[i + 1], color);
    }

    private void BeginBlockSwing()
    {
        harvestSwing = 0.48;
        harvestTool = SelectedTool == ToolsOwned.None ? bareHand : HeldItemModel() ?? bareHand;
    }

    private void CaptureDigging(string directory)
    {
        var test = Path.Combine(Path.GetTempPath(), "lostshard-digging-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(test);
        var save = Path.Combine(test, "world.json");
        try
        {
            using var host = new IsolatedPlaytestHost(save);
            sessionServer = host.Target;
            Capture(directory, CaptureDigFrame);
        }
        finally
        {
            File.Delete(save);
            File.Delete(save + ".tmp");
            File.Delete(save + ".lock");
            Directory.Delete(test);
        }
    }

    private void CaptureDigFrame(int frame)
    {
        if (frame <= 45)
        {
            CaptureControlsFrame(frame);
            return;
        }
        // This dig is on the wilderness side of the enlarged north precinct.
        const double digX = -7.125, digZ = 15.375;
        if (frame is >= 46 and <= 49)
        {
            if (frame == 46)
            {
                HandleEscape();
                CheckTerrainCache();
                CheckConstructionReuse();
            }
            var remaining = 50 - frame;
            var x = position.X + (digX - position.X) / remaining;
            var z = position.Z + (digZ + 0.645 - position.Z) / remaining;
            position = new Point3D(x, GroundAt(x, z), z);
            yaw = Math.PI;
            pitch = -0.96;
            buildMode = true;
            var pose = LocalPose();
            Task.Run(() => PresenceWire.ExchangeAsync(pose, server: sessionServer)).GetAwaiter().GetResult();
        }

        if (frame is 50 or 51 or 52 or 55 or 60)
        {
            var levels = (frame - 50) / 5;
            var aimY = GroundAt(digX, digZ) - 0.09 - levels * 0.75;
            pitch = Math.Atan2(aimY - CombatEye().Y, position.Z - digZ);
            var target = FindCameraDigTarget();
            if (target is not { } cell)
                throw new InvalidOperationException($"Dig capture missed the ground at frame {frame}.");
            var targetBlock = new WorldBlock(cell.X, cell.Y, cell.Z, 0);
            if (frame != 50)
                Thread.Sleep(BlockStrikeIntervalMs);
            var result = frame <= 51 ? ReadFromCapture(BuildAction.Dig, targetBlock) :
                FinishCaptureBreak(BuildAction.Dig, targetBlock, LocalPose());
            if (frame <= 51 && (result.Notice != BuildNotice.Breaking ||
                result.BreakProgress != (frame - 49) * SurvivalRules.MiningPower(SelectedTool) * 255 / 8))
                throw new InvalidOperationException("The server returned the wrong progress for the equipped pickaxe.");
            if (frame >= 52 && !result.Accepted)
                throw new InvalidOperationException($"Dig capture failed at frame {frame}: {result.Notice}.");
            BeginBlockSwing();
            AcceptSnapshot(result);
            PresentBreakProgress(BuildAction.Dig, targetBlock, result);
            ShowBuildNotice(BuildAction.Dig, result.Notice);
        }

        if (frame == 62)
            pitch = -0.58;
        if (frame >= 64)
        {
            for (var tick = 0; tick < 5; tick++)
                Step(frame < 69 ? 1 : 0, 0, 1.05, 0.025);
        }
        if (frame == 68)
            pitch = 1.28;
        if (frame == 75)
        {
            if (position.Y >= GroundAt(position.X, position.Z) - 0.7)
                throw new InvalidOperationException($"The adventurer did not descend into the shaft: {position}.");
            pitch = 1.28;
        }
        if (frame == 77)
        {
            var floorBlock = new Cell(3, 14, 7);
            var corner = floorBlock.Corner;
            var x = corner.X + BlockSize + 0.12;
            var z = corner.Z + BlockSize * 0.5;
            var top = corner.Y + BlockSize;
            placed.Add(floorBlock, 0);
            if (WalkingSurface(x, z, top + 0.06) != top)
                throw new InvalidOperationException("Overlapping feet should have support from the neighboring floor.");
            placed.Remove(floorBlock);
            if (WalkingSurface(x, z, top + 0.06) >= top)
                throw new InvalidOperationException("A removed floor block still supported the player.");
        }
        DrawSparring(0.125);
        ViewPlayer();
        if (frame is 50 or 51 && breakVisual.Content is null || frame == 52 && breakVisual.Content is not null)
            throw new InvalidOperationException("Excavation cracks did not appear while breaking and clear when finished.");
        if (frame is 50 or 51 or 52)
            sparringWeapon.Content = null;
    }

    private void CheckTerrainCache()
    {
        var before = position;
        var originalDigs = dugCells.ToArray();
        var extra = new TerrainCell(-62, -2, 3);
        position = new Point3D(5, 1, 5);
        UpdateLandscape();
        var initial = visibleTerrain[(-2, 0)];
        position.X = 25;
        UpdateLandscape();
        position.X = 5;
        UpdateLandscape();
        if (!ReferenceEquals(initial, visibleTerrain[(-2, 0)]))
            throw new InvalidOperationException("Crossing a chunk boundary rebuilt a retained mesh.");
        position.X = 25;
        UpdateLandscape();
        ApplyExcavations([.. originalDigs, extra]);
        position.X = 5;
        UpdateLandscape();
        if (ReferenceEquals(initial, visibleTerrain[(-2, 0)]))
            throw new InvalidOperationException("An edited off-screen chunk kept a stale mesh.");
        ApplyExcavations(originalDigs);
        position = before;
        UpdateLandscape();
    }

    private void CheckConstructionReuse()
    {
        var left = new Cell(31, 16, 0);
        var right = new Cell(32, 16, 0);
        var remote = new Cell(90, 16, 0);
        placed.Add(left, 0);
        placed.Add(right, 0);
        placed.Add(remote, 1);
        DrawConstruction();
        var nearMesh = constructionChunks[(1, 0)];
        var farMesh = constructionChunks[(2, 0)];
        DrawConstruction();
        if (!ReferenceEquals(nearMesh, constructionChunks[(1, 0)]))
            throw new InvalidOperationException("An unchanged block snapshot remeshed construction.");
        placed.Remove(left);
        DrawConstruction();
        if (ReferenceEquals(nearMesh, constructionChunks[(1, 0)]) ||
            !ReferenceEquals(farMesh, constructionChunks[(2, 0)]))
            throw new InvalidOperationException("A boundary edit should update its neighboring face and reuse distant construction.");
        placed.Remove(right);
        placed.Remove(remote);
        DrawConstruction();
    }

    private TerrainCell? FindCameraDigTarget()
    {
        var eye = CombatEye();
        var direction = LookDirection();
        for (var distance = 0.05; distance <= ExcavationRules.Reach; distance += 0.05)
        {
            var point = eye + direction * distance;
            if (NaturalSolid(point.X, point.Y, point.Z))
                return TerrainCell.At(point.X, point.Y, point.Z);
        }
        return null;
    }
}
