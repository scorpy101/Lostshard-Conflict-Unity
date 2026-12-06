using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureCharacterTourFrame(int frame)
    {
        var shot = frame / 20;
        var take = frame % 20;
        if (frame == 0)
        {
            StartPlay(false);
            thirdPerson = true;
            RenderOptions.SetEdgeMode(viewport, EdgeMode.Unspecified);
        }
        if (take == 0)
        {
            species = (AdventurerSpecies)shot;
            if (CharacterAsset.For(species, animate: true) is null)
                throw new InvalidOperationException($"Could not load the gameplay mesh for {species}.");
            playerRig = Character(species);
            position = GroundPoint(2.45, 9.95);
            yaw = Math.PI;
            grounded = true;
            verticalSpeed = 0;
            stridePhase = gait = 0;
        }

        if (take is >= 3 and <= 14)
            for (var step = 0; step < 8; step++)
                Step(1, 0, 1.35, 0.0125);

        animationTime += 0.125;
        ViewPlayer();
        var angle = Math.PI - 0.45 + take * 0.038;
        var eye = position + new Vector3D(Math.Sin(angle) * 3.35, 1.72, Math.Cos(angle) * 3.35);
        SetCamera(eye, position + new Vector3D(0, 0.88, 0) - eye, 58);
        AnimateClouds(animationTime);
        hotbar.Visibility = aimMarker.Visibility = Visibility.Collapsed;
    }
}
