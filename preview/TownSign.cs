using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static Model3D TownServiceSign(string label, double x, double z, double aboveGround = 1.86,
        double turn = 0, double depth = 0.063)
    {
        var y = GroundAt(x, z) + aboveGround;
        var ink = SignInk(label);
        var reverseLabel = label.StartsWith('‹') ? label[1..].TrimStart() + "  ›"
            : label.EndsWith('›') ? "‹  " + label[..^1].TrimEnd() : label;
        var mesh = new MeshGeometry3D
        {
            Positions = { new Point3D(x - 0.77, y, z), new Point3D(x + 0.77, y, z),
                new Point3D(x + 0.77, y + 0.35, z), new Point3D(x - 0.77, y + 0.35, z) },
            TextureCoordinates = { new Point(0, 1), new Point(1, 1), new Point(1, 0), new Point(0, 0) },
            TriangleIndices = { 0, 1, 2, 0, 2, 3 }
        };
        var back = new Blocks();
        back.Box(x - 0.78, y - 0.012, z - depth + 0.003, 1.56, 0.374, depth - 0.005, "#7F6048");
        var reverse = new MeshGeometry3D
        {
            Positions = { new Point3D(x + 0.77, y, z - depth), new Point3D(x - 0.77, y, z - depth),
                new Point3D(x - 0.77, y + 0.35, z - depth), new Point3D(x + 0.77, y + 0.35, z - depth) },
            TextureCoordinates = mesh.TextureCoordinates, TriangleIndices = mesh.TriangleIndices
        };
        var sign = new Model3DGroup
        {
            Children = { back.Build(), new GeometryModel3D(mesh, ink),
                new GeometryModel3D(reverse, reverseLabel == label ? ink : SignInk(reverseLabel)) }
        };
        if (turn != 0)
            sign.Transform = new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), turn),
                new Point3D(x, y, z));
        sign.Freeze();
        return sign;

        static DiffuseMaterial SignInk(string caption)
        {
            var board = new DrawingGroup();
            using (var drawing = board.Open())
            {
                drawing.DrawRoundedRectangle(Brush("#302923"), new Pen(Brush("#B4885C"), 3),
                    new Rect(0, 0, 256, 58), 5, 5);
                var text = new FormattedText(caption, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    GameLettering.Bold, 31, Brush("#F9E6BE"), 1);
                if (text.Width > 236)
                    text.SetFontSize(31 * 236 / text.Width);
                drawing.DrawText(text, new Point((256 - text.Width) / 2, (58 - text.Height) / 2));
            }
            return new DiffuseMaterial(new DrawingBrush(board));
        }
    }
}
