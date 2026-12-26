namespace Lostshard.Protocol;

// The last slot is the carried cursor. Slots 27-35 are the hotbar.
public enum InventoryItem : byte
{
    Empty, Timber, Planks, Stone, StoneBlocks, Sticks, Berries, RawMeat, CookedMeat, Stew,
    Copper, Iron, Coal, GlassBlocks, RuneDust, Feathers, Petals, Embers, Doors, Chests,
    Campfires, Arrows, RawFish, CookedFish, Clay, Terracotta, WoodenAxe, StoneAxe,
    WoodenPick, StonePick, CopperPick, WoodenSword, StoneSword, Bow, FishingRod,
    LightScroll, ScreechScroll, GateScroll, MendScroll, Armor, BuildingPlan
}

public readonly record struct InventorySlot(InventoryItem Item, byte Count)
{
    public static InventorySlot Empty => new(InventoryItem.Empty, 0);
}

public enum InventoryAction : byte
{
    Read, LeftClick, RightClick, DropOne, DropStack, QuickMove,
    SwapHotbar1, SwapHotbar2, SwapHotbar3, SwapHotbar4, SwapHotbar5, SwapHotbar6, SwapHotbar7, SwapHotbar8, SwapHotbar9,
    // 32..95 place 1..64 items from the saved cursor. Existing packet shape is retained.
    PlaceCount1 = 32,
    // Destination is encoded in the action; source remains the existing slot byte.
    MoveToSlot0 = 96, SplitToSlot0 = 132
}
public enum InventoryResult : byte { Ready, Changed, Empty, Full, Denied, SaveFailed, Dropped }
public sealed record InventoryReply(InventoryResult Result, InventorySlot[] Slots);

public static class InventoryWire
{
    public const byte Command = 14;
    public const int BackpackSize = 27, HotbarSize = 9, Cursor = 36, SlotCount = 37, MaxStack = 64;

    public static async Task<InventoryReply> ExchangeAsync(Guid player, InventoryAction action = InventoryAction.Read,
        byte slot = 0, ServerTarget? server = null)
    {
        using var timeout = new CancellationTokenSource(Handshake.Timeout);
        var token = timeout.Token;
        using var connection = await GameConnection.ConnectAsync(server, token);
        var stream = connection.Stream;
        await stream.WriteAsync(new byte[] { Handshake.Version }, token);
        var accepted = new byte[1];
        await stream.ReadExactlyAsync(accepted, token);
        if (accepted[0] != Handshake.Accepted) throw new IOException("Incompatible server protocol.");
        var request = new byte[19];
        request[0] = Command; request[1] = (byte)action; request[2] = slot;
        player.TryWriteBytes(request.AsSpan(3));
        await stream.WriteAsync(request, token);
        var response = new byte[1 + SlotCount * 2];
        await stream.ReadExactlyAsync(response, token);
        var slots = new InventorySlot[SlotCount];
        for (var i = 0; i < SlotCount; i++)
            slots[i] = new InventorySlot((InventoryItem)response[1 + i * 2], response[2 + i * 2]);
        return new InventoryReply((InventoryResult)response[0], slots);
    }

    public static async Task ServeAsync(Stream stream,
        Func<Guid, InventoryAction, byte, InventoryReply> resolve, CancellationToken token)
    {
        var request = new byte[18];
        await stream.ReadExactlyAsync(request, token);
        var reply = resolve(new Guid(request.AsSpan(2, 16)), (InventoryAction)request[0], request[1]);
        var response = new byte[1 + SlotCount * 2];
        response[0] = (byte)reply.Result;
        for (var i = 0; i < SlotCount; i++)
        {
            var slot = i < reply.Slots.Length ? reply.Slots[i] : InventorySlot.Empty;
            response[1 + i * 2] = (byte)slot.Item;
            response[2 + i * 2] = slot.Count;
        }
        await stream.WriteAsync(response, token);
    }
}
