using System.Numerics;
using Lostshard.Protocol;

internal sealed partial class PresenceRoster
{
    public ChestReply Chest(Guid identity, WorldBlock block, ChestAction action, ChestItem item, byte quantity)
    {
        lock (gate)
        {
            var now = time?.Invoke() ?? Environment.TickCount64;
            if (!players.TryGetValue(identity, out var fighter) || fighter.Health <= 0 || now - fighter.Received > 2500)
                return ConstructionStore.EmptyChestReply(ChestNotice.TooFar);
            return construction.AccessChest(fighter.PublicId, fighter.Pose, block, action, item, quantity);
        }
    }
}

internal sealed partial class ConstructionStore
{
    private sealed record ChestState(WorldBlock Block, bool Locked, byte[] Contents);
    private readonly Dictionary<(int X, int Y, int Z), ChestState> chests = [];

    internal static ChestReply EmptyChestReply(ChestNotice notice) =>
        new(notice, false, false, new byte[ChestBlock.ItemCount], new byte[ChestBlock.ItemCount]);

    public ChestReply AccessChest(Guid player, PlayerPose pose, WorldBlock block, ChestAction action, ChestItem item, byte quantity)
    {
        lock (gate)
        {
            if (!Enum.IsDefined(action) || (byte)item >= ChestBlock.ItemCount)
                return EmptyChestReply(ChestNotice.Missing);
            if (block == ChestBlock.BankVault)
                return TownLayout.InBank(pose.X, pose.Y, pose.Z)
                    ? AccessBankVault(player, action, item, quantity) : EmptyChestReply(ChestNotice.TooFar);
            if (!block.ValidLocation)
                return EmptyChestReply(ChestNotice.Missing);
            var key = (block.X, block.Y, block.Z);
            if (!blocks.TryGetValue(key, out var found) || found.Material != ChestBlock.Material)
                return EmptyChestReply(ChestNotice.Missing);

            var eye = new Vector3(pose.X, pose.Y + pose.EyeHeight, pose.Z);
            var delta = new Vector3((block.X + 0.5f) * WorldBlock.CellSize, (block.Y + 0.42f) * WorldBlock.CellSize,
                (block.Z + 0.5f) * WorldBlock.CellSize) - eye;
            var distance = delta.Length();
            if (distance > 3.8f || distance < 0.01f || BlocksSight(eye, delta / distance, distance, block))
                return EmptyChestReply(ChestNotice.TooFar);

            var claim = plots.FirstOrDefault(plot => plot.Contains(block.X, block.Z));
            var canLock = claim.Owner == player;
            var prior = chests.GetValueOrDefault(key);
            var chest = prior ?? new ChestState(block, false, new byte[ChestBlock.ItemCount]);
            var locked = chest.Locked && claim.Owner != Guid.Empty;
            if (locked && !CanEditPlot(claim, player))
                return EmptyChestReply(ChestNotice.Locked);

            var owner = Profile(player);
            var carried = ChestCarried(owner);
            ChestReply Reply(ChestNotice result) => new(result, locked, canLock, chest.Contents, carried);
            if (action == ChestAction.Read)
                return Reply(ChestNotice.None);

            if (action == ChestAction.ToggleLock)
            {
                if (!canLock)
                    return Reply(ChestNotice.CannotLock);
                chests[key] = chest with { Locked = !locked };
                if (Save(constructionChanged: false))
                    return new ChestReply(ChestNotice.Changed, !locked, true, chest.Contents, carried);
            }
            else
            {
                if (!MoveSupplies(owner, chest.Contents, carried, action, item, quantity, out var change, out var adjusted))
                    return Reply(ChestNotice.NothingToMove);
                chests[key] = chest with { Contents = adjusted };
                if (ReplaceProfile(change))
                    return new ChestReply(ChestNotice.Changed, locked, canLock, adjusted, ChestCarried(change));
            }

            if (prior is null)
                chests.Remove(key);
            else
                chests[key] = prior;
            return Reply(ChestNotice.SaveFailed);
        }
    }

    private ChestReply AccessBankVault(Guid player, ChestAction action, ChestItem item, byte quantity)
    {
        var owner = Profile(player);
        var stored = new byte[ChestBlock.ItemCount];
        if (owner.Vault is { } vault)
            vault.AsSpan(0, Math.Min(vault.Length, stored.Length)).CopyTo(stored);
        var carried = ChestCarried(owner);
        if (action == ChestAction.Read)
            return new ChestReply(ChestNotice.None, false, false, stored, carried);
        if (action == ChestAction.ToggleLock)
            return new ChestReply(ChestNotice.CannotLock, false, false, stored, carried);
        if (!MoveSupplies(owner, stored, carried, action, item, quantity, out var change, out var adjusted))
            return new ChestReply(ChestNotice.NothingToMove, false, false, stored, carried);
        return ReplaceProfile(change with { Vault = adjusted })
            ? new ChestReply(ChestNotice.Changed, false, false, adjusted, ChestCarried(change))
            : new ChestReply(ChestNotice.SaveFailed, false, false, stored, carried);
    }

