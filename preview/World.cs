using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private const int ChunkSize = 24;
    private const int WorldEdge = 144;
    private const int RetainedChunkCount = 12;
    private (int X, int Z)? activeChunk;
    private readonly List<((int X, int Z) Key, Model3DGroup Mesh)> retainedTerrain = [];

    private const int TerrainWorkers = 2;
    private const int TerrainAttachmentsPerUpdate = 2;
    private (int X, int Z)[] wantedTerrain = [];
    private readonly Dictionary<(int X, int Z), (Task<Model3DGroup> Build, CancellationTokenSource Lifetime)> preparingTerrain = [];
    private bool backgroundTerrainFailed;
    private bool renderingUnderworld;

    private bool NearChaosInterior => position.Y < -1.0 && (ChaosCavern.Contains(position.X, position.Z) || ChaosStairs.Contains(position.X, position.Z));

    private void CancelTerrainBuilds()
    {
        foreach (var pending in preparingTerrain.Values)
            pending.Lifetime.Cancel();
    }

    private void UpdateLandscape(bool? streaming = null)
    {
        var stream = streaming ?? IsLoaded;
        var room = stream ? TerrainAttachmentsPerUpdate : int.MaxValue;
        var center = ((int)Math.Floor(position.X / ChunkSize),
                      (int)Math.Floor(position.Z / ChunkSize));
        var underground = NearChaosInterior;
        if (center != activeChunk || underground != renderingUnderworld)
        {
            var previousCenter = activeChunk ?? center;
            renderingUnderworld = underground;
            PresentChaosCavern();
            activeChunk = center;
            var needed = new List<(int X, int Z)>();
            var radius = underground || options.ShortView ? 1 : 2;
            for (var x = center.Item1 - radius; x <= center.Item1 + radius; x++)
            for (var z = center.Item2 - radius; z <= center.Item2 + radius; z++)
                if (x is >= -6 and < 6 && z is >= -6 and < 6)
                    needed.Add((x, z));
            wantedTerrain = needed.OrderBy(key => Math.Abs(key.X - center.Item1) + Math.Abs(key.Z - center.Item2)).ToArray();

            foreach (var (key, job) in preparingTerrain)
                if (!wantedTerrain.Contains(key))
                    job.Lifetime.Cancel();
            foreach (var key in visibleTerrain.Keys.Where(key => !needed.Contains(key))
                .OrderByDescending(key => Math.Abs(key.X - previousCenter.X) + Math.Abs(key.Z - previousCenter.Z)).ToArray())
            {
                var mesh = visibleTerrain[key];
                landscape.Children.Remove(mesh);
                visibleTerrain.Remove(key);
                RetainTerrain(key, mesh);
            }

            var showLandmark = !underground && Math.Abs(center.Item1) <= 1 && Math.Abs(center.Item2) <= 1;
            if (showLandmark && !landscape.Children.Contains(nearbyLandmark))
                landscape.Children.Add(nearbyLandmark);
            else if (!showLandmark)
                landscape.Children.Remove(nearbyLandmark);
            UpdateForest();
        }

        if (visibleTerrain.Count == wantedTerrain.Length && preparingTerrain.Count == 0)
        {
            PresentDistantTerrain(center, underground);
            return;
        }

        var forestChanged = false;
        foreach (var key in preparingTerrain.Keys.ToArray())
        {
            var (build, lifetime) = preparingTerrain[key];
            if (!build.IsCompleted)
                continue;
            var invalidated = lifetime.IsCancellationRequested;
            var visible = visibleTerrain.ContainsKey(key);
            var needed = wantedTerrain.Contains(key);
            if (build.IsCompletedSuccessfully && !invalidated && !visible && needed && room == 0)
                continue;
            preparingTerrain.Remove(key);
            lifetime.Dispose();
            if (build.IsFaulted)
            {
                System.Diagnostics.Debug.WriteLine(build.Exception);
                backgroundTerrainFailed |= !invalidated;
                continue;
            }
            if (invalidated || visible || build.IsCanceled)
                continue;
            if (needed)
                AttachTerrain(key, build.Result);
            else
                RetainTerrain(key, build.Result);
        }

        foreach (var key in wantedTerrain)
        {
            if (visibleTerrain.ContainsKey(key))
                continue;
            var cachedIndex = retainedTerrain.FindIndex(entry => entry.Key == key);
            if (cachedIndex >= 0 && room > 0)
            {
                var mesh = retainedTerrain[cachedIndex].Mesh;
                retainedTerrain.RemoveAt(cachedIndex);
                AttachTerrain(key, mesh);
            }
            else if ((!stream || backgroundTerrainFailed || digsByChunk.ContainsKey(key)) && room > 0)
            {
                AttachTerrain(key, BuildTerrainChunk(key.X, key.Z));
            }
            else if (stream && cachedIndex < 0 && !backgroundTerrainFailed && !digsByChunk.ContainsKey(key) &&
                preparingTerrain.Count < TerrainWorkers && !preparingTerrain.ContainsKey(key))
            {
                // Only untouched terrain is built here. Excavated chunks read the live world state on the UI thread.
                var layout = wilderness;
                var lifetime = new CancellationTokenSource();
                var token = lifetime.Token;
                preparingTerrain.Add(key, (Task.Run(
                    () => BuildTerrainChunk(key.X, key.Z, pristine: true, layout: layout, token: token), token), lifetime));
            }
        }

        if (forestChanged)
            UpdateForest();
        PresentDistantTerrain(center, underground, forestChanged);

        void AttachTerrain((int X, int Z) key, Model3DGroup mesh)
        {
            visibleTerrain.Add(key, mesh);
            landscape.Children.Add(mesh);
            room--;
            forestChanged = true;
        }
    }

    private void RetainTerrain((int X, int Z) key, Model3DGroup mesh)
    {
        retainedTerrain.Add((key, mesh));
        if (retainedTerrain.Count > RetainedChunkCount)
            retainedTerrain.RemoveAt(0);
    }

    private Model3DGroup BuildTerrainChunk(int chunkX, int chunkZ, bool pristine = false, WildernessLayout? layout = null,
        CancellationToken token = default)
    {
        // Excavation faces use hard edges at the cut, and pristine ground shares its smooth corners.
        var model = new Shapes(shareVertices: pristine || !digsByChunk.ContainsKey((chunkX, chunkZ)));
        var ground = new Shapes(shareVertices: true);
        var startX = chunkX * ChunkSize;
        var startZ = chunkZ * ChunkSize;
        var terrainLayout = layout ?? wilderness;
        var trails = terrainLayout.Trails;
        token.ThrowIfCancellationRequested();
        const double spacing = TerrainCell.Size;
        const int cells = (int)(ChunkSize / spacing);
        var grid = new Point3D[cells + 1, cells + 1];
        var flatTiles = new (string? Color, double Height, bool Natural)[cells, cells];
        for (var ix = 0; ix <= cells; ix++)
        {
            var x = startX + ix * spacing;
            for (var iz = 0; iz <= cells; iz++)
            {
                var z = startZ + iz * spacing;
                grid[ix, iz] = new Point3D(x, TerrainHeight(x, z), z);
            }
        }
        var lighting = BakeTownShadows(chunkX, chunkZ, cells, spacing);
        var terrainX = TerrainCell.Index(startX);
        var terrainZ = TerrainCell.Index(startZ);
        for (var ix = 0; ix < cells; ix++)
        for (var iz = 0; iz < cells; iz++)
        {
            var a = grid[ix, iz];
            var b = grid[ix + 1, iz];
            var c = grid[ix + 1, iz + 1];
            var d = grid[ix, iz + 1];
            var x = a.X;
            var z = a.Z;
            if (ChaosStairs.CutsSurface(x + spacing / 2, z + spacing / 2, (a.Y + c.Y) / 2))
                continue;
            var cellX = terrainX + ix;
            var cellZ = terrainZ + iz;
            var pavement = TownLayout.Paving(x, z);
            var natural = pavement is null;
            var surface = natural ? ground : model;
            var color = natural ? "#FFFFFF" : ShadeTerrain(pavement!,
                (byte)Math.Round(2 * SampleGroundShadow(lighting, (ix + 0.5) / cells, (iz + 0.5) / cells)));
            if (!pristine && dugColumns.ContainsKey((cellX, cellZ)))
            {
                DigSurface(surface, a, c, b, color, cellX, cellZ);
                DigSurface(surface, a, d, c, color, cellX, cellZ);
            }
            else if (a.Y == b.Y && a.Y == c.Y && a.Y == d.Y)
                flatTiles[ix, iz] = (color, a.Y, natural);
            else
                surface.Quad(a, d, c, b, color);
        }

        for (var x = 0; x < cells; x++)
        for (var z = 0; z < cells; z++)
        {
            var tile = flatTiles[x, z];
            if (tile.Color is not { } color)
                continue;
            var right = x + 1;
            while (right < cells && flatTiles[right, z] == tile)
                right++;
            var far = z + 1;
            while (far < cells && MatchingRun(far))
                far++;
            var surface = tile.Natural ? ground : model;
            surface.Quad(grid[x, z], grid[x, far], grid[right, far], grid[right, z], color);
            for (var ix = x; ix < right; ix++)
            for (var iz = z; iz < far; iz++)
                flatTiles[ix, iz] = default;

            bool MatchingRun(int row)
            {
                for (var ix = x; ix < right; ix++)
                    if (flatTiles[ix, row] != tile)
                        return false;
                return true;
            }
        }

        if (!pristine)
            DrawDigVoids(model, chunkX, chunkZ);
        token.ThrowIfCancellationRequested();
        AddMeadowDetails(model, chunkX, chunkZ, pristine, trails);
        var rocks = model.Build();
        var floorMaterial = groundMaterials.GetOrAdd((terrainLayout.Generation, startX, startZ),
            static (key, data) => MakeGroundBlend(key.X, key.Z, data.Lighting, data.Trails, data.Token),
            (Lighting: lighting, Trails: trails, Token: token));
        var floor = ground.Build(surfaceMaterial: _ => floorMaterial,
            project: point => GroundTextureCoordinate(point, startX, startZ));
        token.ThrowIfCancellationRequested();
        var sites = BuildDistricts(chunkX, chunkZ);
        var riverbed = DrawRiver(startX, startZ);
        var district = new Model3DGroup { Children = { floor, rocks } };
        if (riverbed is not null)
            district.Children.Add(riverbed);
        if (sites is not null)
            district.Children.Add(sites);
        district.Freeze();
        return district;
    }

    private void AddMeadowDetails(Shapes model, int chunkX, int chunkZ, bool pristine, WildernessTrails trails)
    {
        var random = new Random(unchecked(chunkX * 73856093 ^ chunkZ * 19349663));
        for (var patch = 0; patch < 49; patch++)
        {
            var x = (chunkX + random.NextDouble()) * ChunkSize;
            var z = (chunkZ + random.NextDouble()) * ChunkSize;
            AddPatch(x, z, onWillowbankVerge: false);
        }

        if (chunkX == 0 && chunkZ is -1 or 0)
        {
            // A denser verge frames the cottage walk while the rest of the streamed meadow stays sparse.
            var firstZ = Math.Max(-13.5, chunkZ * ChunkSize);
            var lastZ = Math.Min(8.2, (chunkZ + 1) * ChunkSize);
            for (var centerZ = firstZ + 0.45; centerZ + 0.35 < lastZ; centerZ += 0.80)
            {
                var side = random.Next(2) == 0 ? -1 : 1;
                var centerDistance = 1.72 + random.NextDouble() * 0.82;
                for (var stem = 0; stem < 4; stem++)
                {
                    var z = centerZ + (random.NextDouble() - 0.5) * 0.72;
                    var distance = centerDistance + (random.NextDouble() - 0.5) * 0.80;
                    var x = 2.6 + Math.Sin(z * 0.13) * 2 + side * distance;
                    if (x is >= 0 and < ChunkSize)
                        AddPatch(x, z, onWillowbankVerge: true);
                }
            }
        }

        void AddPatch(double x, double z, bool onWillowbankVerge)
        {
            if (Math.Abs(z - River(x)) < 2.8 || TownLayout.Reserved(x, z, 0.45) ||
                TownLayout.Paving(x, z) is not null ||
                (z < 16 && Math.Abs(x - (2.6 + Math.Sin(z * 0.13) * 2)) < 1.25))
                return;
            if (TownLayout.WillowbankCabin.Contains(x, z, 0.75) || TownLayout.InWillowbankGarden(x, z, 0.20))
                return;
            var cellX = TerrainCell.Index(x);
            var cellZ = TerrainCell.Index(z);
            if (trails.Covers(cellX, cellZ) || !pristine && dugColumns.ContainsKey((cellX, cellZ)))
                return;

            var y = TerrainHeight(x, z);
            var ash = ChaosHighlands.AshCover(x, z);
            var meadow = Math.Sin(x * 0.74 + z * 0.58) * Math.Cos(z * 0.49);
            var density = meadow * 0.23 + 0.70;
            if ((!onWillowbankVerge && random.NextDouble() > density) || ash > 0.65 && meadow < 0.35)
                return;
            var petal = meadow < 0.32 ? "#F2E7CA" : "#A98BC6";
            var flowering = ash < 0.40 && (onWillowbankVerge ? random.Next(5) < 3 : meadow > 0.07 && random.Next(3) == 0);
            var wind = random.NextDouble() * Math.Tau;
            for (var blade = 0; blade < 4; blade++)
            {
                var angle = wind + Math.Tau * blade / 4;
                var spread = 0.13 + random.NextDouble() * 0.13;
                var dx = Math.Cos(angle) * spread;
                var dz = Math.Sin(angle) * spread;
                var height = 0.16 + random.NextDouble() * 0.22;
                var root = new Point3D(x + dx * 0.20, y - 0.034, z + dz * 0.20);
                var across = new Vector3D(-dz, 0, dx) * 0.11;
                var bend = root + new Vector3D(dx * 0.28, height * 0.57, dz * 0.28);
                var tip = root + new Vector3D(dx * 0.92, height, dz * 0.92);
                var color = ash > 0.40 ? "#777660" : blade % 2 == 0 ? "#7F8E43" : "#A5A455";
                var edge = across * 0.52;
                model.Quad(root - across, root + across, bend + edge, bend - edge, color);
                model.Quad(bend - edge, bend + edge, root + across, root - across, color);
                model.Triangle(bend - edge, bend + edge, tip, color);
                model.Triangle(bend + edge, bend - edge, tip, color);
                if (flowering && blade is 0 or 3)
                    MeadowFlower(tip, petal, angle);
            }
        }

        void MeadowFlower(Point3D center, string petal, double turn)
        {
            var lift = new Vector3D(0, 0.018, 0);
            for (var leaf = 0; leaf < 5; leaf++)
            {
                var angle = turn + leaf * Math.Tau / 5;
                var stem = new Vector3D(Math.Cos(angle), 0, Math.Sin(angle));
                var cross = new Vector3D(-stem.Z, 0, stem.X) * 0.018;
                var edge = center + stem * 0.061 + lift;
                var near = center + stem * 0.027;
                model.Quad(center, near + cross, edge, near - cross, petal);
            }
            model.Form(center.X, center.Y + 0.007, center.Z, 0.022, 0.021, 0.022, "#CF9E45", 5);
        }
    }
}
