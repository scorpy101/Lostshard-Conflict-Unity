using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private bool captureEnteredRiver;
    private bool captureReturnedToRiver;

    private void CaptureSwimmingFrame(int frame)
    {
        const double x = 9.5;
        var river = WorldTerrain.River(x);
        if (frame == 0)
        {
            StartPlay(false);
            position = new Point3D(x, GroundAt(x, river - 3.4), river - 3.4);
            yaw = 0;
            thirdPerson = true;
        }
        for (var tick = 0; tick < 8; tick++)
        {
            var direction = frame < 46 && position.Z < river + 2.65 ? 1 :
                frame >= 49 && position.Z > river - 2.65 ? -1 : 0;
            Step(direction, 0, 3.7, 0.0125, swimUp: frame is >= 19 and < 49);
            captureEnteredRiver |= swimming && frame < 46 && WorldTerrain.InRiver(position.X, position.Z);
            captureReturnedToRiver |= swimming && frame >= 49 && WorldTerrain.InRiver(position.X, position.Z);
        }
        if (frame == 25 && !captureEnteredRiver)
            throw new InvalidOperationException($"The adventurer failed to enter the river: {position}.");
        if (frame == 47 && (swimming || position.Z < river + 2.0))
        {
            var next = position.Z + 3.7 * 0.0125;
            var bank = GroundAt(x, next + 0.21);
            throw new InvalidOperationException($"Failed to exit the river: {position}, target {next:F4}, expected {bank:F4}, " +
                $"swimming {swimming}, grounded {grounded}, in river {WorldTerrain.InRiver(x, next)}, " +
                $"forest {ForestRules.BlocksBody(x, position.Y, next, treeStates)}, floor {WalkingSurface(x, next, position.Y + 0.51):F4}, " +
                $"terrain {TerrainBodyBlocked(x, bank, next)}, build {BlockIntersectsPlayer(x, bank, next)}.");
        }
        if (frame == 79 && (!captureReturnedToRiver || swimming || position.Z > river - 2.0))
            throw new InvalidOperationException($"The adventurer failed to swim back to the starting bank: {position}.");
        ViewPlayer();
        var focus = position + new Vector3D(0, 0.60, 0.35);
        var eye = focus + new Vector3D(4.1, 2.8, 2.0);
        SetCamera(eye, focus - eye, 65);
    }
}