    private static byte[] ChestCarried(TravelProfile owner)
    {
        var pack = owner.Survival ?? EmptyPack;
        return
        [
            pack.Timber, pack.TimberBlocks, pack.Branches, pack.Stone, pack.Copper, pack.Iron,
            pack.Coal, owner.RuneDust, owner.LightScrolls, pack.RawMeat, pack.CookedMeat, owner.ScreechScrolls, pack.Stew,
            pack.Arrows, pack.RawFish, pack.CookedFish, owner.GateScrolls, pack.StoneBlocks, pack.GlassBlocks
        ];
    }

    private static bool MoveSupplies(TravelProfile owner, byte[] contents, byte[] carried, ChestAction action,
        ChestItem item, byte quantity, out TravelProfile changed, out byte[] adjusted)
    {
        changed = owner;
        adjusted = contents;
        var index = (int)item;
        var stored = contents[index];
        var withdrawing = action == ChestAction.Take;
        var limit = item == ChestItem.RuneDust ? MaterialLimit - owner.VendorStock :
            item is ChestItem.LightScroll or ChestItem.ScreechScroll or ChestItem.GateScroll ? byte.MaxValue : MaterialLimit;
        var source = withdrawing ? stored : carried[index];
        var room = withdrawing ? limit - carried[index] : ChestBlock.CapacityPerItem - stored;
        var amount = Math.Min(quantity, Math.Min(source, room));
        if (amount <= 0)
            return false;

        adjusted = (byte[])contents.Clone();
        adjusted[index] = (byte)(stored + (withdrawing ? -amount : amount));
        var balance = (byte)(carried[index] + (withdrawing ? amount : -amount));
        var pack = owner.Survival ?? EmptyPack;
        changed = item switch
        {
            ChestItem.Timber => owner with { Survival = pack with { Timber = balance } },
            ChestItem.Planks => owner with { Survival = pack with { TimberBlocks = balance } },
            ChestItem.Sticks => owner with { Survival = pack with { Branches = balance } },
            ChestItem.Stone => owner with { Survival = pack with { Stone = balance } },
            ChestItem.Copper => owner with { Survival = pack with { Copper = balance } },
            ChestItem.Iron => owner with { Survival = pack with { Iron = balance } },
            ChestItem.Coal => owner with { Survival = pack with { Coal = balance } },
            ChestItem.RuneDust => owner with { RuneDust = balance },
            ChestItem.LightScroll => owner with { LightScrolls = balance },
            ChestItem.ScreechScroll => owner with { ScreechScrolls = balance },
            ChestItem.RawMeat => owner with { Survival = pack with { RawMeat = balance } },
            ChestItem.Stew => owner with { Survival = pack with { Stew = balance } },
            ChestItem.Arrows => owner with { Survival = pack with { Arrows = balance } },
            ChestItem.RawFish => owner with { Survival = pack with { RawFish = balance } },
            ChestItem.CookedFish => owner with { Survival = pack with { CookedFish = balance } },
            ChestItem.GateScroll => owner with { GateScrolls = balance },
            ChestItem.StoneBlock => owner with { Survival = pack with { StoneBlocks = balance } },
            ChestItem.GlassBlock => owner with { Survival = pack with { GlassBlocks = balance } },
            _ => owner with { Survival = pack with { CookedMeat = balance } }
        };
        return true;
    }

    private void LoadChests(IEnumerable<ChestState> saved)
    {
        foreach (var chest in saved.Take(ConstructionWire.MaxBlocks))
        {
            var block = chest.Block;
            var key = (block.X, block.Y, block.Z);
            if (chest.Contents is not { Length: > 0 and <= ChestBlock.ItemCount } ||
                chest.Contents.Any(count => count > ChestBlock.CapacityPerItem) ||
                !blocks.TryGetValue(key, out var placed) || placed.Material != ChestBlock.Material)
                continue;
            var slots = new byte[ChestBlock.ItemCount];
            chest.Contents.CopyTo(slots, 0);
            chests.TryAdd(key, chest with { Contents = slots });
        }
    }
}
