using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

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
            VerifyPlantedFeet();
            RenderOptions.SetEdgeMode(viewport, EdgeMode.Unspecified);
        }
        if (take == 0)
        {
            species = (AdventurerSpecies)shot;
            if (CharacterAsset.For(species, animate: true) is null)
                throw new InvalidOperationException($"Could not load the gameplay mesh for {species}.");
            playerRig = CreatePlayerRig();
            position = GroundPoint(0.3, 5.8);
            yaw = Math.PI;
            grounded = true;
            swimming = crouching = false;
            verticalSpeed = 0;
            stridePhase = gait = 0;
        }

        if (take is >= 2 and <= 9)
        {
            crouching = take is 8 or 9;
            var speed = crouching ? 1.75 : take >= 5 ? 6.0 : 3.7;
            for (var step = 0; step < 8; step++)
                Step(1, take == 9 ? 1 : 0, speed, 0.0125);
        }
        if (take == 10)
        {
            crouching = false;
            verticalSpeed = 5.2;
            grounded = false;
        }
        if (take is >= 10 and <= 17)
            for (var step = 0; step < 8; step++)
                Step(0.40, 0, 3.7, 0.0125);
        if (take == 12 && grounded || take == 17 && !grounded)
            throw new InvalidOperationException($"{species} did not complete a standard jump and landing.");
        if (take == 18)
        {
            position = new Point3D(0, WorldTerrain.WaterLevel - 0.82, WorldTerrain.River(0));
            lastFooting = position;
            grounded = false;
        }
        if (take >= 18)
        {
            Step(1, 0, 1.35, 0.10);
            if (!swimming)
                throw new InvalidOperationException($"{species} did not enter the swimming pose.");
        }

        animationTime += 0.125;
        ViewPlayer();
        var angle = Math.PI - 0.45 + take * 0.038;
        var eye = position + new Vector3D(Math.Sin(angle) * 3.35, 1.72, Math.Cos(angle) * 3.35);
        SetCamera(eye, position + new Vector3D(0, 0.88, 0) - eye, 58);
        AnimateClouds(animationTime);
        hotbar.Visibility = aimMarker.Visibility = Visibility.Collapsed;
    }

    private static void VerifyPlantedFeet()
    {
        const double first = 0.21, second = 1.04, bob = 0.042;
        var forward = new Vector3D(0, 0, 1);
        foreach (var crouched in new[] { false, true })
        {
            var a = CharacterRig.GroundedFoot(first, 0.88, crouched, forward, bob);
            var b = CharacterRig.GroundedFoot(second, 0.88, crouched, forward, bob);
            var movement = (second - first) / CharacterRig.StrideRate(crouched);
            if (Math.Abs(a.Offset.Y + bob) > 0.0001 || Math.Abs(b.Offset.Y + bob) > 0.0001 ||
                Math.Abs((b.Offset.Z - a.Offset.Z) * PlayerPose.AvatarScale + movement) > 0.0001)
                throw new InvalidOperationException("A planted foot moved relative to the ground during its stance.");
        }
    }
}
