using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static Model3D TownServiceSign(string label, double x, double z, double aboveGround = 1.86, double turn = 0)
    {
        var y = GroundAt(x, z) + aboveGround;
        var board = new DrawingGroup();
        using (var drawing = board.Open())
        {
            drawing.DrawRoundedRectangle(Brush("#302923"), new Pen(Brush("#B4885C"), 3),
                new Rect(0, 0, 256, 58), 5, 5);
            var text = new FormattedText(label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
                25, Brush("#F9E6BE"), 1);
            drawing.DrawText(text, new Point((256 - text.Width) / 2, (58 - text.Height) / 2));
        }
        var ink = new DiffuseMaterial(new DrawingBrush(board));
        var mesh = new MeshGeometry3D
        {
            Positions = { new Point3D(x - 0.77, y, z), new Point3D(x + 0.77, y, z),
                new Point3D(x + 0.77, y + 0.35, z), new Point3D(x - 0.77, y + 0.35, z) },
            TextureCoordinates = { new Point(0, 1), new Point(1, 1), new Point(1, 0), new Point(0, 0) },
            TriangleIndices = { 0, 1, 2, 0, 2, 3 }
        };
        var back = new Blocks();
        back.Box(x - 0.78, y - 0.012, z - 0.06, 1.56, 0.374, 0.058, "#7F6048");
        var reverse = new MeshGeometry3D
        {
            Positions = { new Point3D(x + 0.77, y, z - 0.063), new Point3D(x - 0.77, y, z - 0.063),
                new Point3D(x - 0.77, y + 0.35, z - 0.063), new Point3D(x + 0.77, y + 0.35, z - 0.063) },
            TextureCoordinates = mesh.TextureCoordinates, TriangleIndices = mesh.TriangleIndices
        };
        var sign = new Model3DGroup
        {
            Children = { back.Build(), new GeometryModel3D(mesh, ink), new GeometryModel3D(reverse, ink) }
        };
        if (turn != 0)
            sign.Transform = new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), turn),
                new Point3D(x, y, z));
        sign.Freeze();
        return sign;
    }
}
