using System.Numerics;
using Lostshard.Protocol;

internal sealed partial class ConstructionStore
{
    private bool NearCampfire(TravelPoint position)
    {
        if (campfireCount == 0)
            return false;
        var from = new Vector3(position.X, position.Y + 1.35f, position.Z);
        var x = Cell(position.X);
        var z = Cell(position.Z);
        var y = Cell(position.Y);
        for (var ix = x - 4; ix <= x + 4; ix++)
        for (var iz = z - 4; iz <= z + 4; iz++)
        for (var iy = y - 2; iy <= y + 2; iy++)
        {
            if (!blocks.TryGetValue((ix, iy, iz), out var block) || block.Material != CampfireBlock.Material)
                continue;
            var size = WorldBlock.CellSize;
            var tip = new Vector3((ix + 0.5f) * size, (iy + 0.44f) * size, (iz + 0.5f) * size);
            var ray = tip - from;
            var distance = ray.Length();
            if (distance is > 0.01f and <= CampfireBlock.CookReach &&
                !BlocksSight(from, ray / distance, distance, block))
                return true;
        }
        return false;
    }
}
