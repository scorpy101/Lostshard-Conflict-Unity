using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly ModelVisual3D distantTerrain = new();
    private const int DistantMeshCacheLimit = 240;
    private readonly Dictionary<(int X, int Z, bool Night), (Model3D Mesh, long Used)> distantMeshes = [];
    private long distantUse;
    private ((int X, int Z) Center, int Radius, bool Night)? distantView;

    private void PresentDistantTerrain((int X, int Z) center, bool underground, bool tilesChanged = false)
    {
        if (underground || !playing)
        {
            distantTerrain.Content = null;
            distantView = null;
            return;
        }
        var radius = options.ShortView ? 4 : 7;
        var night = Daylight.Brightness(skyPhase) < 0.32;
        var view = (center, radius, night);
        if (!tilesChanged && distantView == view)
            return;
        distantView = view;

        var shown = new Model3DGroup();
        var used = ++distantUse;
        for (var dx = -radius; dx <= radius; dx++)
        for (var dz = -radius; dz <= radius; dz++)
        {
            var distance = Math.Sqrt(dx * dx + dz * dz);
            if (distance > radius + 0.4)
                continue;
            var x = center.X + dx;
            var z = center.Z + dz;
            if (visibleTerrain.ContainsKey((x, z)))
                continue;

            var key = (x, z, night);
            var mesh = distantMeshes.TryGetValue(key, out var cached) ? cached.Mesh : MakeDistantTerrain(x, z, night);
            distantMeshes[key] = (mesh, used);
            shown.Children.Add(mesh);
            if (DistantOrderSector(x, z) is { } skyline)
                shown.Children.Add(skyline);
        }
        shown.Freeze();
        distantTerrain.Content = shown;
        if (distantMeshes.Count > DistantMeshCacheLimit)
            foreach (var key in distantMeshes.OrderBy(entry => entry.Value.Used)
                .Take(distantMeshes.Count - DistantMeshCacheLimit).Select(entry => entry.Key).ToArray())
                distantMeshes.Remove(key);
    }

    private static Model3D MakeDistantTerrain(int chunkX, int chunkZ, bool night)
    {
        const double step = 6;
        const double sampleSpan = 3;
        const int textureSize = (int)(ChunkSize / sampleSpan);
        var startX = chunkX * ChunkSize;
        var startZ = chunkZ * ChunkSize;
        // Align with world coordinates and include a halo for normals shared with the next chunk.
        var heights = new double[textureSize + 3, textureSize + 3];
        for (var x = 0; x < heights.GetLength(0); x++)
        for (var z = 0; z < heights.GetLength(1); z++)
            heights[x, z] = HeightAt(startX + (x - 1) * sampleSpan, startZ + (z - 1) * sampleSpan);
        var mesh = new Shapes(shareVertices: true);
        for (var x = 0d; x < ChunkSize; x += step)
        for (var z = 0d; z < ChunkSize; z += step)
        {
            var a = CoarsePoint(x, z);
            var b = CoarsePoint(x, z + step);
            var c = CoarsePoint(x + step, z + step);
            var d = CoarsePoint(x + step, z);
            var middle = CoarsePoint(x + step / 2, z + step / 2);
            // Match every detailed terrain vertex where a coarse cell borders another chunk.
            Side(a, b, x == 0);
            Side(b, c, z + step == ChunkSize);
            Side(c, d, x + step == ChunkSize);
            Side(d, a, z == 0);

            void Side(Point3D from, Point3D to, bool boundary)
            {
                var count = boundary ? (int)(step / TerrainCell.Size) : 1;
                var previous = from;
                for (var sample = 1; sample <= count; sample++)
                {
                    var t = (double)sample / count;
                    var x = from.X + (to.X - from.X) * t;
                    var z = from.Z + (to.Z - from.Z) * t;
                    var next = sample == count ? to : new Point3D(x, HeightAt(x, z), z);
                    mesh.Triangle(middle, previous, next, "#FFFFFF");
                    previous = next;
                }
            }
        }
        var pixels = new byte[textureSize * textureSize * 4];
        for (var row = 0; row < textureSize; row++)
        for (var column = 0; column < textureSize; column++)
        {
            var x = (column + 0.5) * sampleSpan;
            var z = (row + 0.5) * sampleSpan;
            var point = new Point3D(startX + x, Sample(x, z), startZ + z);
            var eastWest = Sample(x + sampleSpan / 2, z) - Sample(x - sampleSpan / 2, z);
            var northSouth = Sample(x, z + sampleSpan / 2) - Sample(x, z - sampleSpan / 2);
            var slope = Math.Sqrt(eastWest * eastWest + northSouth * northSouth) / sampleSpan;
            var tint = HorizonTint(point, slope, night);
            var pixel = (row * textureSize + column) * 4;
            pixels[pixel] = tint.B;
            pixels[pixel + 1] = tint.G;
            pixels[pixel + 2] = tint.R;
            pixels[pixel + 3] = 255;
        }
        var texture = BitmapSource.Create(textureSize, textureSize, 96, 96, PixelFormats.Bgra32, null,
            pixels, textureSize * 4);
        var material = new DiffuseMaterial(new ImageBrush(texture));
        material.Freeze();
        return mesh.Build(surfaceMaterial: _ => material,
            project: point => new Point((point.X - startX) / ChunkSize, (point.Z - startZ) / ChunkSize),
            normalAt: point =>
            {
                var x = point.X - startX;
                var z = point.Z - startZ;
                var normal = new Vector3D(Sample(x - sampleSpan, z) - Sample(x + sampleSpan, z), sampleSpan * 2,
                    Sample(x, z - sampleSpan) - Sample(x, z + sampleSpan));
                normal.Normalize();
                return normal;
            });

        Point3D CoarsePoint(double x, double z) => new(startX + x, Sample(x, z), startZ + z);

        double Sample(double x, double z)
        {
            var u = x / sampleSpan + 1;
            var v = z / sampleSpan + 1;
            var ix = Math.Min((int)u, textureSize + 1);
            var iz = Math.Min((int)v, textureSize + 1);
            var across = u - ix;
            var along = v - iz;
            var near = heights[ix, iz] * (1 - across) + heights[ix + 1, iz] * across;
            var far = heights[ix, iz + 1] * (1 - across) + heights[ix + 1, iz + 1] * across;
            return near * (1 - along) + far * along;
        }
    }

    private static double HeightAt(double x, double z) => Math.Max(Math.Abs(x), Math.Abs(z)) <= WorldEdge
        ? TerrainHeight(x, z) : BeyondBorder(x, z);

    private static double BeyondBorder(double x, double z)
    {
        var distance = Math.Max(Math.Abs(x), Math.Abs(z)) - WorldEdge;
        var edgeHeight = TerrainHeight(Math.Clamp(x, -WorldEdge, WorldEdge), Math.Clamp(z, -WorldEdge, WorldEdge));
        var ridge = 0.5 + 0.5 * Math.Sin(x * 0.046 + z * 0.069 + Math.Sin(z * 0.041) * 1.4);
        var crags = 0.5 + 0.5 * Math.Cos(x * 0.132 - z * 0.115);
        var rise = Math.Clamp(distance / 54, 0, 1);
        return edgeHeight * (1 - rise * 0.62) + rise * (9 + 40 * ridge * ridge + 8 * crags * ridge);
    }

    private static Color HorizonTint(Point3D point, double slope, bool night)
    {
        var cool = Math.Clamp((-point.Z - 24) / 68, 0, 1);
        var stone = Math.Clamp(Math.Max((slope - 0.25) * 1.65, (point.Y - 11) / 25), 0, 1);
        var meadow = Blend(Color.FromRgb(110, 126, 71), Color.FromRgb(79, 100, 94), cool);
        var baseTint = night ? Color.FromRgb(83, 94, 121) : Blend(meadow, Color.FromRgb(116, 115, 120), stone);
        var variation = 0.06 + Math.Sin(point.X * 0.062 + point.Z * 0.047) * 0.05;
        var air = night ? Color.FromRgb(98, 108, 145) :
            Blend(Color.FromRgb(196, 178, 171), Color.FromRgb(151, 162, 188), cool);
        var depth = Math.Clamp((Math.Max(Math.Abs(point.X), Math.Abs(point.Z)) - 28) / 164, 0, 1);
        return Blend(baseTint, air, Math.Min(0.91, 0.20 + depth * 0.55 + variation + stone * 0.10));
    }
}
