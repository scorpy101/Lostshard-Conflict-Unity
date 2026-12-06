using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly ModelVisual3D swimWake = new();
    private readonly ScaleTransform3D wakeScale = new();
    private readonly TranslateTransform3D wakeOffset = new();
    private static readonly Model3D wakeArt = MakeWake();

    private void DrawSwimWake()
    {
        if (!swimming)
        {
            swimWake.Content = null;
            return;
        }

        if (swimWake.Content is null)
        {
            swimWake.Content = wakeArt;
            swimWake.Transform = new Transform3DGroup { Children = { wakeScale, wakeOffset } };
        }

        var spread = 1.05 + Math.Sin(animationTime * 7) * 0.19;
        wakeScale.ScaleX = wakeScale.ScaleZ = spread;
        wakeOffset.OffsetX = position.X;
        wakeOffset.OffsetY = WorldTerrain.WaterLevel + 0.013;
        wakeOffset.OffsetZ = position.Z;
    }

    private static Model3D MakeWake()
    {
        var shapes = new Shapes();
        for (var ring = 0; ring < 2; ring++)
        for (var segment = 0; segment < 14; segment++)
        {
            if ((segment + ring * 2) % 5 == 0)
                continue;
            var angle = segment * Math.Tau / 14;
            var next = (segment + 1) * Math.Tau / 14;
            var inner = 0.45 + ring * 0.22;
            var outer = inner + 0.031;
            var a = WakePoint(inner, angle);
            var b = WakePoint(inner, next);
            var c = WakePoint(outer, next);
            var d = WakePoint(outer, angle);
            var color = ring == 0 ? "#C4E6D7" : "#97D2CE";
            shapes.Triangle(a, d, c, color);
            shapes.Triangle(a, c, b, color);
        }
        return shapes.Build();
    }

    private static Point3D WakePoint(double radius, double angle) =>
        new(Math.Sin(angle) * radius, 0, Math.Cos(angle) * radius);
}
