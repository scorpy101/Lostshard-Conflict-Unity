using System.Numerics;
using Lostshard.Protocol;

internal readonly record struct LawState(byte Murders, bool Criminal, DateTimeOffset? CriminalUntil = null,
    DateTimeOffset? MurderDecayAt = null, bool PermanentRed = false);

internal sealed partial class ConstructionStore
{
    public LawState ReadLaw(Guid player)
    {
        lock (gate)
        {
            var profile = Profile(player);
            var law = profile.Law;
            var progress = MurderRules.Advance(new(law.Murders, law.PermanentRed, law.MurderDecayAt), DateTimeOffset.UtcNow);
            var next = law with { Murders = progress.Count, PermanentRed = progress.PermanentRed, MurderDecayAt = progress.DecayAt };
            if (next != law && ReplaceProfile(profile with { Law = next })) return next;
            return law;
        }
    }

    public bool SaveLaw(Guid player, LawState law)
    {
        lock (gate)
        {
            var profile = Profile(player);
            law = law with { PermanentRed = law.PermanentRed || profile.Law.PermanentRed || law.Murders >= MurderRules.RedThreshold };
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
        fighter.PermanentRed = law.PermanentRed;
        if (!law.Criminal || law.PermanentRed)
            return;
        if (offlineCrimeEnds.Remove(fighter.PublicId, out var expires))
        {
            fighter.CrimeEndsAt = expires;
            return;
        }
        var utcNow = DateTimeOffset.UtcNow;
        var deadline = law.CriminalUntil ?? utcNow.AddMilliseconds(CriminalDuration);
        var remaining = (long)Math.Clamp((deadline - utcNow).TotalMilliseconds, 0, CriminalDuration);
        if (remaining == 0)
        {
            construction.SaveLaw(fighter.PublicId, law with { Criminal = false, CriminalUntil = null });
            return;
        }
        fighter.CrimeEndsAt = now + remaining;
        if (law.CriminalUntil is null)
            construction.SaveLaw(fighter.PublicId, law with { CriminalUntil = deadline });
    }

    private void RefreshCriminalFlag(Fighter fighter, long now)
    {
        var law = construction.ReadLaw(fighter.PublicId);
        fighter.Murders = law.Murders;
        fighter.PermanentRed = law.PermanentRed;
        if (fighter.CrimeEndsAt == 0 || now < fighter.CrimeEndsAt)
            return;
        if (construction.SaveLaw(fighter.PublicId, law with { Criminal = false, CriminalUntil = null }))
            fighter.CrimeEndsAt = 0;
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
            if (construction.SaveLaw(id, law with { Criminal = false, CriminalUntil = null }))
                offlineCrimeEnds.Remove(id);
        }
    }

    private void AdjudicateAttack(Fighter attacker, Fighter target, int damage, long now)
    {
        if (GetAlignment(target, now) != Alignment.Lawful)
            return;
        var flagged = GetAlignment(attacker, now) != Alignment.Outlaw;
        var murder = damage >= target.Health;
        if (!flagged && !murder)
            return;
        if (flagged)
            attacker.CrimeEndsAt = now + CriminalDuration;
        var law = construction.ReadLaw(attacker.PublicId);
        var progress = new MurderProgress(law.Murders, law.PermanentRed, law.MurderDecayAt);
        if (murder) progress = MurderRules.Add(progress, DateTimeOffset.UtcNow);
        if (progress.PermanentRed)
            attacker.CrimeEndsAt = 0;
        var criminal = attacker.CrimeEndsAt > now;
        if (construction.SaveLaw(attacker.PublicId, law with { Murders = progress.Count, PermanentRed = progress.PermanentRed,
            MurderDecayAt = progress.DecayAt, Criminal = criminal,
            CriminalUntil = criminal ? DateTimeOffset.UtcNow.AddMilliseconds(CriminalDuration) : null }))
        { attacker.Murders = progress.Count; attacker.PermanentRed = progress.PermanentRed; }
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
