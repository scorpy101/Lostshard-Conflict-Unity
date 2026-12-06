using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private bool hasPlacedDoors;

    private bool SolidPlacedBlock(Cell cell) =>
        placed.TryGetValue(cell, out var material) && !DoorBlock.IsOpen(material);

    private bool DoorFitsAbove(Cell bottom)
    {
        var top = bottom with { Y = bottom.Y + 1 };
        return ValidCell(top) && !CellIntersectsPlayer(top) && !placed.ContainsKey(top);
    }

    private Cell? AimDoor()
    {
        if (!hasPlacedDoors)
            return null;
        var eye = CombatEye();
        var direction = LookDirection();
        for (var distance = 0.08; distance <= 3.8; distance += 0.08)
        {
            var point = eye + direction * distance;
            var cell = CellAt(point);
            if (placed.TryGetValue(cell, out var material))
                return DoorBlock.IsDoor(material) ? cell : null;
            if (NaturalSolid(point.X, point.Y, point.Z) || TownLayout.SolidStructure(point.X, point.Y, point.Z))
                return null;
        }
        return null;
    }

    private bool UseAimedDoor()
    {
        if (AimDoor() is not { } cell)
            return false;
        var block = new WorldBlock(cell.X, cell.Y, cell.Z, placed[cell]);
        if (!captureServer)
            return SubmitConstruction(BuildAction.ToggleDoor, block);
        var response = ReadFromCapture(BuildAction.ToggleDoor, block);
        AcceptSnapshot(response);
        ShowBuildNotice(BuildAction.ToggleDoor, response.Notice);
        return response.Accepted;
    }

    private static void DrawDoor(Blocks mesh, Cell cell, int material)
    {
        var corner = cell.Corner;
        var alongX = (DoorBlock.Axis(material) == 0) != DoorBlock.IsOpen(material);
        const double depth = 0.082;
        var height = 2 * BlockSize;
        var width = BlockSize - 0.02;
        Panel(0.01, 0, 0.025, width, height - 0.012, depth, "#A87952");
        Panel(0.024, 0.12, 0.012, width - 0.027, 0.085, depth + 0.025, "#80573E");
        Panel(0.024, height - 0.23, 0.012, width - 0.027, 0.085, depth + 0.025, "#80573E");
        for (var groove = 1; groove <= 3; groove++)
            Panel(groove * width / 4, 0.21, 0.016, 0.011, height - 0.44, depth + 0.017, "#906544");
        Panel(width - 0.14, height * 0.49, 0, 0.068, 0.061, depth + 0.05, "#C6A36B");

        void Panel(double along, double above, double across, double length, double tall, double thick, string color)
        {
            if (alongX)
                mesh.Box(corner.X + along, corner.Y + above, corner.Z + across, length, tall, thick, color);
            else
                mesh.Box(corner.X + across, corner.Y + above, corner.Z + along, thick, tall, length, color);
        }
    }
}
