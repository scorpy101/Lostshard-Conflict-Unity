using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private bool hasSpellLight;
    private readonly ModelVisual3D spellLight = new();
    private readonly PointLight auraLight = new(Color.FromRgb(245, 183, 103), new Point3D())
    {
        Range = 7, ConstantAttenuation = 0.65, LinearAttenuation = 0.26, QuadraticAttenuation = 0.025
    };
    private readonly ModelVisual3D spiritLight = new();
    private static readonly Model3D spiritLightModel = SpiritLightModel();

    private void DrawSpellLight()
    {
        if (!hasSpellLight)
        {
            spellLight.Content = null;
            if (spellLight.Children.Count != 0)
                spellLight.Children.Clear();
            return;
        }

        if (spellLight.Content is null)
        {
            spellLight.Content = auraLight;
            spellLight.Children.Add(spiritLight);
        }
        auraLight.Position = position + new Vector3D(0, 1.19, 0);
        var offset = SpiritLightOffset(animationTime);
        spiritLight.Content = spiritLightModel;
        spiritLight.Transform = Located(position + (Vector3D)offset, animationTime * 120);
    }

    private static Point3D SpiritLightOffset(double time) =>
        new(Math.Cos(time * 3.2) * 0.75, 1.30 + Math.Sin(time * 5.0) * 0.15, Math.Sin(time * 3.2) * 0.75);

    private static Model3D SpiritLightModel()
    {
        var model = new Shapes();
        model.Form(0, 0, 0, 0.10, 0.24, 0.10, "#FFE1A2", 6);
        model.Form(-0.13, 0.06, -0.05, 0.043, 0.10, 0.043, "#FFBE79", 5);
        return model.Build();
    }
}
