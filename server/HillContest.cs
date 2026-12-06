using System.Numerics;
using Lostshard.Protocol;

internal sealed partial class PresenceRoster
{
    private HillClaim? hillClaim;
    private Guid streakClan;
    private string streakClanName = "";
    private string hillWinner = "";
    private byte claimStreak;
    private long streakUntil;

    private void ApplyClanIntent(Fighter fighter, CombatIntent intent, string name, long now)
    {
        if (intent == CombatIntent.HillClaim)
        {
            BeginHillClaim(fighter, now);
            return;
        }

        var guest = intent == CombatIntent.ClanInvite
            ? players.Values.Where(candidate => candidate != fighter && candidate.Health > 0 &&
                    !IsClanMember(candidate) && Vector3.DistanceSquared(Position(candidate.Pose), Position(fighter.Pose)) <= 25)
                .OrderBy(candidate => Vector3.DistanceSquared(Position(candidate.Pose), Position(fighter.Pose)))
                .Select(candidate => candidate.PublicId).FirstOrDefault()
            : Guid.Empty;
        fighter.Notice = construction.ManageClan(fighter.PublicId, intent, name, Location(fighter.Pose), guest, now);
    }

    private bool IsClanMember(Fighter fighter) => construction.Membership(fighter.PublicId).Id != Guid.Empty;

    private void BeginHillClaim(Fighter fighter, long now)
    {
        var clan = construction.Membership(fighter.PublicId);
        if (clan.Id == Guid.Empty)
        {
            fighter.Notice = CombatNotice.HillNeedsClan;
            return;
        }
        if (!OnHill(fighter))
        {
            fighter.Notice = CombatNotice.HillStandOnPoint;
            return;
        }
        if (hillClaim.HasValue)
        {
            fighter.Notice = CombatNotice.HillOccupied;
            return;
        }
        hillClaim = new HillClaim(fighter.Pose.Id, clan.Id, clan.Name, now + hillSeconds * 1000L);
        fighter.Notice = CombatNotice.HillClaimStarted;
    }

    private void TickHill(long now)
    {
        if (hillClaim is not { } active)
        {
            if (now > streakUntil)
                ClearHillStreak();
            return;
        }

        if (!players.TryGetValue(active.Player, out var claimant) || !OnHill(claimant) ||
            construction.Membership(claimant.PublicId).Id != active.Clan)
        {
            hillClaim = null;
            if (claimant is not null && claimant.Health > 0)
                claimant.Notice = CombatNotice.HillClaimBroken;
            return;
        }

        if (now < active.FinishesAt)
            return;

        hillClaim = null;
        if (streakClan != active.Clan)
            claimStreak = 0;
        streakClan = active.Clan;
        streakClanName = active.Name;
        claimStreak++;
        streakUntil = now + ClanRules.BetweenClaimsSeconds * 1000L;
        claimant.Notice = CombatNotice.HillClaimScored;
        if (claimStreak < ClanRules.ClaimsToWin)
            return;

        if (construction.AwardHill(active.Clan))
        {
            hillWinner = active.Name;
            claimant.Notice = CombatNotice.HillWon;
            ClearHillStreak();
        }
        else
        {
            claimStreak = ClanRules.ClaimsToWin - 1;
            claimant.Notice = CombatNotice.TravelSaveFailed;
        }
    }

    private void ClearHillStreak()
    {
        streakClan = Guid.Empty;
        streakClanName = "";
        claimStreak = 0;
    }

    private HillStatus HillFor(Fighter fighter, long now) => new(
        hillClaim?.Name ?? "", streakClanName, hillWinner, claimStreak,
        hillClaim is { } active ? (int)Math.Max(0, (active.FinishesAt - now + 999) / 1000) : 0,
        OnHill(fighter), hillClaim?.Player == fighter.Pose.Id);

    private static bool OnHill(Fighter fighter) => fighter.Health > 0 &&
        fighter.Respawn == RespawnSite.None && (fighter.Pose.Flags & PlayerPose.Airborne) == 0 &&
        ClanRules.AtHill(fighter.Pose.X, fighter.Pose.Y, fighter.Pose.Z);

    private readonly record struct HillClaim(Guid Player, Guid Clan, string Name, long FinishesAt);
}
