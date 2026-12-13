using System.Diagnostics;
using System.IO;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureTerrainStreaming(string directory)
    {
        VerifyHorizonBoundary();
        options = options with { ShortView = true };
        StartPlay(false);
        var original = position;
        var originalChunk = activeChunk!.Value;
        var originalMesh = visibleTerrain[originalChunk];
        var samples = new List<double>();
        var mostAttached = 0;

        position = GroundPoint(-121, -119);
        Pump();
        var abandoned = preparingTerrain.Values.Select(job => job.Lifetime.Token).ToArray();
        if (abandoned.Length == 0 || distantTerrain.Content is null)
            throw new InvalidOperationException("Cold travel did not queue terrain work and show the distant fallback.");

        position = GroundPoint(121, 121);
        Pump();
        if (abandoned.Any(token => !token.IsCancellationRequested))
            throw new InvalidOperationException("Leaving an area must cancel its queued terrain work.");

        var cold = Stopwatch.StartNew();
        WaitForTerrain();
        var coldTime = cold.Elapsed.TotalMilliseconds;
        var coldChunk = activeChunk!.Value;
        if (!visibleTerrain.ContainsKey(coldChunk) || !grounded ||
            Math.Abs(WalkingSurface(position.X, position.Z, position.Y + 0.15) - position.Y) > 0.04)
            throw new InvalidOperationException("The arriving player needs both a detailed chunk and reliable footing.");

        position = original;
        var warm = Stopwatch.StartNew();
        Pump();
        var warmTime = warm.Elapsed.TotalMilliseconds;
        if (!visibleTerrain.TryGetValue(originalChunk, out var returned) || !ReferenceEquals(originalMesh, returned))
            throw new InvalidOperationException("Returning to the meadow did not immediately reuse the cached center chunk.");
        WaitForTerrain();

        Directory.CreateDirectory(directory);
        var ordered = samples.Order().ToArray();
        File.WriteAllLines(Path.Combine(directory, "streaming.txt"),
        [
            FormattableString.Invariant($"Background terrain updates sampled: {ordered.Length}"),
            FormattableString.Invariant($"Update p95: {ordered[(int)Math.Ceiling(ordered.Length * 0.95) - 1]:F2} ms"),
            FormattableString.Invariant($"Worst update: {ordered[^1]:F2} ms"),
            FormattableString.Invariant($"Cold neighborhood ready: {coldTime:F2} ms"),
            FormattableString.Invariant($"Cached center return: {warmTime:F2} ms"),
            FormattableString.Invariant($"Most terrain chunks attached in one update: {mostAttached}")
        ]);

        void Pump()
        {
            var previouslyVisible = visibleTerrain.Keys.ToHashSet();
            var start = Stopwatch.GetTimestamp();
            UpdateLandscape(streaming: true);
            samples.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            var attached = visibleTerrain.Keys.Count(key => !previouslyVisible.Contains(key));
            mostAttached = Math.Max(mostAttached, attached);
            if (attached > TerrainAttachmentsPerUpdate)
                throw new InvalidOperationException("The renderer attached more terrain than the per-update budget allows.");
        }

        void WaitForTerrain()
        {
            var timeout = Stopwatch.StartNew();
            while (visibleTerrain.Count < wantedTerrain.Length)
            {
                if (timeout.Elapsed > TimeSpan.FromSeconds(15))
                    throw new InvalidOperationException("The streamed neighborhood did not finish loading.");
                Thread.Sleep(10);
                Pump();
            }
        }
    }

    private static void VerifyHorizonBoundary()
    {
        Compare(0, 0);
        Compare(5, 5);

        static void Compare(int chunkX, int chunkZ)
        {
            var seam = (chunkX + 1) * ChunkSize;
            var left = Edge(MakeDistantTerrain(chunkX, chunkZ, night: false), seam);
            var right = Edge(MakeDistantTerrain(chunkX + 1, chunkZ, night: false), seam);
            if (left.Length != ChunkSize / Lostshard.Protocol.TerrainCell.Size + 1 || !left.SequenceEqual(right))
                throw new InvalidOperationException("Distant terrain at a shared boundary disagrees on height or normals.");
        }

        static (Point3D Point, Vector3D Normal)[] Edge(Model3D model, int seam)
        {
            var mesh = (MeshGeometry3D)((GeometryModel3D)((Model3DGroup)model).Children[0]).Geometry;
            return mesh.Positions.Select((point, index) => (Point: point, Normal: mesh.Normals[index]))
                .Where(vertex => vertex.Point.X == seam).OrderBy(vertex => vertex.Point.Z).ToArray();
        }
    }
}
