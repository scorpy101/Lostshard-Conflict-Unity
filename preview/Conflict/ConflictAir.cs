using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed class ConflictAir
{
    private readonly ConflictWorld world;
    private readonly List<(ModelVisual3D Visual, TranslateTransform3D Move, ScaleTransform3D Scale)> insects = [];
    private readonly Model3DGroup duskModel;
    private readonly Model3DGroup nightModel;
    private readonly Model3DGroup ruinModel;
    internal ModelVisual3D Visual { get; } = new();

    internal ConflictAir(ConflictWorld world)
    {
        this.world = world;
        duskModel = Glow("#90695C", "#E3B969");
        nightModel = Glow("#736535", "#E1D98B");
        ruinModel = Glow("#59578F", "#BCACE9");
        for (var i = 0; i < 25; i++)
        {
            var move = new TranslateTransform3D();
            var size = new ScaleTransform3D();
            var visual = new ModelVisual3D { Transform = new Transform3DGroup { Children = { size, move } } };
            insects.Add((visual, move, size));
            Visual.Children.Add(visual);
        }
    }

    internal void Animate(double time, double x, double z, bool night)
    {
        var hamlet = world.Sites[1];
        var ruin = world.Sites[2];
        for (var i = 0; i < insects.Count; i++)
        {
            var (visual, move, size) = insects[i];
            var inRuins = i >= 16;
            var anchor = inRuins ? ruin : hamlet;
            var near = anchor.Distance(x, z) < 27 && (night || i % 3 == 0 || inRuins);
            var model = inRuins ? ruinModel : night ? nightModel : duskModel;
            if (!near)
            {
                if (visual.Content is not null)
                    visual.Content = null;
                continue;
            }
            if (!ReferenceEquals(visual.Content, model))
                visual.Content = model;
            var phase = time * (0.43 + i % 6 * 0.11) + i * 2.140;
            var radius = 2.6 + (i % 5) * 1.05;
            move.OffsetX = anchor.X + Math.Sin(phase) * radius + Math.Sin(i * 7.1) * 2.1;
            move.OffsetZ = anchor.Z + Math.Cos(phase * 0.71) * radius - (inRuins ? 1.7 : 5.5);
            var floor = world.Height(move.OffsetX, move.OffsetZ);
            move.OffsetY = floor + 0.76 + (i % 4) * 0.39 + Math.Sin(phase * 2.42) * 0.32;
            var pulse = 0.40 + 0.60 * Math.Pow(Math.Max(0, Math.Cos(time * 2.6 + i)), 2.5);
            size.ScaleX = size.ScaleY = size.ScaleZ = pulse;
        }
    }

    internal static Model3DGroup ContactShadow()
    {
        var mesh = new MeshGeometry3D
        {
            Positions = [new(-0.63, 0, -0.47), new(-0.63, 0, 0.47), new(0.63, 0, 0.47), new(0.63, 0, -0.47)],
            TextureCoordinates = [new Point(0, 0), new Point(0, 1), new Point(1, 1), new Point(1, 0)],
            TriangleIndices = [0, 1, 2, 0, 2, 3]
        };
        var tint = new RadialGradientBrush(Color.FromArgb(125, 28, 28, 36), Colors.Transparent);
        var model = new Model3DGroup { Children = { new GeometryModel3D(mesh, new DiffuseMaterial(tint)) } };
        model.Freeze();
        return model;
    }

    private static Model3DGroup Glow(string rim, string core)
    {
        var dust = new Shapes(7);
        dust.Ellipsoid(0, 0, 0, 0.075, 0.064, 0.066, "#45" + rim[1..], 7);
        dust.Ellipsoid(0, 0, 0, 0.025, 0.029, 0.025, core, 7);
        return dust.Build(emissive: true);
    }
}
