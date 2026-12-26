using Lostshard.Protocol;

internal sealed partial class PresenceRoster
{
    public InventoryReply Inventory(Guid identity, InventoryAction action, byte slot)
    {
        lock (gate)
        {
            var now = time?.Invoke() ?? Environment.TickCount64;
            if (!players.TryGetValue(identity, out var fighter) || fighter.Health <= 0 || now - fighter.Received > 2500)
                return new InventoryReply(InventoryResult.Denied, new InventorySlot[InventoryWire.SlotCount]);
            return construction.AccessInventory(fighter.PublicId, new TravelPoint(fighter.Pose.X, fighter.Pose.Y, fighter.Pose.Z), action, slot);
        }
    }
}

internal sealed partial class ConstructionStore
{
    public InventoryReply AccessInventory(Guid player, TravelPoint position, InventoryAction action, byte slot)
    {
        lock (gate)
        {
            var profile = Profile(player);
            var (slots, overflow) = ReconcileInventory(profile);
            if (action == InventoryAction.Read)
            {
                if (profile.Inventory is null || !profile.Inventory.SequenceEqual(slots))
                    if (!ReplaceProfile(profile with { Inventory = slots }))
                        return new InventoryReply(InventoryResult.SaveFailed, slots);
                return new InventoryReply(overflow ? InventoryResult.Full : InventoryResult.Ready, slots);
            }
            if (slot >= InventoryWire.SlotCount)
                return new InventoryReply(InventoryResult.Denied, slots);
            if ((byte)action is >= 96 and <= 167)
            {
                var split = (byte)action >= 132;
                var destination = (byte)action - (split ? 132 : 96);
                if (destination >= InventoryWire.Cursor || destination == slot)
                    return new InventoryReply(InventoryResult.Denied, slots);
                var source = slots[slot]; var destinationStack = slots[destination];
                if (source.Count == 0) return new InventoryReply(InventoryResult.Empty, slots);
                if (destinationStack.Count > 0 && destinationStack.Item != source.Item)
                {
                    if (split) return new InventoryReply(InventoryResult.Denied, slots);
                    (slots[slot], slots[destination]) = (destinationStack, source);
                }
                else
                {
                    var capacity = SingleItem(source.Item) ? 1 : InventoryWire.MaxStack;
                    var amount = Math.Min(split ? (source.Count + 1) / 2 : source.Count, capacity - destinationStack.Count);
                    if (amount <= 0) return new InventoryReply(InventoryResult.Full, slots);
                    slots[destination] = new InventorySlot(source.Item, (byte)(destinationStack.Count + amount));
                    slots[slot] = amount == source.Count ? InventorySlot.Empty : source with { Count = (byte)(source.Count - amount) };
                }
                return ReplaceProfile(profile with { Inventory = slots })
                    ? new InventoryReply(InventoryResult.Changed, slots)
                    : new InventoryReply(InventoryResult.SaveFailed, profile.Inventory ?? new InventorySlot[InventoryWire.SlotCount]);
            }
            if (action == InventoryAction.QuickMove || (byte)action is >= 6 and <= 14 or >= 32 and <= 95)
            {
                if (slot >= InventoryWire.Cursor) return new InventoryReply(InventoryResult.Denied, slots);
                var source = slots[slot];
                var changed = false;
                if (action == InventoryAction.QuickMove)
                {
                    if (source.Count == 0) return new InventoryReply(InventoryResult.Empty, slots);
                    var first = slot < InventoryWire.BackpackSize ? InventoryWire.BackpackSize : 0;
                    var last = slot < InventoryWire.BackpackSize ? InventoryWire.Cursor : InventoryWire.BackpackSize;
                    var left = (int)source.Count;
                    // Fill compatible stacks before consuming empty slots; cursor is untouched.
                    for (var pass = 0; pass < 2 && left > 0; pass++)
                        for (var destination = first; destination < last && left > 0; destination++)
                        {
                            var stack = slots[destination];
                            if (pass == 0 ? stack.Count == 0 || stack.Item != source.Item || SingleItem(source.Item) : stack.Count > 0) continue;
                            var capacity = SingleItem(source.Item) ? 1 : InventoryWire.MaxStack;
                            var move = Math.Min(left, capacity - stack.Count);
                            if (move <= 0) continue;
                            slots[destination] = new InventorySlot(source.Item, (byte)(stack.Count + move)); left -= move;
                        }
                    if (left == source.Count) return new InventoryReply(InventoryResult.Full, slots);
                    slots[slot] = left == 0 ? InventorySlot.Empty : source with { Count = (byte)left }; changed = true;
                }
                else if ((byte)action <= 14)
                {
                    var destination = InventoryWire.BackpackSize + (byte)action - (byte)InventoryAction.SwapHotbar1;
                    if (destination == slot) return new InventoryReply(InventoryResult.Ready, slots);
                    (slots[slot], slots[destination]) = (slots[destination], slots[slot]); changed = true;
                }
                else
                {
                    var held = slots[InventoryWire.Cursor];
                    if (held.Count == 0) return new InventoryReply(InventoryResult.Empty, slots);
                    if (source.Count > 0 && source.Item != held.Item) return new InventoryReply(InventoryResult.Denied, slots);
                    var capacity = SingleItem(held.Item) ? 1 : InventoryWire.MaxStack;
                    var count = Math.Min((byte)action - 31, Math.Min(held.Count, capacity - source.Count));
                    if (count <= 0) return new InventoryReply(InventoryResult.Full, slots);
                    slots[slot] = new InventorySlot(held.Item, (byte)(source.Count + count));
                    slots[InventoryWire.Cursor] = count == held.Count ? InventorySlot.Empty : held with { Count = (byte)(held.Count - count) };
                    changed = true;
                }
                return changed && ReplaceProfile(profile with { Inventory = slots })
                    ? new InventoryReply(InventoryResult.Changed, slots)
                    : new InventoryReply(InventoryResult.SaveFailed, profile.Inventory ?? new InventorySlot[InventoryWire.SlotCount]);
            }
            if (action is InventoryAction.DropOne or InventoryAction.DropStack)
            {
                var stack = slots[slot];
                if (stack.Count == 0)
                    return new InventoryReply(InventoryResult.Empty, slots);
                var count = action == InventoryAction.DropOne ? 1 : stack.Count;
                var result = DropItem(player, position, $"{stack.Item} {count}");
                if (result != CombatNotice.ItemDropped)
                    return new InventoryReply(result == CombatNotice.TravelSaveFailed ? InventoryResult.SaveFailed : InventoryResult.Denied, slots);
                slots[slot] = count == stack.Count ? InventorySlot.Empty : stack with { Count = (byte)(stack.Count - count) };
                if (!ReplaceProfile(Profile(player) with { Inventory = slots }))
                    return new InventoryReply(InventoryResult.SaveFailed, ReconcileInventory(Profile(player)).Slots);
                return new InventoryReply(InventoryResult.Dropped, slots);
            }
            if (action is not (InventoryAction.LeftClick or InventoryAction.RightClick))
                return new InventoryReply(InventoryResult.Denied, slots);
            var cursor = slots[InventoryWire.Cursor];
            var target = slots[slot];
            if (slot == InventoryWire.Cursor)
                return new InventoryReply(InventoryResult.Ready, slots);
            if (cursor.Count == 0)
            {
                if (target.Count == 0) return new InventoryReply(InventoryResult.Empty, slots);
                var take = action == InventoryAction.LeftClick ? target.Count : (byte)((target.Count + 1) / 2);
                slots[InventoryWire.Cursor] = new InventorySlot(target.Item, take);
                slots[slot] = take == target.Count ? InventorySlot.Empty : target with { Count = (byte)(target.Count - take) };
            }
            else if (action == InventoryAction.RightClick)
            {
                if (target.Count > 0 && (target.Item != cursor.Item || SingleItem(target.Item)) ||
                    target.Count >= InventoryWire.MaxStack)
                    return new InventoryReply(InventoryResult.Full, slots);
                slots[slot] = new InventorySlot(cursor.Item, (byte)(target.Count + 1));
                slots[InventoryWire.Cursor] = cursor.Count == 1 ? InventorySlot.Empty : cursor with { Count = (byte)(cursor.Count - 1) };
            }
            else if (target.Count == 0)
            {
                slots[slot] = cursor;
                slots[InventoryWire.Cursor] = InventorySlot.Empty;
            }
            else if (target.Item == cursor.Item && !SingleItem(target.Item))
            {
                var move = Math.Min(cursor.Count, InventoryWire.MaxStack - target.Count);
                if (move == 0) return new InventoryReply(InventoryResult.Full, slots);
                slots[slot] = target with { Count = (byte)(target.Count + move) };
                slots[InventoryWire.Cursor] = move == cursor.Count ? InventorySlot.Empty : cursor with { Count = (byte)(cursor.Count - move) };
            }
            else
            {
                slots[slot] = cursor;
                slots[InventoryWire.Cursor] = target;
            }
            return ReplaceProfile(profile with { Inventory = slots })
                ? new InventoryReply(InventoryResult.Changed, slots)
                : new InventoryReply(InventoryResult.SaveFailed, profile.Inventory ?? new InventorySlot[InventoryWire.SlotCount]);
        }
    }

