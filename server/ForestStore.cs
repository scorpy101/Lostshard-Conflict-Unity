using System.Numerics;
using Lostshard.Protocol;

internal sealed partial class ConstructionStore
{
    private readonly Dictionary<ushort, TreeState> forestCuts = [];
    private readonly Dictionary<ushort, long> forestChanges = [];

    public TreeState[] ReadForest(long now)
    {
        lock (gate)
        {
            RecoverTrees(now);
            return [.. forestCuts.Values];
        }
    }

    private void RecoverTrees(long now)
    {
        foreach (var (id, changedAt) in forestChanges)
        {
            var state = forestCuts[id];
            var recovery = state.IsTopFelled ? ForestRules.RecoveryMs : 22_000;
            if (now - changedAt < recovery)
                continue;
            forestCuts.Remove(id);
            forestChanges.Remove(id);
        }
    }

    public CombatNotice ChopTree(Guid owner, PlayerPose pose, long now, ToolsOwned held)
    {
        lock (gate)
        {
            RecoverTrees(now);
            var forward = CombatAim.Forward(pose);
            var origin = CombatAim.Eye(pose);
            if (ForestRules.Aim(origin, forward, forestCuts) is not { } hit ||
                BlocksSight(origin, forward, Math.Max(0, hit.Distance - 0.08f)))
                return CombatNotice.HarvestMissing;
            var profile = Profile(owner);
            var pack = profile.Survival ?? EmptyPack;
            if (held != ToolsOwned.None && (held is not (ToolsOwned.WoodenAxe or ToolsOwned.StoneAxe) ||
                (pack.Tools & held) == 0))
                return CombatNotice.HarvestNeedAxe;
            if (held == ToolsOwned.None && hit.Distance > ForestRules.HandReach)
                return CombatNotice.HarvestMissing;

            var id = hit.Tree.Id;
            var state = forestCuts.GetValueOrDefault(id, new TreeState(id, 0, 0, false, false));
            var previous = hit.Upper ? state.Upper : state.Lower;
            var close = hit.Distance <= 1.75f;
            var impact = held switch
            {
                ToolsOwned.StoneAxe => close ? 3 : 2,
                ToolsOwned.WoodenAxe => close ? 2 : 1,
                _ => 1
            };
            var finished = previous + impact >= ForestRules.ChopStrength;
            var cut = finished ? TreeState.Felled : (byte)(previous + impact);
            if (finished && pack.Woodcutting < 20 &&
                !ReplaceProfile(profile with { Survival = pack with { Woodcutting = (byte)(pack.Woodcutting + 1) } }))
                return CombatNotice.TravelSaveFailed;

            forestCuts[id] = hit.Upper
                ? state with { Upper = cut, UpperDrop = finished }
                : state with { Lower = cut, LowerDrop = finished };
            forestChanges[id] = now;
            return !finished ? CombatNotice.TreeChopped : hit.Upper ? CombatNotice.TreeTopFell : CombatNotice.TreeFelled;
        }
    }

    public CombatNotice LootTree(Guid owner, PlayerPose pose, long now)
    {
        lock (gate)
        {
            RecoverTrees(now);
            if (ForestRules.NearbyDrop(pose.X, pose.Y, pose.Z, forestCuts) is not { } drop)
                return CombatNotice.HarvestMissing;
            var state = forestCuts[drop.Tree.Id];
            var profile = Profile(owner);
            var pack = profile.Survival ?? EmptyPack;
            var timber = state.Timber(drop.Upper);
            if (pack.Timber > MaterialLimit - timber)
                return CombatNotice.PackFull;
            if (pack.Timber + timber < MaterialLimit && Random.Shared.NextDouble() < SkillTiers.BonusTimberChance(pack.Woodcutting))
                timber++;
            if (!ReplaceProfile(profile with { Survival = pack with { Timber = (byte)(pack.Timber + timber) } }))
                return CombatNotice.TravelSaveFailed;
            forestCuts[drop.Tree.Id] = drop.Upper
                ? state with { UpperDrop = false }
                : state with { LowerDrop = false };
            return CombatNotice.TimberCollected;
        }
    }

    public int AxeDamageBonus(Guid id)
    {
        lock (gate)
            return SkillTiers.AxeDamageBonus((Profile(id).Survival ?? EmptyPack).Woodcutting);
    }
}
