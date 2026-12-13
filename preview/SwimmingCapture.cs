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
            VerifyRiverMeshSeam();
            VerifyBridgeFooting();
            position = new Point3D(x, GroundAt(x, river - 3.4), river - 3.4);
            yaw = 0;
            thirdPerson = true;
            grounded = true;
            verticalSpeed = 0;
        }
        for (var tick = 0; tick < 8; tick++)
        {
            var before = position;
            var direction = frame < 46 && position.Z < river + 2.65 ? 1 :
                frame >= 49 && position.Z > river - 2.65 ? -1 : 0;
            Step(direction, 0, 3.7, 0.0125, swimUp: frame is >= 19 and < 49);
            if (Math.Abs(position.X - x) > 0.01 || !double.IsFinite(position.Y))
                throw new InvalidOperationException($"Swim footing failed at {frame}/{tick}, moving from {before} to {position}.");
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
        var eye = focus + new Vector3D(-3.70, 2.60, -1.10);
        SetCamera(eye, focus - eye, 65);
    }

    private static void VerifyRiverMeshSeam()
    {
        var west = (MeshGeometry3D)DrawRiver(-ChunkSize, 0)!.Geometry;
        var east = (MeshGeometry3D)DrawRiver(0, 0)!.Geometry;
        var westEdge = west.Positions.Select((point, index) => (point, normal: west.Normals[index]))
            .Where(vertex => vertex.point.X == 0);
        var eastEdge = east.Positions.Select((point, index) => (point, normal: east.Normals[index]))
            .Where(vertex => vertex.point.X == 0).ToArray();
        if (eastEdge.Length < 3 || !westEdge.SequenceEqual(eastEdge) ||
            eastEdge.Any(vertex => vertex.point.Y != WorldTerrain.WaterLevel))
            throw new InvalidOperationException("Adjacent river chunks disagree on shoreline or reflection normals.");
        var indices = east.TriangleIndices;
        var a = east.Positions[indices[0]];
        var b = east.Positions[indices[1]];
        var c = east.Positions[indices[2]];
        if (Vector3D.CrossProduct(b - a, c - a).Y <= 0)
            throw new InvalidOperationException("The river's reflective surface faces below the swim line.");
    }

    private void VerifyBridgeFooting()
    {
        var x = (WorldTerrain.BridgeLeft + WorldTerrain.BridgeRight) / 2;
        position = GroundPoint(x, WorldTerrain.BridgeStart - 1);
        yaw = 0;
        grounded = true;
        for (var tick = 0; tick < 148; tick++)
        {
            Step(1, 0, 3.7, 0.0125);
            if (WorldTerrain.OnBridge(position.X, position.Z) &&
                (position.Y < WorldTerrain.BridgeTop - 0.02 || swimming))
                throw new InvalidOperationException($"The deck failed to support the player at {position}.");
        }
        if (position.Z <= WorldTerrain.BridgeEnd + 0.25)
            throw new InvalidOperationException($"The supported bridge did not connect both banks at {position}.");
    }
}
