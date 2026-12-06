using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static readonly Model3D screechRing = BuildScreechRing();
    private readonly ModelVisual3D screechPulse = new();
    private double screechStart;
    private bool hasScreech;

    private void SetScreech(bool active)
    {
        if (active && !hasScreech)
            screechStart = animationTime;
        hasScreech = active;
        if (!active)
            screechPulse.Content = null;
    }

    private void DrawScreechPulse() => AnimateScreechPulse(screechPulse, hasScreech, animationTime - screechStart, position);

    private static void AnimateScreechPulse(ModelVisual3D visual, bool active, double elapsed, Point3D origin)
    {
        if (!active)
        {
            visual.Content = null;
            return;
        }

        var phase = elapsed % 1.2 / 1.2;
        var radius = 0.85 + phase * 5.1;
        visual.Content = screechRing;
        visual.Transform = new Transform3DGroup
        {
            Children =
            {
                new ScaleTransform3D(radius, 1 - phase * 0.68, radius),
                new TranslateTransform3D(origin.X, origin.Y + 0.42, origin.Z)
            }
        };
    }

    private static Model3D BuildScreechRing()
    {
        var model = new Shapes();
        for (var i = 0; i < 24; i++)
        {
            var angle = i * Math.Tau / 24;
            model.Form(Math.Cos(angle), 0.035 * (i % 3), Math.Sin(angle), 0.042, 0.16, 0.042,
                i % 3 == 0 ? "#ADFAE4" : "#5DBBCB", 5);
        }
        return model.Build(emissive: true);
    }
}
