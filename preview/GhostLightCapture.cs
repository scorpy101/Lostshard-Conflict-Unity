using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static readonly Guid speciesLightVisitor = new("1d2c761e-8cdc-4a06-877f-e4080c034a92");

    private void CaptureSpeciesLightFrame(int frame, AdventurerSpecies chosen)
    {
        if (frame == 0)
        {
            species = chosen;
            StartPlay(false);
            thirdPerson = true;
            position = GroundPoint(0.4, 4.5);
            yaw = Math.PI;
            RenderOptions.SetEdgeMode(viewport, EdgeMode.Unspecified);
            var visitor = GroundPoint(1.65, 4.85);
            SetRemotePlayers([new PlayerPose(speciesLightVisitor, (float)visitor.X, (float)visitor.Y, (float)visitor.Z,
                3.1f, 0, SpeciesOutfit(species))]);
            Func<Model3D, bool> verify = chosen == AdventurerSpecies.Ghost ? HasSpectralMaterial : HasFlameTongues;
            if (playerRig is null || !verify(playerRig.Model) ||
                remoteCharacters[speciesLightVisitor].Visual.Content is not { } other || !verify(other))
                throw new InvalidOperationException($"Both player views need the {chosen} visual effects.");
        }
        if (frame == 40)
        {
            skyPhase = 192;
            nextLightUpdate = 0;
        }
        animationTime += 0.075;
        AnimateRemotePlayers(0.075);
        ViewPlayer();
        var focus = position + new Vector3D(0.58, 0.83, 0.18);
        var eye = focus + new Vector3D(1.0 + 0.018 * (frame % 40), 1.08, -3.90);
        SetCamera(eye, focus - eye, 54);
        aimMarker.Visibility = hotbar.Visibility = Visibility.Collapsed;
    }

    private static bool HasFlameTongues(Model3D model) => model is Model3DGroup group
        ? group.Children.Any(HasFlameTongues)
        : model is GeometryModel3D { Material: EmissiveMaterial { Brush: LinearGradientBrush gradient } } &&
          gradient.GradientStops.Any(stop => stop.Color.A == 0) &&
          gradient.GradientStops.Any(stop => stop.Color.A is > 110 and < 255);

    private static bool HasSpectralMaterial(Model3D model)
    {
        if (model is Model3DGroup group)
            return group.Children.Any(HasSpectralMaterial);
        if (model is not GeometryModel3D { Material: MaterialGroup material } ||
            !material.Children.OfType<EmissiveMaterial>().Any() ||
            material.Children.OfType<DiffuseMaterial>().FirstOrDefault()?.Brush is not ImageBrush { ImageSource: BitmapSource bitmap })
            return false;
        var stride = bitmap.PixelWidth * 4;
        var pixels = new byte[stride * bitmap.PixelHeight];
        bitmap.CopyPixels(pixels, stride, 0);
        var translucent = false;
        var opaque = false;
        for (var texel = 3; texel < pixels.Length; texel += 4)
        {
            translucent |= pixels[texel] is > 45 and < 125;
            opaque |= pixels[texel] > 220;
            if (opaque && translucent)
                return true;
        }
        return false;
    }
}
