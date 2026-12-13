using Lostshard.Protocol;

internal sealed partial class ConstructionStore
{
    private const int BreakTimeoutMs = 900;
    private const int MinimumStrikeIntervalMs = 220;
    private readonly Dictionary<Guid, BlockDamage> blockDamage = [];

    private readonly record struct BlockDamage(WorldBlock Block, BuildAction Action, ToolsOwned Tool, int Damage, int Hardness, long StruckAt);

    private static ToolsOwned HeldBreakingTool(SurvivalPack pack, PlayerPose actor)
    {
        var tool = actor.Held switch
        {
            EquipmentLook.WoodenPick => ToolsOwned.WoodenPick,
            EquipmentLook.StonePick => ToolsOwned.StonePick,
            EquipmentLook.CopperPick => ToolsOwned.CopperPick,
            EquipmentLook.WoodenAxe => ToolsOwned.WoodenAxe,
            EquipmentLook.StoneAxe => ToolsOwned.StoneAxe,
            _ => ToolsOwned.None
        };
        return pack.Tools & tool;
    }

    private bool BlockBroken(Guid player, WorldBlock block, BuildAction action, ToolsOwned tool)
    {
        var now = Environment.TickCount64;
        if (blockDamage.Count >= PresenceWire.MaxPlayers * 2)
        {
            foreach (var (id, mark) in blockDamage)
                if (now - mark.StruckAt > BreakTimeoutMs)
                    blockDamage.Remove(id);
        }

        var previous = blockDamage.GetValueOrDefault(player);
        if (previous.Damage > 0 && now - previous.StruckAt < MinimumStrikeIntervalMs)
            return false;
        var priorDamage = now - previous.StruckAt <= BreakTimeoutMs && previous.Block == block &&
            previous.Action == action && previous.Tool == tool ? previous.Damage : 0;
        var stone = action == BuildAction.Dig || block.Material is 1 or 2;
        var hardness = stone ? 8 : block.Material == CampfireBlock.Material ? 4 : 6;
        var strength = stone ? SurvivalRules.MiningPower(tool) : tool switch
        {
            ToolsOwned.WoodenAxe => 2,
            ToolsOwned.StoneAxe => 3,
            _ => 1
        };
        var damage = priorDamage + strength;
        if (damage < hardness)
        {
            blockDamage[player] = new BlockDamage(block, action, tool, damage, hardness, now);
            return false;
        }

        blockDamage.Remove(player);
        return true;
    }

    private byte BlockBreakProgress(Guid player, WorldBlock block, BuildAction action)
    {
        var progress = blockDamage.GetValueOrDefault(player);
        return progress.Action == action && progress.Block.X == block.X && progress.Block.Y == block.Y &&
            progress.Block.Z == block.Z ? (byte)(progress.Damage * 255 / progress.Hardness) : (byte)0;
    }

    private void ClearBlockDamage(WorldBlock block)
    {
        foreach (var (id, mark) in blockDamage)
            if (mark.Block.X == block.X && mark.Block.Y == block.Y && mark.Block.Z == block.Z)
                blockDamage.Remove(id);
    }
}
