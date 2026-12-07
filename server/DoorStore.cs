using Lostshard.Protocol;

internal sealed partial class ConstructionStore
{
    private bool HasSolidPlacedBlock(int x, int y, int z) =>
        blocks.TryGetValue((x, y, z), out var block) && !DoorBlock.IsOpen(block.Material);

    private BuildNotice PlaceDoor(WorldBlock bottom, Guid actorId, PlayerPose actor, PlayerPose[] occupants, bool creative)
    {
        if (!DoorBlock.IsNewDoor(bottom.Material))
            return BuildNotice.Invalid;
        if (blocks.Count > ConstructionWire.MaxBlocks - 2)
            return BuildNotice.LimitReached;
        var top = bottom with { Y = bottom.Y + 1, Material = DoorBlock.Upper(bottom.Material) };
        var lowerKey = (bottom.X, bottom.Y, bottom.Z);
        var upperKey = (top.X, top.Y, top.Z);
        if (!top.ValidLocation || blocks.ContainsKey(lowerKey) || blocks.ContainsKey(upperKey) || IsDoorwayOccupied(bottom, actor, occupants))
            return BuildNotice.DoorNeedsSpace;

        var size = WorldBlock.CellSize;
        var x = (bottom.X + 0.5f) * size;
        var z = (bottom.Z + 0.5f) * size;
        var floor = NaturalSupportNear(new TravelPoint(x, bottom.Y * size + 0.12f, z));
        if (floor > bottom.Y * size + 0.24f ||
            (floor < bottom.Y * size - 0.25f && !HasSolidPlacedBlock(bottom.X, bottom.Y - 1, bottom.Z)))
            return BuildNotice.DoorNeedsSpace;

        var prior = travel.GetValueOrDefault(actorId);
        var profile = prior ?? Profile(actorId);
        var pack = profile.Survival ?? EmptyPack;
        if (!creative && pack.Doors == 0)
            return BuildNotice.NeedMaterial;
        blocks.Add(lowerKey, bottom);
        blocks.Add(upperKey, top);
        if (!creative)
            travel[actorId] = profile with { Survival = pack with { Doors = (byte)(pack.Doors - 1) } };
        if (Save())
            return BuildNotice.Changed;

        blocks.Remove(lowerKey);
        blocks.Remove(upperKey);
        RestoreDoorProfile(actorId, prior);
        return BuildNotice.SaveFailed;
    }

    private BuildNotice EditDoor(WorldBlock clicked, Guid actorId, PlayerPose actor, PlayerPose[] occupants, BuildAction action, bool creative)
    {
        if (!DoorBlock.IsDoor(clicked.Material))
            return BuildNotice.Invalid;
        var y = DoorBlock.IsUpper(clicked.Material) ? clicked.Y - 1 : clicked.Y;
        var lowerKey = (clicked.X, y, clicked.Z);
        var upperKey = (clicked.X, y + 1, clicked.Z);
        if (!blocks.TryGetValue(lowerKey, out var lower) || !blocks.TryGetValue(upperKey, out var upper) ||
            !DoorBlock.IsDoor(lower.Material) || DoorBlock.IsUpper(lower.Material) ||
            upper.Material != DoorBlock.Upper(lower.Material))
            return BuildNotice.Invalid;

        var prior = travel.GetValueOrDefault(actorId);
        if (action == BuildAction.ToggleDoor)
        {
            if (DoorBlock.IsOpen(lower.Material) && IsDoorwayOccupied(lower, actor, occupants))
                return BuildNotice.DoorwayOccupied;
            blocks[lowerKey] = lower with { Material = DoorBlock.Toggle(lower.Material) };
            blocks[upperKey] = upper with { Material = DoorBlock.Toggle(upper.Material) };
        }
        else
        {
            var profile = prior ?? Profile(actorId);
            var pack = profile.Survival ?? EmptyPack;
            if (!creative && pack.Doors >= MaterialLimit)
                return BuildNotice.PackFull;
            if (!creative && !BlockBroken(actorId, lower, action, HeldBreakingTool(pack, actor)))
                return BuildNotice.Breaking;
            if (!creative)
                travel[actorId] = profile with { Survival = pack with { Doors = (byte)(pack.Doors + 1) } };
            blocks.Remove(lowerKey);
            blocks.Remove(upperKey);
        }

        if (Save())
        {
            if (action == BuildAction.Remove)
                ClearBlockDamage(lower);
            return BuildNotice.Changed;
        }
        blocks[lowerKey] = lower;
        blocks[upperKey] = upper;
        RestoreDoorProfile(actorId, prior);
        return BuildNotice.SaveFailed;
    }

    private void RestoreDoorProfile(Guid actorId, TravelProfile? previous)
    {
        if (previous is null)
            travel.Remove(actorId);
        else
            travel[actorId] = previous;
    }

    private static bool IsDoorwayOccupied(WorldBlock bottom, PlayerPose actor, PlayerPose[] occupants) =>
        BodyInDoorway(bottom, actor) || occupants.Any(other => BodyInDoorway(bottom, other));

    private static bool BodyInDoorway(WorldBlock bottom, PlayerPose actor)
    {
        var size = WorldBlock.CellSize;
        var x = bottom.X * size;
        var z = bottom.Z * size;
        var y = bottom.Y * size;
        return actor.X + 0.23f > x && actor.X - 0.23f < x + size &&
            actor.Z + 0.23f > z && actor.Z - 0.23f < z + size &&
            actor.Y + 1.45f > y && actor.Y < y + size * 2;
    }
}
