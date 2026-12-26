using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Lostshard.UnityGame
{
    public enum InventoryItem : byte
    {
        Empty, Timber, Planks, Stone, StoneBlocks, Sticks, Berries, RawMeat, CookedMeat, Stew,
        Copper, Iron, Coal, GlassBlocks, RuneDust, Feathers, Petals, Embers, Doors, Chests,
        Campfires, Arrows, RawFish, CookedFish, Clay, Terracotta, WoodenAxe, StoneAxe,
        WoodenPick, StonePick, CopperPick, WoodenSword, StoneSword, Bow, FishingRod,
        LightScroll, ScreechScroll, GateScroll, MendScroll, Armor, BuildingPlan
    }

    public struct InventorySlot { public InventoryItem Item; public byte Count; }
    public enum InventoryAction : byte
    {
        Read, LeftClick, RightClick, DropOne, DropStack, QuickMove,
        SwapHotbar1, SwapHotbar2, SwapHotbar3, SwapHotbar4, SwapHotbar5, SwapHotbar6, SwapHotbar7, SwapHotbar8, SwapHotbar9,
        PlaceCount1 = 32, MoveToSlot0 = 96, SplitToSlot0 = 132
    }
    public enum InventoryResult : byte { Ready, Changed, Empty, Full, Denied, SaveFailed, Dropped }
    public sealed class InventoryState { public InventoryResult Result; public InventorySlot[] Slots; }

    internal static class InventoryClient
    {
        internal const int HotbarStart = 27, Cursor = 36, SlotCount = 37;

        internal static Task<InventoryState> ExchangeAsync(string host, int port, Guid player,
            InventoryAction action, int slot, CancellationToken token)
        {
            if (player == Guid.Empty || slot < 0 || slot >= SlotCount)
                throw new ArgumentException("A saved player and valid inventory slot are required.");
            var request = new byte[19];
            request[0] = 14;
            request[1] = (byte)action;
            request[2] = (byte)slot;
            player.TryWriteBytes(request.AsSpan(3));
            return LostshardWire.ExchangeAsync(host, port, request, async (stream, cancellation) =>
            {
                var bytes = await LostshardWire.Read(stream, 1 + SlotCount * 2, cancellation);
                var result = new InventoryState { Result = (InventoryResult)bytes[0], Slots = new InventorySlot[SlotCount] };
                for (var i = 0; i < SlotCount; i++)
                {
                    var item = (InventoryItem)bytes[1 + 2 * i];
                    var count = bytes[2 + 2 * i];
                    if (item > InventoryItem.BuildingPlan || count > 64)
                        throw new IOException("The server returned an invalid inventory slot.");
                    result.Slots[i] = new InventorySlot { Item = count == 0 ? InventoryItem.Empty : item, Count = count };
                }
                return result;
            }, token);
        }
    }
}
