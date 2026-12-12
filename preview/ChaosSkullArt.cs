using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static Model3D DrawChaosSkull()
    {
        const int width = ChaosRelics.SkullHalfWidth;
        const int depth = ChaosRelics.SkullHalfDepth;
        const int rows = ChaosRelics.SkullRows;
        var volume = new SkullStone[width * 2 + 3, rows + 2, depth * 2 + 3];
        for (var y = 0; y < rows; y++)
        for (var x = -width; x <= width; x++)
        for (var z = -depth; z <= depth; z++)
            volume[x + width + 1, y + 1, z + depth + 1] = ChaosRelics.SkullMaterial(x, y, z);

        return DrawRoundedSkull(volume);
    }

    private static Model3D DrawRoundedSkull(SkullStone[,,] volume)
    {
        var width = volume.GetLength(0);
        var height = volume.GetLength(1);
        var depth = volume.GetLength(2);
        var vertices = new Point3D[width - 1, height - 1, depth - 1];
        var stone = new Shapes(shareVertices: true);
        var normals = new Dictionary<Point3D, Vector3D>();
        var origin = new Point3D(ChaosRelics.SkullX - (ChaosRelics.SkullHalfWidth + 1) * ChaosRelics.SkullCell,
            ChaosRelics.SkullBase - ChaosRelics.SkullCell / 2,
            ChaosRelics.SkullZ - (ChaosRelics.SkullHalfDepth + 1) * ChaosRelics.SkullCell);
        const double cell = ChaosRelics.SkullCell;

        // Find one surface point per cube from the solid-to-air crossings along its edges.
        // Use the same samples as the collision volume so the tunnel remains aligned.
        for (var x = 0; x < width - 1; x++)
        for (var y = 0; y < height - 1; y++)
        for (var z = 0; z < depth - 1; z++)
        {
            var sum = new Vector3D();
            var crossings = 0;
            for (var i = 0; i < 8; i++)
            {
                var a = Corner(i);
                var solid = volume[x + (int)a.X, y + (int)a.Y, z + (int)a.Z] != SkullStone.Air;
                for (var axis = 1; axis <= 4; axis <<= 1)
                {
                    if ((i & axis) != 0)
                        continue;
                    var b = Corner(i | axis);
                    if (solid == (volume[x + (int)b.X, y + (int)b.Y, z + (int)b.Z] != SkullStone.Air))
                        continue;
                    sum += a + (b - a) * (solid ? 0.46 : 0.54);
                    crossings++;
                }
            }
            if (crossings > 0)
                vertices[x, y, z] = origin + (new Vector3D(x, y, z) + sum / crossings) * cell;
        }

        for (var x = 1; x < width - 1; x++)
        for (var y = 1; y < height - 1; y++)
        for (var z = 1; z < depth - 1; z++)
        {
            var material = volume[x, y, z];
            // Process both ends of edges touching the padding. The solid samples are always interior.
            if (material != SkullStone.Air)
            {
                FaceX(x, y, z, material, volume[x + 1, y, z], positive: true);
                FaceY(x, y, z, material, volume[x, y + 1, z], positive: true);
                FaceZ(x, y, z, material, volume[x, y, z + 1], positive: true);
                FaceX(x - 1, y, z, material, volume[x - 1, y, z], positive: false);
                FaceY(x, y - 1, z, material, volume[x, y - 1, z], positive: false);
                FaceZ(x, y, z - 1, material, volume[x, y, z - 1], positive: false);
            }
        }

        return stone.Build(normalAt: point =>
        {
            var normal = normals[point];
            if (normal.LengthSquared < 0.000001)
                return new Vector3D(0, 1, 0);
            normal.Normalize();
            return normal;
        });

        void FaceX(int x, int y, int z, SkullStone material, SkullStone neighbor, bool positive)
        {
            if (neighbor == SkullStone.Air)
                Face(vertices[x, y - 1, z - 1], vertices[x, y, z - 1],
                    vertices[x, y, z], vertices[x, y - 1, z], material, positive);
        }

        void FaceY(int x, int y, int z, SkullStone material, SkullStone neighbor, bool positive)
        {
            if (neighbor == SkullStone.Air)
                Face(vertices[x - 1, y, z - 1], vertices[x - 1, y, z],
                    vertices[x, y, z], vertices[x, y, z - 1], material, positive);
        }

        void FaceZ(int x, int y, int z, SkullStone material, SkullStone neighbor, bool positive)
        {
            if (neighbor == SkullStone.Air)
                Face(vertices[x - 1, y - 1, z], vertices[x, y - 1, z],
                    vertices[x, y, z], vertices[x - 1, y, z], material, positive);
        }

        void Face(Point3D a, Point3D b, Point3D c, Point3D d, SkullStone material, bool positive)
        {
            if (!positive)
                (b, d) = (d, b);
            var color = material switch
            {
                SkullStone.Tooth => "#E8D8B7",
                SkullStone.Socket => "#554752",
                SkullStone.Seam => "#B09F91",
                _ => "#C8B9A2"
            };
            stone.Quad(a, b, c, d, color);
            var first = Vector3D.CrossProduct(b - a, c - a);
            var second = Vector3D.CrossProduct(c - a, d - a);
            Accumulate(a, first + second);
            Accumulate(b, first);
            Accumulate(c, first + second);
            Accumulate(d, second);
        }

        void Accumulate(Point3D point, Vector3D normal) => normals[point] = normals.GetValueOrDefault(point) + normal;

        static Vector3D Corner(int index) => new(index & 1, (index >> 1) & 1, (index >> 2) & 1);
    }
}
