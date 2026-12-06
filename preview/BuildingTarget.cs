using Lostshard.Protocol;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly ModelVisual3D buildTargetVisual = new();
    private (Cell Cell, bool Allowed, bool DoubleHeight)? outlinedBuildCell;

    private void UpdateBuildingTarget()
    {
        if (!buildMode || !IsBuildingBlockSelected || thirdPerson || inventoryOpen || paused ||
            commandOpen || settingsOpen || FindBuildTarget() is not { } target || !CanTargetPlacement(target))
        {
            ClearBuildTarget();
            return;
        }

        var cell = target.Placement;
        var allowed = !networked || MayPlaceHere(cell);
        var doubleHeight = equippedMaterial == DoorBlock.FirstMaterial;
        if (outlinedBuildCell == (cell, allowed, doubleHeight))
            return;
        outlinedBuildCell = (cell, allowed, doubleHeight);

        var shape = new Blocks();
        var corner = cell.Corner - new Vector3D(0.012, 0.012, 0.012);
        var size = BlockSize + 0.024;
        var height = doubleHeight ? 2 * BlockSize + 0.024 : size;
        const double edge = 0.019;
        var color = allowed ? "#F5EAC5" : "#FB8274";
        foreach (var x in new[] { corner.X, corner.X + size - edge })
        foreach (var z in new[] { corner.Z, corner.Z + size - edge })
            shape.Box(x, corner.Y, z, edge, height, edge, color);
        foreach (var y in new[] { corner.Y, corner.Y + height - edge })
        {
            shape.Box(corner.X, y, corner.Z, size, edge, edge, color);
            shape.Box(corner.X, y, corner.Z + size - edge, size, edge, edge, color);
            shape.Box(corner.X, y, corner.Z, edge, edge, size, color);
            shape.Box(corner.X + size - edge, y, corner.Z, edge, edge, size, color);
        }
        buildTargetVisual.Content = shape.Build();
    }

    private bool MayPlaceHere(Cell cell)
    {
        if (!creativeMode && survivalStatus.MaterialCount(equippedMaterial) == 0)
            return false;
        var center = cell.Corner + new Vector3D(BlockSize / 2, BlockSize / 2, BlockSize / 2);
        if (WorldSites.HasPublicClaim(center.X, center.Z))
            return false;
        var id = PlayerIdentity.PublicId(localPlayerId);
        return !serverPlots.Any(plot => plot.Contains(cell.X, cell.Z) && !plot.CanEdit(id) && !ClanCanEdit(plot));
    }

    private void ClearBuildTarget()
    {
        if (outlinedBuildCell is null)
            return;
        outlinedBuildCell = null;
        buildTargetVisual.Content = null;
    }
}