    private static bool SingleItem(InventoryItem item) => item is >= InventoryItem.WoodenAxe and <= InventoryItem.FishingRod or InventoryItem.Armor or InventoryItem.BuildingPlan;

    private static (InventorySlot[] Slots, bool Overflow) ReconcileInventory(TravelProfile profile)
    {
        var original = profile.Inventory;
        var slots = new InventorySlot[InventoryWire.SlotCount];
        if (original is { Length: InventoryWire.SlotCount })
            Array.Copy(original, slots, slots.Length);
        var wanted = InventoryTotals(profile);
        foreach (var item in wanted.Keys.ToArray())
        {
            var remaining = wanted[item];
            for (var i = 0; i < slots.Length; i++)
            {
                var stack = slots[i];
                if (stack.Item != item || stack.Count == 0) continue;
                var keep = Math.Min(remaining, Math.Min(stack.Count, SingleItem(item) ? 1 : InventoryWire.MaxStack));
                slots[i] = keep == 0 ? InventorySlot.Empty : new InventorySlot(item, (byte)keep);
                remaining -= keep;
            }
            wanted[item] = remaining;
        }
        for (var i = 0; i < slots.Length; i++)
            if (!wanted.ContainsKey(slots[i].Item)) slots[i] = InventorySlot.Empty;
        var overflow = false;
        foreach (var (item, needed) in wanted)
        {
            var left = needed;
            for (var i = 0; i < slots.Length && left > 0; i++)
            {
                if (slots[i].Item != item || SingleItem(item)) continue;
                var add = Math.Min(left, InventoryWire.MaxStack - slots[i].Count);
                slots[i] = slots[i] with { Count = (byte)(slots[i].Count + add) };
                left -= add;
            }
            for (var i = 0; i < slots.Length && left > 0; i++)
            {
                if (slots[i].Count != 0) continue;
                var add = Math.Min(left, SingleItem(item) ? 1 : InventoryWire.MaxStack);
                slots[i] = new InventorySlot(item, (byte)add);
                left -= add;
            }
            overflow |= left > 0;
        }
        return (slots, overflow);
    }

