using Lostshard.Protocol;

internal sealed partial class ConstructionStore
{
    private readonly Dictionary<Guid, ClanRecord> clans = [];
    private readonly Dictionary<Guid, Guid> memberClan = [];
    private readonly Dictionary<Guid, ClanInvite> clanInvites = [];

    public ClanStatus ReadClan(Guid player, long now)
    {
        lock (gate)
        {
            var clan = ClanOf(player);
            var invite = clanInvites.TryGetValue(player, out var incoming) && incoming.Expires > now &&
                clans.TryGetValue(incoming.Clan, out var inviter) ? inviter.Name : "";
            return clan is null ? new ClanStatus(ClanRole.None, "", invite, Guid.Empty, 0, 0)
                : new ClanStatus(clan.Leader == player ? ClanRole.Leader : ClanRole.Member, clan.Name,
                    invite, plots.Any(plot => plot.Owner == clan.Headquarters) ? clan.Headquarters : Guid.Empty,
                    (byte)clan.Members.Length,
                    (int)Math.Max(0, clan.BonusUntil - DateTimeOffset.UtcNow.ToUnixTimeSeconds()));
        }
    }

    public (Guid Id, string Name) Membership(Guid player)
    {
        lock (gate)
        {
            var clan = ClanOf(player);
            return clan is null ? (Guid.Empty, "") : (clan.Id, clan.Name);
        }
    }

    public CombatNotice ManageClan(Guid actor, CombatIntent intent, string name,
        TravelPoint location, Guid guest, long now)
    {
        lock (gate)
        {
            var clan = ClanOf(actor);
            switch (intent)
            {
                case CombatIntent.ClanFound:
                    if (clan is not null)
                        return CombatNotice.ClanAlreadyMember;
                    if (!ClanRules.ValidName(name))
                        return CombatNotice.ClanNameInvalid;
                    if (clans.Values.Any(item => item.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
                        return CombatNotice.ClanNameTaken;
                    if (clans.Count >= ClanRules.MaxClans)
                        return CombatNotice.ClanFull;
                    var created = new ClanRecord(Guid.NewGuid(), name, actor, [actor]);
                    return ChangeClan(created.Id, created) ? CombatNotice.ClanFormed : CombatNotice.TravelSaveFailed;
                case CombatIntent.ClanInvite:
                    if (clan?.Leader != actor)
                        return CombatNotice.ClanLeaderOnly;
                    if (clan.Members.Length >= ClanRules.MaxMembers)
                        return CombatNotice.ClanFull;
                    if (guest == Guid.Empty || memberClan.ContainsKey(guest))
                        return CombatNotice.ClanNoGuest;
                    clanInvites[guest] = new ClanInvite(clan.Id, now + 60_000);
                    return CombatNotice.ClanInviteSent;
                case CombatIntent.ClanAccept:
                    if (clan is not null)
                        return CombatNotice.ClanAlreadyMember;
                    if (!clanInvites.TryGetValue(actor, out var invitation) || invitation.Expires <= now ||
                        !clans.TryGetValue(invitation.Clan, out var joining))
                        return CombatNotice.ClanNoInvite;
                    if (joining.Members.Length >= ClanRules.MaxMembers)
                        return CombatNotice.ClanFull;
                    if (!ChangeClan(joining.Id, joining with { Members = [..joining.Members, actor] }))
                        return CombatNotice.TravelSaveFailed;
                    clanInvites.Remove(actor);
                    return CombatNotice.ClanJoined;
                case CombatIntent.ClanDecline:
                    clanInvites.Remove(actor);
                    return CombatNotice.ClanLeft;
                case CombatIntent.ClanLeave:
                    if (clan is null)
                        return CombatNotice.ClanLeft;
                    var remaining = clan.Members.Where(member => member != actor).ToArray();
                    var next = remaining.Length == 0 ? null : clan with
                    {
                        Members = remaining,
                        Leader = clan.Leader == actor ? remaining[0] : clan.Leader,
                        Headquarters = clan.Headquarters == actor ? Guid.Empty : clan.Headquarters
                    };
                    return ChangeClan(clan.Id, next) ? CombatNotice.ClanLeft : CombatNotice.TravelSaveFailed;
                case CombatIntent.ClanMakeHeadquarters:
                    if (clan?.Leader != actor)
                        return CombatNotice.ClanLeaderOnly;
                    if (!plots.Any(plot => plot.Owner == actor && plot.Contains(Cell(location.X), Cell(location.Z))))
                        return CombatNotice.ClanNeedsPlot;
                    return ChangeClan(clan.Id, clan with { Headquarters = actor })
                        ? CombatNotice.ClanHeadquartersSet : CombatNotice.TravelSaveFailed;
                default:
                    return CombatNotice.ClanNoInvite;
            }
        }
    }

    public bool AwardHill(Guid clanId)
    {
        lock (gate)
        {
            if (!clans.TryGetValue(clanId, out var clan))
                return false;
            var expiry = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + ClanRules.BonusSeconds;
            return ChangeClan(clanId, clan with { BonusUntil = expiry });
        }
    }

    private bool HasHuntBonus(Guid actor) =>
        ClanOf(actor) is { } clan && clan.BonusUntil > DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    private bool CanEditPlot(LandPlot plot, Guid player) =>
        plot.CanEdit(player) || ClanOf(player)?.Headquarters == plot.Owner;

    private ClanRecord? ClanOf(Guid player) =>
        memberClan.TryGetValue(player, out var id) ? clans.GetValueOrDefault(id) : null;

    private bool ChangeClan(Guid id, ClanRecord? update)
    {
        var old = clans.GetValueOrDefault(id);
        if (update is null)
            clans.Remove(id);
        else
            clans[id] = update;
        if (!Save(constructionChanged: false))
        {
            if (old is null)
                clans.Remove(id);
            else
                clans[id] = old;
            return false;
        }
        if (old is not null)
            foreach (var member in old.Members)
                memberClan.Remove(member);
        if (update is not null)
            foreach (var member in update.Members)
                memberClan[member] = id;
        return true;
    }

    private void LoadClans(ClanRecord[]? saved)
    {
        foreach (var clan in (saved ?? []).Take(ClanRules.MaxClans))
        {
            if (clan.Id == Guid.Empty || !ClanRules.ValidName(clan.Name) ||
                clan.Members is not { Length: > 0 and <= ClanRules.MaxMembers } ||
                !clan.Members.Contains(clan.Leader) || clan.Members.Distinct().Count() != clan.Members.Length ||
                clan.Members.Any(member => member == Guid.Empty || memberClan.ContainsKey(member)) ||
                clans.Values.Any(item => item.Name.Equals(clan.Name, StringComparison.OrdinalIgnoreCase)) ||
                !clans.TryAdd(clan.Id, clan))
                continue;
            foreach (var member in clan.Members)
                memberClan.Add(member, clan.Id);
        }
    }

    private readonly record struct ClanInvite(Guid Clan, long Expires);
    private sealed record ClanRecord(Guid Id, string Name, Guid Leader, Guid[] Members,
        Guid Headquarters = default, long BonusUntil = 0);
}
