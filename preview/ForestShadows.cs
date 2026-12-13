using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static readonly Material canopyShade = ForestShadeMaterial(55);
    private static readonly Material rootShade = ForestShadeMaterial(76);

    private static Model3DGroup BuildDetailedForest(Shapes shapes) =>
        shapes.Build(surfaceMaterial: ArchitectureMaterials.Forest,
            project: point => new Point(point.X * 0.71 + point.Z * 0.53, -point.Y * 0.67 + point.Z * 0.11));

    private Model3DGroup DrawForestShadows((int X, int Z) chunk)
    {
        var broad = new MeshGeometry3D();
        var contact = new MeshGeometry3D();
        foreach (var tree in ForestRules.InChunk(chunk))
        {
            var state = treeStates.GetValueOrDefault(tree.Id);
            var scale = state.IsBaseFelled ? 0.62 : 1;
            Stamp(contact, tree.X, tree.Z, tree.Size * 0.79 * scale, tree.Size * 0.70 * scale);
            if (!state.IsTopFelled)
                Stamp(broad, tree.X - tree.Size * 2.3, tree.Z - tree.Size * 2.3, tree.Size * 2.87, tree.Size * 2.45);
        }
        return new Model3DGroup
        {
            Children = { new GeometryModel3D(broad, canopyShade), new GeometryModel3D(contact, rootShade) }
        };

        void Stamp(MeshGeometry3D mesh, double centerX, double centerZ, double radiusX, double radiusZ)
        {
            var left = TerrainCell.Index(centerX - radiusX);
            var right = TerrainCell.Index(centerX + radiusX);
            var near = TerrainCell.Index(centerZ - radiusZ);
            var far = TerrainCell.Index(centerZ + radiusZ);
            for (var x = left; x <= right; x++)
            for (var z = near; z <= far; z++)
            {
                const double size = TerrainCell.Size;
                var midX = (x + 0.5) * size;
                var midZ = (z + 0.5) * size;
                var level = TerrainHeight(midX, midZ);
                if (dugColumns.ContainsKey((x, z)) || WorldTerrain.InRiver(midX, midZ) ||
                    ChaosStairs.CutsSurface(midX, midZ, level))
                    continue;
                var start = mesh.Positions.Count;
                Corner(x * size, z * size);
                Corner(x * size, (z + 1) * size);
                Corner((x + 1) * size, (z + 1) * size);
                Corner((x + 1) * size, z * size);
                mesh.TriangleIndices.Add(start);
                mesh.TriangleIndices.Add(start + 1);
                mesh.TriangleIndices.Add(start + 2);
                mesh.TriangleIndices.Add(start);
                mesh.TriangleIndices.Add(start + 2);
                mesh.TriangleIndices.Add(start + 3);
            }

            void Corner(double x, double z)
            {
                mesh.Positions.Add(new Point3D(x, TerrainHeight(x, z) + 0.017, z));
                mesh.TextureCoordinates.Add(new Point(0.5 + (x - centerX) / (2 * radiusX), 0.5 + (z - centerZ) / (2 * radiusZ)));
            }
        }
    }

    private static Material ForestShadeMaterial(byte opacity)
    {
        var color = Color.FromArgb(opacity, 30, 36, 32);
        var brush = new RadialGradientBrush(color, Color.FromArgb(0, 30, 36, 32));
        brush.GradientStops.Insert(1, new GradientStop(Color.FromArgb((byte)(opacity * 0.70), 30, 36, 32), 0.55));
        var material = new DiffuseMaterial(brush);
        material.Freeze();
        return material;
    }
}
