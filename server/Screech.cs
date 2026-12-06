using System.Numerics;
using Lostshard.Protocol;

internal sealed partial class ConstructionStore
{
    public CombatNotice LearnScreech(Guid player)
    {
        lock (gate)
        {
            var profile = Profile(player);
            if (profile.KnowsScreech || profile.ScreechScrolls == 0)
                return CombatNotice.ScreechLocked;
            return ReplaceProfile(profile with { KnowsScreech = true, ScreechScrolls = (byte)(profile.ScreechScrolls - 1) })
                ? CombatNotice.ScreechLearned : CombatNotice.TravelSaveFailed;
        }
    }

    public CombatNotice SpendScreechReagents(Guid player)
    {
        lock (gate)
        {
            var profile = Profile(player);
            if (!profile.KnowsScreech)
                return CombatNotice.ScreechLocked;
            if (profile.Embers == 0 || profile.RuneDust == 0)
                return CombatNotice.ScreechNeedsReagents;
            return ReplaceProfile(profile with { Embers = (byte)(profile.Embers - 1), RuneDust = (byte)(profile.RuneDust - 1) })
                ? CombatNotice.ScreechCast : CombatNotice.TravelSaveFailed;
        }
    }
}

internal sealed partial class PresenceRoster
{
    private const int ScreechMana = 20;
    private const float ScreechRadius = 6;

    private void CastScreech(Fighter fighter, long now)
    {
        if (now < fighter.ScreechUntil)
        {
            fighter.Notice = CombatNotice.ScreechCooldown;
            return;
        }
        if (fighter.Mana < ScreechMana)
        {
            fighter.Notice = CombatNotice.NeedMana;
            return;
        }

        fighter.Notice = construction.SpendScreechReagents(fighter.PublicId);
        if (fighter.Notice != CombatNotice.ScreechCast)
            return;

        fighter.Mana -= ScreechMana;
        fighter.ScreechUntil = now + 10_000;
        TrainCombatSkill(fighter, CombatSkill.Magery);
    }

    private bool RetreatFromScreech(Wildlife mob, long now, float dt)
    {
        Fighter? source = null;
        var nearest = ScreechRadius * ScreechRadius;
        foreach (var fighter in players.Values)
        {
            if (now >= fighter.ScreechUntil || fighter.Health <= 0)
                continue;
            var distance = Vector3.DistanceSquared(Position(fighter.Pose), mob.Location);
            if (distance > nearest || !HasWildLine(mob, fighter))
                continue;
            source = fighter;
            nearest = distance;
        }

        if (source is null)
            return false;

        var away = mob.Location - Position(source.Pose);
        away.Y = 0;
        mob.Mode = CreatureMode.Moving;
        StepWildlife(mob, away.LengthSquared() > 0.001f ? away : Vector3.UnitZ, 4.1f, dt);
        return true;
    }
}
