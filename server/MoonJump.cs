using Lostshard.Protocol;

internal sealed partial class PresenceRoster
{
    private void CastMoonJump(Fighter fighter, long now)
    {
        fighter.Notice = fighter.Skills.Magery < MoonJumpRules.MageryRequired ? CombatNotice.MoonJumpNeedsMagery
            : now < fighter.NextMoonJump ? CombatNotice.MoonJumpCooldown
            : fighter.Mana < MoonJumpRules.Mana ? CombatNotice.NeedMana
            : construction.SpendMoonJumpReagents(fighter.PublicId);
        if (fighter.Notice != CombatNotice.MoonJumpCast)
            return;
        fighter.Mana -= MoonJumpRules.Mana;
        fighter.MoonJumpUntil = now + MoonJumpRules.DurationMs;
        fighter.NextMoonJump = now + MoonJumpRules.CooldownMs;
        TrainCombatSkill(fighter, CombatSkill.Magery);
    }
}

internal sealed partial class ConstructionStore
{
    public CombatNotice SpendMoonJumpReagents(Guid player)
    {
        lock (gate)
        {
            var profile = Profile(player);
            if (profile.Feathers == 0 || profile.RuneDust == 0)
                return CombatNotice.MoonJumpNeedsReagents;
            return ReplaceProfile(profile with { Feathers = (byte)(profile.Feathers - 1), RuneDust = (byte)(profile.RuneDust - 1) })
                ? CombatNotice.MoonJumpCast : CombatNotice.TravelSaveFailed;
        }
    }
}
