using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static readonly Guid[] vistaActors =
    [
        new("08e232f5-6633-4400-b3b8-08104e7b15ae"),
        new("771987af-9fb4-45ed-9299-930be931be2d"),
        new("2375e473-5194-4b79-b406-4789bb906d94"),
        new("1cdb95d6-fa2a-4ef5-9f86-78a350d164d7")
    ];

    private void CaptureWillowbankVistaFrame(int frame)
    {
        if (frame == 0)
        {
            networked = true;
            StartPlay(false);
            starterGuideEnabled = false;
            RenderOptions.SetEdgeMode(viewport, EdgeMode.Unspecified);
            WalkCaptureTrail([new(2.0, -8.6), new(2.7, -6.6)]);
        }
        var shot = frame / 20;
        var take = frame % 20;
        if (take == 0)
        {
            position = shot switch
            {
                0 => GroundPoint(3.45, -11.5),
                1 => GroundPoint(3.45, -11.5),
                2 => GroundPoint(4.25, -13.2),
                _ => GroundPoint(2.5, -9.8)
            };
            skyPhase = shot is 1 or 2 ? (byte)122 : Daylight.Noon;
            nextLightUpdate = 0;
        }
        var heading = new Vector3D(shot == 2 ? -0.055 : -0.02, 0.065, 1);
        heading.Normalize();
        var right = Vector3D.CrossProduct(heading, new Vector3D(0, 1, 0));
        right.Normalize();
        var actors = new PlayerPose[4];
        for (var i = 0; i < actors.Length; i++)
        {
            var ground = position + heading * (7.6 + (i % 2) * 0.46 + take * 0.023)
                + right * ((i - 1.5) * 0.86);
            ground.Y = GroundAt(ground.X, ground.Z);
            actors[i] = new PlayerPose(vistaActors[i], (float)ground.X, (float)ground.Y, (float)ground.Z,
                -2.48f + i * 0.19f, PlayerPose.Walking, SpeciesOutfit((AdventurerSpecies)i));
        }
        SetRemotePlayers(actors);
        AnimateRemotePlayers(0.07);
        animationTime += 0.07;
        ViewPlayer();
        var eye = position + new Vector3D(0, shot == 2 ? 1.65 : 1.42, 0);
        SetCamera(eye, heading, shot == 2 ? 75 : 72);
        AnimateClouds(animationTime);
        hotbar.Visibility = aimMarker.Visibility = townNameplates.Visibility = Visibility.Collapsed;
        if (take == 0 && (publicCrossingVisual.Children.Count != 1 || remoteCharacters.Count != 4 ||
            distantTerrain.Content is null))
            throw new InvalidOperationException("The playable vista did not load the crossing, party, and horizon.");
    }
}
