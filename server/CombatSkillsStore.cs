using Lostshard.Protocol;

internal sealed partial class ConstructionStore
{
    public CombatSkills ReadCombatSkills(Guid player)
    {
        lock (gate)
            return Profile(player).Skills.Normalize();
    }

    public TradeSkills ReadTradeSkills(Guid player)
    {
        lock (gate)
            return Profile(player).TradeSkills;
    }

    public (CombatSkills Skills, CombatNotice Notice) ChangeCombatSkill(Guid player, CombatSkill skill, bool lower = false)
    {
        lock (gate)
        {
            var profile = Profile(player);
            var previous = profile.Skills.Normalize();
            var next = lower ? previous.Lower(skill) : previous.Train(skill);
            if (next == previous)
                return (previous, lower ? CombatNotice.SkillAtZero : CombatNotice.None);
            if (!ReplaceProfile(profile with { Skills = next }))
                return (previous, CombatNotice.TravelSaveFailed);
            return (next, lower ? CombatNotice.SkillLowered : CombatNotice.None);
        }
    }
}