    private static Dictionary<InventoryItem, int> InventoryTotals(TravelProfile p)
    {
        var s = p.Survival ?? EmptyPack;
        var counts = new Dictionary<InventoryItem, int>
        {
            [InventoryItem.Timber] = s.Timber, [InventoryItem.Planks] = s.TimberBlocks,
            [InventoryItem.Stone] = s.Stone, [InventoryItem.StoneBlocks] = s.StoneBlocks,
            [InventoryItem.Sticks] = s.Branches, [InventoryItem.Berries] = s.Berries,
            [InventoryItem.RawMeat] = s.RawMeat, [InventoryItem.CookedMeat] = s.CookedMeat,
            [InventoryItem.Stew] = s.Stew, [InventoryItem.Copper] = s.Copper,
            [InventoryItem.Iron] = s.Iron, [InventoryItem.Coal] = s.Coal,
            [InventoryItem.GlassBlocks] = s.GlassBlocks, [InventoryItem.RuneDust] = p.RuneDust,
            [InventoryItem.Feathers] = p.Feathers, [InventoryItem.Petals] = p.Petals,
            [InventoryItem.Embers] = p.Embers, [InventoryItem.Doors] = s.Doors,
            [InventoryItem.Chests] = s.Chests, [InventoryItem.Campfires] = s.Campfires,
            [InventoryItem.Arrows] = s.Arrows, [InventoryItem.RawFish] = s.RawFish,
            [InventoryItem.CookedFish] = s.CookedFish, [InventoryItem.Clay] = s.Clay,
            [InventoryItem.Terracotta] = s.TerracottaBlocks,
            [InventoryItem.LightScroll] = p.LightScrolls, [InventoryItem.ScreechScroll] = p.ScreechScrolls,
            [InventoryItem.GateScroll] = p.GateScrolls, [InventoryItem.MendScroll] = p.MendScrolls,
            [InventoryItem.BuildingPlan] = p.HasBuildingPlan ? 1 : 0,
            [InventoryItem.Armor] = s.Armor == ArmorState.None ? 0 : 1
        };
        foreach (var (kind, tool) in new[] {
            (InventoryItem.WoodenAxe, ToolsOwned.WoodenAxe), (InventoryItem.StoneAxe, ToolsOwned.StoneAxe),
            (InventoryItem.WoodenPick, ToolsOwned.WoodenPick), (InventoryItem.StonePick, ToolsOwned.StonePick),
            (InventoryItem.CopperPick, ToolsOwned.CopperPick), (InventoryItem.WoodenSword, ToolsOwned.WoodenSword),
            (InventoryItem.StoneSword, ToolsOwned.StoneSword), (InventoryItem.Bow, ToolsOwned.Bow),
            (InventoryItem.FishingRod, ToolsOwned.FishingRod) })
            counts[kind] = (s.Tools & tool) != 0 ? 1 : 0;
        return counts.Where(entry => entry.Value > 0).ToDictionary(entry => entry.Key, entry => entry.Value);
    }
}
