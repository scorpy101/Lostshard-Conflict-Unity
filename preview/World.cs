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
    private (int X, int Z)[] wantedTerrain = [];
    private readonly Dictionary<(int X, int Z), (Task<Model3DGroup> Build, bool Invalidated)> preparingTerrain = [];
    private bool backgroundTerrainFailed;
    private bool renderingUnderworld;

    private bool NearChaosInterior => position.Y < -1.0 && (ChaosCavern.Contains(position.X, position.Z) || ChaosStairs.Contains(position.X, position.Z));

    private void UpdateLandscape()
    {
        var center = ((int)Math.Floor(position.X / ChunkSize),
                      (int)Math.Floor(position.Z / ChunkSize));
        var underground = NearChaosInterior;
        if (center != activeChunk || underground != renderingUnderworld)
        {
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

            foreach (var key in visibleTerrain.Keys.Where(key => !needed.Contains(key)).ToArray())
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
            return;

        var forestChanged = false;
        foreach (var key in preparingTerrain.Keys.ToArray())
        {
            var (build, invalidated) = preparingTerrain[key];
            if (!build.IsCompleted)
                continue;
            preparingTerrain.Remove(key);
            if (!build.IsCompletedSuccessfully)
            {
                System.Diagnostics.Debug.WriteLine(build.Exception);
                backgroundTerrainFailed = true;
                continue;
            }
            if (invalidated || visibleTerrain.ContainsKey(key))
                continue;
            if (wantedTerrain.Contains(key))
                AttachTerrain(key, build.Result);
            else
                RetainTerrain(key, build.Result);
        }

        foreach (var key in wantedTerrain)
        {
            if (visibleTerrain.ContainsKey(key))
                continue;
            var cachedIndex = retainedTerrain.FindIndex(entry => entry.Key == key);
            if (cachedIndex >= 0)
            {
                var mesh = retainedTerrain[cachedIndex].Mesh;
                retainedTerrain.RemoveAt(cachedIndex);
                AttachTerrain(key, mesh);
            }
            else if (!IsLoaded || backgroundTerrainFailed || key == center || digsByChunk.ContainsKey(key))
            {
                AttachTerrain(key, BuildTerrainChunk(key.X, key.Z));
            }
            else if (preparingTerrain.Count < TerrainWorkers && !preparingTerrain.ContainsKey(key))
            {
                // Only untouched terrain is built here. Excavated chunks read the live world state on the UI thread.
                preparingTerrain.Add(key, (Task.Run(() => BuildTerrainChunk(key.X, key.Z, pristine: true)), false));
            }
        }

        if (forestChanged)
            UpdateForest();

        void AttachTerrain((int X, int Z) key, Model3DGroup mesh)
        {
            visibleTerrain.Add(key, mesh);
            landscape.Children.Add(mesh);
            forestChanged = true;
        }
    }

    private void RetainTerrain((int X, int Z) key, Model3DGroup mesh)
    {
        retainedTerrain.Add((key, mesh));
        if (retainedTerrain.Count > RetainedChunkCount)
            retainedTerrain.RemoveAt(0);
    }

    private Model3DGroup BuildTerrainChunk(int chunkX, int chunkZ, bool pristine = false)
    {
        // Excavation faces use hard edges at the cut, and pristine ground shares its smooth corners.
        var model = new Shapes(shareVertices: pristine || !digsByChunk.ContainsKey((chunkX, chunkZ)));
        var startX = chunkX * ChunkSize;
        var startZ = chunkZ * ChunkSize;
        const double spacing = TerrainCell.Size;
        const int cells = (int)(ChunkSize / spacing);
        var grid = new Point3D[cells + 1, cells + 1];
        var flatTiles = new (string? Color, double Height)[cells, cells];
        Span<double> riverByColumn = stackalloc double[cells];
        Span<double> roadByRow = stackalloc double[cells];
        for (var ix = 0; ix <= cells; ix++)
        {
            var x = startX + ix * spacing;
            if (ix < cells)
            {
                riverByColumn[ix] = River(x);
                roadByRow[ix] = 2.6 + Math.Sin((startZ + ix * spacing) * 0.13) * 2;
            }
            for (var iz = 0; iz <= cells; iz++)
                grid[ix, iz] = GroundPoint(x, startZ + iz * spacing);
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
            var river = Math.Abs(z - riverByColumn[ix]);
            var road = Math.Abs(x - roadByRow[iz]);
            var warmMeadow = Math.Sin(x * 0.28 + z * 0.16) + Math.Cos(z * 0.32 - x * 0.20) > 0.42;
            var color = Lostshard.Protocol.TownLayout.Paving(x, z) ?? (river < 2.1 ? "#B1B084"
                : road < 0.86 && z < 16 ? "#D6BB94"
                : warmMeadow ? "#9CB375" : "#8DAB71");
            if (lighting is not null)
                color = ShadeTerrain(color, lighting[ix * cells + iz]);
            var cellX = terrainX + ix;
            var cellZ = terrainZ + iz;
            if (!pristine && dugColumns.ContainsKey((cellX, cellZ)))
            {
                DigSurface(model, a, c, b, color, cellX, cellZ);
                DigSurface(model, a, d, c, color, cellX, cellZ);
            }
            else if (a.Y == b.Y && a.Y == c.Y && a.Y == d.Y)
                flatTiles[ix, iz] = (color, a.Y);
            else
                model.Quad(a, d, c, b, color);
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
            model.Quad(grid[x, z], grid[x, far], grid[right, far], grid[right, z], color);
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

        for (var x = startX; x < startX + ChunkSize; x++)
        {
            var z = River(x);
            if (z < startZ || z >= startZ + ChunkSize)
                continue;

            var next = River(x + 1);
            var a = new Point3D(x, WorldTerrain.WaterLevel, z - WorldTerrain.RiverHalfWidth);
            var b = new Point3D(x + 1, WorldTerrain.WaterLevel, next - WorldTerrain.RiverHalfWidth);
            var c = new Point3D(x + 1, WorldTerrain.WaterLevel, next + WorldTerrain.RiverHalfWidth);
            var d = new Point3D(x, WorldTerrain.WaterLevel, z + WorldTerrain.RiverHalfWidth);
            model.Triangle(a, c, b, "#6AAEBC");
            model.Triangle(a, d, c, "#6AAEBC");
            var streak = (x & 3) * 0.39 - 0.58;
            var rippleHeight = WorldTerrain.WaterLevel + 0.003;
            var start = new Point3D(x + 0.11, rippleHeight, z + streak);
            var end = new Point3D(x + 0.78, rippleHeight, next + streak);
            model.Triangle(start, start + (end - start) * 0.53 + new Vector3D(0, 0, 0.032), end, "#83C3C7");
        }

        if (!pristine)
            DrawDigVoids(model, chunkX, chunkZ);
        var rocks = model.Build();
        var sites = BuildDistricts(chunkX, chunkZ);
        if (sites is null)
            return rocks;
        var district = new Model3DGroup();
        district.Children.Add(rocks);
        district.Children.Add(sites);
        district.Freeze();
        return district;
    }
}
