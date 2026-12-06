using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static readonly Material riverWater = RiverMaterial();
    private static readonly Material submergedWater = TerrainPalette.Material("#396B83");
    private readonly Border waterTint = new()
    {
        IsHitTestVisible = false, Background = Brush("#66386579"), Visibility = Visibility.Collapsed
    };

    private void PresentWaterTint(Point3D eye)
    {
        var visibility = playing && !NearChaosInterior && WorldTerrain.IsWaterAt(eye.X, eye.Y, eye.Z)
            ? Visibility.Visible : Visibility.Collapsed;
        if (waterTint.Visibility != visibility)
            waterTint.Visibility = visibility;
    }

    private static GeometryModel3D? DrawRiver(double startX, double startZ)
    {
        var mesh = new MeshGeometry3D();
        const double step = 0.75;
        for (var x = startX; x < startX + ChunkSize; x += step)
        {
            var center = River(x);
            if (center < startZ || center >= startZ + ChunkSize)
                continue;
            var nextX = x + step;
            var next = River(nextX);
            var a = Shore(x, center, -1);
            var b = Shore(x, center, 1);
            var c = Shore(nextX, next, -1);
            var d = Shore(nextX, next, 1);
            var index = mesh.Positions.Count;
            Vertex(x, a, 0);
            Vertex(nextX, c, 0);
            Vertex(nextX, d, 1);
            Vertex(x, b, 1);
            mesh.TriangleIndices.Add(index);
            mesh.TriangleIndices.Add(index + 2);
            mesh.TriangleIndices.Add(index + 1);
            mesh.TriangleIndices.Add(index);
            mesh.TriangleIndices.Add(index + 3);
            mesh.TriangleIndices.Add(index + 2);
        }
        if (mesh.Positions.Count == 0)
            return null;
        var model = new GeometryModel3D(mesh, riverWater) { BackMaterial = submergedWater };
        model.Freeze();
        return model;

        void Vertex(double x, double z, double lane)
        {
            mesh.Positions.Add(new Point3D(x, WorldTerrain.WaterLevel, z));
            mesh.TextureCoordinates.Add(new Point((x - startX) / ChunkSize, lane));
        }

        static double Shore(double x, double center, int side)
        {
            var near = 0.0;
            var far = WorldTerrain.RiverHalfWidth;
            for (var step = 0; step < 7; step++)
            {
                var width = (near + far) / 2;
                if (WorldTerrain.Height(x, center + side * width) < WorldTerrain.WaterLevel - 0.005)
                    near = width;
                else
                    far = width;
            }
            return center + side * near;
        }
    }

    private static Material RiverMaterial()
    {
        var surface = new DrawingGroup();
        using (var draw = surface.Open())
        {
            var colors = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            colors.GradientStops.Add(new GradientStop(Color.FromRgb(157, 208, 198), 0));
            colors.GradientStops.Add(new GradientStop(Color.FromRgb(94, 167, 177), 0.11));
            colors.GradientStops.Add(new GradientStop(Color.FromRgb(64, 122, 153), 0.46));
            colors.GradientStops.Add(new GradientStop(Color.FromRgb(85, 153, 163), 0.77));
            colors.GradientStops.Add(new GradientStop(Color.FromRgb(154, 200, 187), 1));
            draw.DrawRectangle(colors, null, new Rect(0, 0, 1, 1));

            var random = new Random(74);
            for (var i = 0; i < 79; i++)
            {
                var x = random.NextDouble() * 0.95;
                var y = 0.035 + random.NextDouble() * 0.93;
                var length = 0.017 + random.NextDouble() * 0.055;
                var line = new StreamGeometry();
                using (var path = line.Open())
                {
                    path.BeginFigure(new Point(x, y), false, false);
                    path.QuadraticBezierTo(new Point(x + length * 0.55, y - 0.015),
                        new Point(x + length, y + 0.005), true, true);
                }
                draw.DrawGeometry(null, new Pen(Brush(i % 5 == 0 ? "#72D5F0D8" : "#38B8E7DB"),
                    i % 5 == 0 ? 0.008 : 0.004), line);
            }
        }
        var brush = new DrawingBrush(surface) { Stretch = Stretch.Fill, Viewbox = new Rect(0, 0, 1, 1),
            ViewboxUnits = BrushMappingMode.Absolute };
        var material = new MaterialGroup
        {
            Children = { new DiffuseMaterial(brush), new SpecularMaterial(Brush("#3BB9E4D9"), 28) }
        };
        material.Freeze();
        return material;
    }
}
