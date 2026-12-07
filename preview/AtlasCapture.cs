using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureAtlasFrame(int frame)
    {
        switch (frame)
        {
            case 0:
                StartPlay(false);
                VerifyGateThroats();
                var spawn = WorldSites.BlueSpawn;
                position = new Point3D(spawn.X, spawn.Y, spawn.Z);
                yaw = Math.PI;
                ToggleWorldMap();
                if (mapRegion != AtlasRegion.Order)
                    throw new InvalidOperationException("The map should open to Order while in the city.");
                break;
            case 12:
                Press("2   East Gate");
                Press("Return to game");
                RefreshWaypoint();
                if (waypointHud.Visibility != Visibility.Visible ||
                    !waypointHud.Text.StartsWith("East Gate", StringComparison.Ordinal))
                    throw new InvalidOperationException("The selected waypoint was not visible after closing the map.");
                break;
            case 24:
                ToggleWorldMap();
                Press("World");
                break;
            case 41:
                Press("Return to game");
                var refuge = ChaosCavern.Spawn;
                position = new Point3D(refuge.X, refuge.Y, refuge.Z);
                ToggleWorldMap();
                if (mapRegion != AtlasRegion.Chaos)
                    throw new InvalidOperationException("The map should open to Chaos underground.");
                break;
            case 59:
                Press("2   Back Passage");
                break;
            case 72:
                Press("Clear waypoint");
                Press("Return to game");
                RefreshWaypoint();
                if (markedDestination.HasValue || waypointHud.Visibility != Visibility.Collapsed)
                    throw new InvalidOperationException("Clearing the waypoint left it on the HUD.");
                break;
        }
        ViewPlayer();

        void Press(string label) => FindCaptureButton(inventoryPanel, label)
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    private void VerifyGateThroats()
    {
        var blocked = new List<string>();
        foreach (var gate in TownGates.Order)
        foreach (var direction in new[] { -1, 1 })
        foreach (var side in new[] { -1.1, 0.0, 1.1 })
        {
            var (x, z) = gate.At(-direction * 4.5, side);
            position = new Point3D(x, GroundAt(x, z), z);
            lastFooting = position;
            grounded = true;
            swimming = false;
            verticalSpeed = 0;
            yaw = gate.CrossesX ? direction * Math.PI / 2 : direction < 0 ? Math.PI : 0;
            for (var tick = 0; tick < 200; tick++)
                Step(1, 0, 3.6, 0.0125);
            if (direction * gate.Along(position.X, position.Z) < 4.2 ||
                Math.Abs(gate.Across(position.X, position.Z) - side) > 0.5)
            {
                var (nextX, nextZ) = gate.At(gate.Along(position.X, position.Z) + direction * 0.047, side);
                blocked.Add($"{gate.Direction} {direction}/{side}: {position} " +
                    $"town={TownLayout.SolidStructure(nextX, position.Y + 0.88, nextZ, 0.19)} " +
                    $"landmark={TownLandmarks.Solid(nextX, position.Y + 0.88, nextZ, 0.19)} " +
                    $"forest={ForestRules.BlocksBody(nextX, position.Y, nextZ, treeStates)} " +
                    $"ground={WalkingSurface(nextX, nextZ, position.Y + 0.51):F2} natural={GroundAt(nextX, nextZ):F2}");
            }
        }
        if (blocked.Count > 0)
            throw new InvalidOperationException("Blocked gate routes: " + string.Join(Environment.NewLine, blocked));
    }
}
