using System.Numerics;
using Lostshard.Protocol;

internal readonly record struct LawState(byte Murders, bool Criminal);

internal sealed partial class ConstructionStore
{
    public LawState ReadLaw(Guid player)
    {
        lock (gate)
            return Profile(player).Law;
    }

    public bool SaveLaw(Guid player, LawState law)
    {
        lock (gate)
        {
            var profile = Profile(player);
            return profile.Law == law || ReplaceProfile(profile with { Law = law });
        }
    }
}

internal sealed partial class PresenceRoster
{
    private void RestoreLaw(Fighter fighter, long now)
    {
        var law = construction.ReadLaw(fighter.PublicId);
        fighter.Murders = law.Murders;
        if (law.Criminal && law.Murders < OutlawThreshold)
            fighter.LastCrime = offlineCrimeEnds.Remove(fighter.PublicId, out var expires)
                ? expires - CriminalDuration : now;
    }

    private void RefreshCriminalFlag(Fighter fighter, long now)
    {
        if (fighter.LastCrime <= 0 || now - fighter.LastCrime < CriminalDuration)
            return;
        if (construction.SaveLaw(fighter.PublicId, new LawState(fighter.Murders, false)))
            fighter.LastCrime = 0;
    }

    private void ExpireOfflineCrimes(long now)
    {
        if (now < nextLawSweep)
            return;
        nextLawSweep = now + 1000;
        foreach (var (id, expires) in offlineCrimeEnds.ToArray())
        {
            if (expires > now)
                continue;
            var law = construction.ReadLaw(id);
            if (construction.SaveLaw(id, law with { Criminal = false }))
                offlineCrimeEnds.Remove(id);
        }
    }

    private void AdjudicateAttack(Fighter attacker, Fighter target, int damage, long now)
    {
        var clan = construction.Membership(attacker.PublicId).Id;
        if (clan != Guid.Empty && construction.Membership(target.PublicId).Id == clan)
            return;

        var attackerAlignment = GetAlignment(attacker, now);
        var defendedLawfully = GetAlignment(target, now) == Alignment.Lawful;
        var flagged = defendedLawfully && attackerAlignment != Alignment.Outlaw;
        var murder = damage >= target.Health && (defendedLawfully || attackerAlignment != Alignment.Lawful);
        if (!flagged && !murder)
            return;
        if (flagged)
            attacker.LastCrime = now;
        if (murder && attacker.Murders < byte.MaxValue)
            attacker.Murders++;
        if (attacker.Murders >= OutlawThreshold)
            attacker.LastCrime = 0;
        construction.SaveLaw(attacker.PublicId, new LawState(attacker.Murders, attacker.LastCrime > 0));
    }

    private void CallGuards(Fighter caller, long now)
    {
        if (caller.Health <= 0 || caller.Respawn != RespawnSite.None)
            return;
        if (!TownLayout.InOrderGuardClaim(caller.Pose.X, caller.Pose.Z))
        {
            caller.Notice = CombatNotice.GuardNeedsOrder;
            return;
        }
        if (GetAlignment(caller, now) != Alignment.Lawful)
        {
            caller.Notice = CombatNotice.GuardNeedsLawful;
            return;
        }

        Fighter? nearest = null;
        var distance = WorldSites.GuardRange * WorldSites.GuardRange;
        foreach (var target in players.Values)
        {
            if (target == caller || target.Health <= 0 || target.Creative ||
                GetAlignment(target, now) == Alignment.Lawful || !TownLayout.InOrderGuardClaim(target.Pose.X, target.Pose.Z))
                continue;
            var range = Vector3.DistanceSquared(Position(caller.Pose), Position(target.Pose));
            if (range <= distance)
            {
                nearest = target;
                distance = range;
            }
        }

        if (nearest is null)
        {
            caller.Notice = CombatNotice.GuardNoEnemy;
            return;
        }
        Defeat(nearest, now, CombatNotice.Guarded, dropBelongings: true);
        caller.Notice = CombatNotice.GuardCalled;
    }
}
