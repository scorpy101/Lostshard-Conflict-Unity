using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private const int CrackStages = 4;
    private readonly ModelVisual3D breakVisual = new();
    private static readonly Lazy<Material[]> crackMaterials = new(() =>
        Enumerable.Range(1, CrackStages).Select(CrackMaterial).ToArray());
    private (Cell Cell, bool Dig, int Stage)? displayedCrack;
    private Model3D? crackModel;
    private long crackUntil;

    private void PresentBreakProgress(BuildAction action, WorldBlock block, BuildSnapshot reply)
    {
        if (action is not (BuildAction.Dig or BuildAction.Remove))
            return;
        if (reply.Notice != BuildNotice.Breaking || reply.BreakProgress == 0)
        {
            ClearBreakProgress();
            return;
        }

        var cell = new Cell(block.X, block.Y, block.Z);
        var stage = (reply.BreakProgress - 1) * CrackStages / 255;
        var key = (cell, action == BuildAction.Dig, stage);
        if (displayedCrack != key)
        {
            displayedCrack = key;
            crackModel = DrawCrackShell(cell, key.Item2, crackMaterials.Value[stage]);
        }
        crackUntil = Environment.TickCount64 + 900;
    }

    private void UpdateBreakVisual()
    {
        if (displayedCrack is not { } crack)
            return;
        if (Environment.TickCount64 >= crackUntil || inventoryOpen || commandOpen || settingsOpen || paused ||
            FindBuildTarget() is not { } target || target.Hit != crack.Cell || target.HitsBlock == crack.Dig)
        {
            breakVisual.Content = null;
            return;
        }
        breakVisual.Content = crackModel;
    }

    private void ClearBreakProgress()
    {
        displayedCrack = null;
        crackModel = null;
        breakVisual.Content = null;
    }

    private static Model3D DrawCrackShell(Cell cell, bool excavating, Material material)
    {
        const double lift = 0.004;
        var corner = cell.Corner;
        var low = corner.Y - lift;
        var top = corner.Y + BlockSize;
        var x = corner.X - lift;
        var z = corner.Z - lift;
        var farX = corner.X + BlockSize + lift;
        var farZ = corner.Z + BlockSize + lift;
        var a = new Point3D(x, low, z);
        var b = new Point3D(farX, low, z);
        var c = Surface(farX, z);
        var d = Surface(x, z);
        var e = new Point3D(x, low, farZ);
        var f = new Point3D(farX, low, farZ);
        var g = Surface(farX, farZ);
        var h = Surface(x, farZ);
        var mesh = new MeshGeometry3D();
        Add(b, a, d, c);
        Add(e, f, g, h);
        Add(a, e, h, d);
        Add(f, b, c, g);
        Add(d, h, g, c);
        Add(a, b, f, e);
        var cover = new GeometryModel3D(mesh, material);
        cover.Freeze();
        return cover;

        Point3D Surface(double px, double pz) => new(px,
            (excavating ? Math.Clamp(WorldTerrain.Height(px, pz), corner.Y, top) : top) + lift, pz);

        void Add(Point3D first, Point3D second, Point3D third, Point3D fourth)
        {
            var start = mesh.Positions.Count;
            foreach (var point in new[] { first, second, third, fourth })
                mesh.Positions.Add(point);
            foreach (var point in new Point[] { new(0, 1), new(1, 1), new(1, 0), new(0, 0) })
                mesh.TextureCoordinates.Add(point);
            foreach (var index in new[] { 0, 1, 2, 0, 2, 3 })
                mesh.TriangleIndices.Add(start + index);
        }
    }

    private static Material CrackMaterial(int stage)
    {
        var lines = new DrawingGroup();
        using (var draw = lines.Open())
        {
            draw.DrawRectangle(Brush("#01000000"), null, new Rect(0, 0, 1, 1));
            var ink = new Pen(Brush("#B02F261E"), 0.012 + stage * 0.003);
            var edge = new Pen(Brush("#87E9D4AC"), 0.008);
            Crack([new(0.49, 0.46), new(0.37, 0.37), new(0.34, 0.27), new(0.19, 0.13)]);
            Crack([new(0.49, 0.46), new(0.53, 0.61), new(0.65, 0.70)]);
            if (stage >= 2)
            {
                Crack([new(0.49, 0.46), new(0.62, 0.39), new(0.71, 0.24), new(0.88, 0.18)]);
                Crack([new(0.37, 0.37), new(0.24, 0.43), new(0.08, 0.41)]);
            }
            if (stage >= 3)
            {
                Crack([new(0.53, 0.61), new(0.39, 0.70), new(0.31, 0.91)]);
                Crack([new(0.65, 0.70), new(0.81, 0.73), new(0.94, 0.90)]);
            }
            if (stage >= 4)
            {
                Crack([new(0.62, 0.39), new(0.73, 0.51), new(0.96, 0.53)]);
                Crack([new(0.39, 0.70), new(0.22, 0.64), new(0.08, 0.76)]);
            }

            void Crack(ReadOnlySpan<Point> points)
            {
                var highlight = new Vector(0.007, 0.007);
                for (var i = 1; i < points.Length; i++)
                {
                    draw.DrawLine(edge, points[i - 1] + highlight, points[i] + highlight);
                    draw.DrawLine(ink, points[i - 1], points[i]);
                }
            }
        }
        var material = new DiffuseMaterial(new DrawingBrush(lines));
        material.Freeze();
        return material;
    }
}
