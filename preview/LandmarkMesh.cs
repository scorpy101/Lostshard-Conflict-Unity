using System.Windows.Media.Media3D;
using System.Windows;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static Model3D DrawImportedLandmark(TownLandmark landmark, (int X, int Z)? chunk = null, bool distant = false)
    {
        var planes = new Dictionary<(int Face, int Plane, byte Material), HashSet<(int U, int V)>>();
        foreach (var voxel in landmark.Voxels)
        {
            if (voxel.Material == 45)
                continue;
            if (chunk is { } tile && !WithinChunk(
                landmark.CenterX + (voxel.X + 0.5) * landmark.CellWidth,
                landmark.CenterZ + (voxel.Z + 0.5) * landmark.CellDepth, tile.X, tile.Z))
                continue;
            for (var i = 0; i < landmarkFaces.Length; i++)
            {
                var (dx, dy, dz, _, _, _, _) = landmarkFaces[i];
                if (landmark.OccludesFace(voxel.X + dx, voxel.Y + dy, voxel.Z + dz, voxel.Material, i))
                    continue;
                var axis = i / 2;
                var plane = (axis == 0 ? voxel.X : axis == 1 ? voxel.Y : voxel.Z) + i % 2;
                var u = axis == 0 ? voxel.Y : voxel.X;
                var v = axis == 2 ? voxel.Y : voxel.Z;
                var material = distant ? DistantLandmarkMaterial(voxel.Material) : voxel.Material;
                var key = (i, plane, material);
                if (!planes.TryGetValue(key, out var tiles))
                    planes.Add(key, tiles = []);
                tiles.Add((u, v));
            }
        }

        var model = new Shapes();
        Shapes[] masonry = [new(), new(), new()];
        var glazing = new Shapes();
        var lamps = new Shapes();
        var hasGlazing = false;
        var hasLamps = false;
        foreach (var ((face, plane, material), tiles) in planes)
        {
            var (_, _, _, a, b, c, d) = landmarkFaces[face];
            var axis = face / 2;
            var window = material == 44 || material == 11 && axis != 1;
            var color = distant ? DistantLandmarkColor(material) : material switch
            {
                11 when !window => "#63848D",
                20 when landmark == TownLandmarks.OrderPerimeter => "#3163AA",
                _ => LandmarkColor(material)
            };
            var lamp = landmark == TownLandmarks.Order && material is >= 6 and <= 8;
            hasGlazing |= window;
            hasLamps |= lamp;
            var stone = material is >= 12 and <= 18 or 21 or 24 or 33 or 46;
            var destination = distant ? model : lamp ? lamps : window ? glazing : stone ? masonry[axis] : model;
            foreach (var (u, v) in tiles.OrderBy(tile => tile.V).ThenBy(tile => tile.U).ToArray())
            {
                if (!tiles.Contains((u, v)))
                    continue;
                var right = u + 1;
                while (tiles.Contains((right, v)))
                    right++;
                var top = v + 1;
                while (FullRow(tiles, u, right, top))
                    top++;

                for (var row = v; row < top; row++)
                for (var column = u; column < right; column++)
                    tiles.Remove((column, row));
                destination.Quad(Corner(a), Corner(b), Corner(c), Corner(d), color);

                Point3D Corner(int bits)
                {
                    var h = (bits & (axis == 0 ? 2 : 1)) == 0 ? u : right;
                    var k = (bits & (axis == 2 ? 2 : 4)) == 0 ? v : top;
                    var x = axis == 0 ? plane : h;
                    var y = axis == 1 ? plane : axis == 0 ? h : k;
                    var z = axis == 2 ? plane : k;
                    var curb = material == 46 && y == 25 ? 0.5 : 0;
                    return new Point3D(landmark.CenterX + x * landmark.CellWidth,
                        landmark.LayerY(y - curb), landmark.CenterZ + z * landmark.CellDepth);
                }
            }
        }
        var result = new Model3DGroup { Children = { model.Build() } };
        AddMasonry(0, point => new Point(point.Z / 3.6, -point.Y / 1.8));
        AddMasonry(1, point => new Point(point.X / 3.6, point.Z / 1.8));
        AddMasonry(2, point => new Point(point.X / 3.6, -point.Y / 1.8));
        if (!distant && hasLamps)
            result.Children.Add(lamps.Build(emissive: true));
        if (!distant && hasGlazing)
            result.Children.Add(glazing.Build());
        result.Freeze();
        return result;

        void AddMasonry(int axis, Func<Point3D, Point> projection)
        {
            var surface = masonry[axis].Build(surfaceMaterial: MasonryFinish.Material, project: projection);
            if (surface.Children.Count != 0)
                result.Children.Add(surface);
        }
    }

    private static byte DistantLandmarkMaterial(byte material) => material switch
    {
        9 or 10 or 36 or 37 or 40 => 9,
        19 or 32 or 38 or 42 => 19,
        20 or 34 => 20,
        1 or 2 or 3 or 4 or 11 or 44 => 14,
        46 => 46,
        _ => 16
    };

    private static string DistantLandmarkColor(byte material) => material switch
    {
        9 => "#9B746D",
        19 => "#78846F",
        20 => "#6785A4",
        14 => "#7B7F89",
        _ => "#BFB5A9"
    };

    private static bool FullRow(HashSet<(int U, int V)> tiles, int left, int right, int row)
    {
        for (var column = left; column < right; column++)
            if (!tiles.Contains((column, row)))
                return false;
        return true;
    }
}
