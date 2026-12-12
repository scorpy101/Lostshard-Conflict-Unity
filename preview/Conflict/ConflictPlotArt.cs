using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal static class ConflictPlotArt
{
    private static readonly Lazy<Model3DGroup>[] models = Enum.GetValues<ConflictPiece>()
        .Select(piece => new Lazy<Model3DGroup>(() => Piece(piece))).ToArray();

    internal static Model3DGroup Draw(ConflictPlot plot)
    {
        var group = new Model3DGroup();
        foreach (var placement in plot.Pieces.OrderBy(piece => piece.Piece == ConflictPiece.Window))
        {
            var center = plot.Center(placement.Cell);
            group.Children.Add(new Model3DGroup
            {
                Transform = new Transform3DGroup
                {
                    Children =
                    {
                        new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), placement.QuarterTurn * 90)),
                        new TranslateTransform3D(center.X, center.Y, center.Z)
                    }
                },
                Children = { models[(int)placement.Piece].Value }
            });
        }
        group.Freeze();
        return group;
    }

    internal static Model3DGroup Mark(Point3D center, double radius, string color)
    {
        var frame = new Blocks();
        var x = center.X - radius;
        var z = center.Z - radius;
        var width = radius * 2;
        const double line = 0.036;
        frame.Box(x, center.Y + 0.025, z, width, line, line, color);
        frame.Box(x, center.Y + 0.025, z + width - line, width, line, line, color);
        frame.Box(x, center.Y + 0.025, z, line, line, width, color);
        frame.Box(x + width - line, center.Y + 0.025, z, line, line, width, color);
        return frame.Build();
    }

    private static Model3DGroup Piece(ConflictPiece piece)
    {
        var solid = new Blocks();
        var shape = new Shapes(15);
        var glow = new Shapes(12);
        var glass = new Shapes();
        const double half = ConflictPlot.Unit / 2;
        const string dark = "#765238";
        const string wood = "#A77951";
        const string stone = "#BDAC94";
        switch (piece)
        {
            case ConflictPiece.Stone:
                solid.Box(-half, 0, -half, 2 * half, ConflictPlot.Unit, 2 * half, "#A69882");
                for (var row = 0; row < 4; row++)
                for (var brick = 0; brick < 3; brick++)
                {
                    var offset = -half + brick * 0.4 + 0.014;
                    var color = (brick + row) % 3 == 0 ? "#A99B86" : stone;
                    solid.Box(offset, row * 0.30 + 0.01, -half - 0.017, 0.37, 0.274, 0.031, color);
                    solid.Box(-half - 0.016, row * 0.30 + 0.01, offset, 0.030, 0.274, 0.37, color);
                }
                break;
            case ConflictPiece.Timber:
                for (var i = 0; i < 6; i++)
                    solid.Box(-half + i * 0.20, 0, -0.13, 0.185, ConflictPlot.Unit, 0.26, i % 3 == 0 ? wood : "#B39877");
                solid.Box(-half, 0.08, -0.155, 2 * half, 0.12, 0.31, dark);
                solid.Box(-half, 1.00, -0.155, 2 * half, 0.12, 0.31, dark);
                solidsAtEdges();
                break;
            case ConflictPiece.Window:
                solidsAtEdges();
                solid.Box(-half, 0, -0.15, 2 * half, 0.21, 0.30, wood);
                solid.Box(-half, 1.01, -0.15, 2 * half, 0.19, 0.30, wood);
                solid.Box(-0.036, 0.18, -0.15, 0.072, 0.87, 0.30, dark);
                solid.Box(-0.5, 0.55, -0.15, 1, 0.064, 0.30, dark);
                var pane = new[] { new Point3D(-0.51, 0.20, 0), new Point3D(-0.51, 1.04, 0),
                    new Point3D(0.51, 1.04, 0), new Point3D(0.51, 0.20, 0) };
                glass.Quad(pane[0], pane[1], pane[2], pane[3], "#6EA8D5D7");
                glass.Quad(pane[3], pane[2], pane[1], pane[0], "#6EA8D5D7");
                break;
            case ConflictPiece.Arch:
                for (var side = -1; side <= 1; side += 2)
                    for (var row = 0; row < 5; row++)
                        solid.Box(side * 0.52 - 0.093, row * 0.30, -0.18, 0.185, 0.289, 0.36, row % 2 == 0 ? stone : "#AC9B84");
                for (var segment = 0; segment < 10; segment++)
                {
                    var a = (segment + 0.045) * Math.PI / 10;
                    var b = (segment + 0.955) * Math.PI / 10;
                    var color = segment % 2 == 0 ? stone : "#AC9B84";
                    shape.Quad(Arc(a, 0.431, -0.18), Arc(a, 0.611, -0.18), Arc(b, 0.611, -0.18), Arc(b, 0.431, -0.18), color);
                    shape.Quad(Arc(b, 0.431, 0.18), Arc(b, 0.611, 0.18), Arc(a, 0.611, 0.18), Arc(a, 0.431, 0.18), color);
                    shape.Quad(Arc(b, 0.611, -0.18), Arc(a, 0.611, -0.18), Arc(a, 0.611, 0.18), Arc(b, 0.611, 0.18), color);
                }
                break;
            case ConflictPiece.Roof:
                for (var i = 0; i < 6; i++)
                {
                    var x = -half + i * 0.20;
                    var end = x + 0.192;
                    var y = 0.04 + (x + half) * 0.47;
                    var next = 0.04 + (end + half) * 0.47;
                    var color = i % 2 == 0 ? "#945944" : "#A86850";
                    var a = new Point3D(x, y, -half - 0.05);
                    var b = new Point3D(x, y, half + 0.05);
                    var c = new Point3D(end, next, half + 0.05);
                    var d = new Point3D(end, next, -half - 0.05);
                    shape.Quad(a, b, c, d, color);
                    shape.Quad(d, c, b, a, "#71513D");
                    shape.Quad(a, d, d - new Vector3D(0, 0.05, 0), a - new Vector3D(0, 0.05, 0), "#89614A");
                    solid.Box(x - 0.01, y + 0.01, -half - 0.05, 0.046, 0.043, 2 * half + 0.10, "#AE7158");
                }
                break;
            case ConflictPiece.Ridge:
                shape.Roof(-half - 0.04, half + 0.04, -half - 0.025, half + 0.025,
                    0.58, 0.78, "#945944", "#A86850", wood);
                for (var i = -2; i <= 2; i++)
                {
                    var x = i * 0.19;
                    var height = 0.78 - Math.Abs(x) / 0.64 * 0.20;
                    solid.Box(x - 0.019, height + 0.005, -half - 0.025, 0.038, 0.028, 2 * half + 0.05, "#AF7158");
                }
                break;
            case ConflictPiece.Lamp:
                solid.Box(-0.15, 0, -0.15, 0.30, 0.08, 0.30, "#A79579");
                solid.Box(-0.135, 0.36, -0.135, 0.27, 0.065, 0.27, dark);
                glow.Rounded(0, 0.07, 0, 0.105, 0.29, 0.105, "#F4B66A", 10);
                break;
        }
        var result = new Model3DGroup
        {
            Children =
            {
                solid.Build(color => ConflictMaterials.Surface(color, color is dark or wood)), shape.Build(),
                glow.Build(emissive: true), glass.Build()
            }
        };
        result.Freeze();
        return result;

        void solidsAtEdges()
        {
            solid.Box(-half, 0, -0.145, 0.11, ConflictPlot.Unit, 0.29, dark);
            solid.Box(half - 0.11, 0, -0.145, 0.11, ConflictPlot.Unit, 0.29, dark);
        }
        static Point3D Arc(double angle, double radius, double z) =>
            new(Math.Cos(angle) * radius, 1.40 + Math.Sin(angle) * radius, z);
    }
}
