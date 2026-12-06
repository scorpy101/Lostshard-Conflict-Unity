using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly List<Point3D> campfireCenters = [];
    private readonly ModelVisual3D campfireEmbers = new();
    private readonly TranslateTransform3D emberTranslation = new();
    private static readonly Model3D emberMesh = CampfireEmbers();

    private bool AimCampfire() => campfireCenters.Count != 0 &&
        FindBuildTarget() is { HitsBlock: true } target && placed.GetValueOrDefault(target.Hit) == CampfireBlock.Material;

    private void AnimateCampfire()
    {
        var closest = default(Point3D);
        var reach = 15.0 * 15;
        foreach (var fire in campfireCenters)
        {
            var distance = (fire - position).LengthSquared;
            if (distance < reach)
            {
                reach = distance;
                closest = fire;
            }
        }
        if (closest == default)
        {
            campfireEmbers.Content = null;
            return;
        }
        campfireEmbers.Content = emberMesh;
        campfireEmbers.Transform = emberTranslation;
        emberTranslation.OffsetX = closest.X + 0.055 * Math.Sin(animationTime * 4);
        emberTranslation.OffsetY = closest.Y + animationTime * 0.93 % 0.74;
        emberTranslation.OffsetZ = closest.Z + 0.056 * Math.Cos(animationTime * 3);
    }

    private static Model3D CampfireEmbers()
    {
        var forms = new Shapes();
        forms.Form(0.06, 0.52, 0, 0.024, 0.054, 0.025, "#FFD089", 4);
        forms.Form(-0.085, 0.42, -0.064, 0.024, 0.052, 0.024, "#EDA86B", 4);
        forms.Form(0.065, 0.31, 0.072, 0.025, 0.048, 0.024, "#F39361", 4);
        return forms.Build();
    }

    private static Model3D CampfireModel(double width)
    {
        var earth = new Blocks();
        var leaves = new Shapes();
        var scale = width / WorldBlock.CellSize;
        for (var side = 0; side < 7; side++)
        {
            var angle = side * Math.Tau / 7;
            leaves.Form(Math.Cos(angle) * 0.25 * scale, 0.022 * scale, Math.Sin(angle) * 0.24 * scale,
                0.11 * scale, 0.13 * scale, 0.10 * scale, side % 2 == 0 ? "#8C8075" : "#6C6465", 6);
        }
        earth.Box(-0.25 * scale, 0.07 * scale, -0.071 * scale, 0.50 * scale, 0.11 * scale, 0.14 * scale, "#754B3C");
        earth.Box(-0.072 * scale, 0.11 * scale, -0.25 * scale, 0.145 * scale, 0.11 * scale, 0.50 * scale, "#9D634B");
        leaves.Form(0, 0.13 * scale, 0, 0.17 * scale, 0.49 * scale, 0.171 * scale, "#E68A4B", 7);
        leaves.Form(0.068 * scale, 0.19 * scale, 0, 0.114 * scale, 0.36 * scale, 0.116 * scale, "#FFD184", 6);
        var model = new Model3DGroup { Children = { earth.Build(), leaves.Build() } };
        model.Freeze();
        return model;
    }
}
