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
        var startX = chunkX * ChunkSize;
        var startZ = chunkZ * ChunkSize;
        var mesh = new Shapes(shareVertices: true);
        for (var x = 0d; x < ChunkSize; x += step)
        for (var z = 0d; z < ChunkSize; z += step)
        {
            var a = At(x, z);
            var b = At(x, z + step);
            var c = At(x + step, z + step);
            var d = At(x + step, z);
            var middle = At(x + step / 2, z + step / 2);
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
                    var next = sample == count ? to : At(from.X - startX + (to.X - from.X) * t,
                        from.Z - startZ + (to.Z - from.Z) * t);
                    mesh.Triangle(middle, previous, next, "#FFFFFF");
                    previous = next;
                }
            }
        }
        const int textureSize = 16;
        var pixels = new byte[textureSize * textureSize * 4];
        for (var row = 0; row < textureSize; row++)
        for (var column = 0; column < textureSize; column++)
        {
            var x = (column + 0.5) * ChunkSize / textureSize;
            var z = (row + 0.5) * ChunkSize / textureSize;
            var point = At(x, z);
            var eastWest = At(x + 1.5, z).Y - At(x - 1.5, z).Y;
            var northSouth = At(x, z + 1.5).Y - At(x, z - 1.5).Y;
            var slope = Math.Sqrt(eastWest * eastWest + northSouth * northSouth) / 3;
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
                const double span = 2;
                var x = point.X;
                var z = point.Z;
                var normal = new Vector3D(HeightAt(x - span, z) - HeightAt(x + span, z), span * 2,
                    HeightAt(x, z - span) - HeightAt(x, z + span));
                normal.Normalize();
                return normal;
            });

        Point3D At(double localX, double localZ)
        {
            var x = startX + localX;
            var z = startZ + localZ;
            return new Point3D(x, HeightAt(x, z), z);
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
