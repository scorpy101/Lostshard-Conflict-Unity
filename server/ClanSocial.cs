using System.Numerics;
using Lostshard.Protocol;

internal sealed partial class PresenceRoster
{
    private const int RallyMana = 35;
    private const int RallyDust = 2;
    private const long RallyCastTime = 2350;
    private const long RallyCooldown = 12_000;
    private const int ChatHistory = 12;
    private readonly Dictionary<Guid, Queue<ClanLine>> clanChat = [];
    private long chatSequence;
    private readonly Queue<ClanLine> publicChat = new(ChatHistory);

    public ClanSocialSnapshot Social(ClanSocialQuery query)
    {
        lock (gate)
        {
            var now = time?.Invoke() ?? Environment.TickCount64;
            if (!players.TryGetValue(query.Identity, out var fighter) || now - fighter.Received > 2500)
                return new ClanSocialSnapshot(ClanSocialResult.NoSession, default, false, [], []);

            if (fighter.RegisteredName is null && ClanRules.ValidName(query.Alias))
                fighter.Alias = query.Alias;
            if (query.Action == ClanSocialAction.ReadNames)
            {
                var nearby = players.Values.Where(other => other != fighter && now - other.Received <= 2500 &&
                    Vector3.DistanceSquared(Position(other.Pose),Position(fighter.Pose)) < 80 * 80)
                    .Select(other => new ClanMate(other.PublicId,other.RegisteredName ?? other.Alias,false)).ToArray();
                return new ClanSocialSnapshot(ClanSocialResult.Ready,default,false,nearby,[]){CharacterName=fighter.RegisteredName};
            }
            if (query.Action is ClanSocialAction.ReadPublic or ClanSocialAction.SpeakPublic)
            {
                var publicResult = query.Action == ClanSocialAction.SpeakPublic
                    ? Send(fighter, publicChat, query.Text, now) : ClanSocialResult.Ready;
                return new ClanSocialSnapshot(publicResult, default, false, [], publicChat.ToArray());
            }

            var clan = construction.Membership(fighter.PublicId).Id;
            if (clan == Guid.Empty)
                return new ClanSocialSnapshot(ClanSocialResult.NoClan, default, false, [], []);

            var result = query.Action switch
            {
                ClanSocialAction.Read => ClanSocialResult.Ready,
                ClanSocialAction.Speak => Speak(fighter, clan, query.Text, now),
                ClanSocialAction.Rally => BeginRally(fighter, clan, query.Target, now),
                ClanSocialAction.ToggleRally => SetRallyAvailability(fighter),
                _ => ClanSocialResult.Unavailable
            };
            var mates = players.Values.Where(other => other != fighter && now - other.Received <= 2500 &&
                    construction.Membership(other.PublicId).Id == clan)
                .Select(other => new ClanMate(other.PublicId, Label(other), other.Health > 0 &&
                    other.Respawn == RespawnSite.None && other.AcceptsRally))
                .OrderBy(other => other.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(other => other.Id)
                .ToArray();
            var messages = clanChat.TryGetValue(clan, out var history) ? history.ToArray() : [];
            return new ClanSocialSnapshot(result, clan, fighter.AcceptsRally, mates, messages);
        }
    }

    private ClanSocialResult Speak(Fighter fighter, Guid clan, string? content, long now)
    {
        if (!clanChat.TryGetValue(clan, out var history))
        {
            foreach (var id in clanChat.Keys.Where(id => !construction.ClanExists(id)).ToArray())
                clanChat.Remove(id);
            clanChat.Add(clan, history = new Queue<ClanLine>(ChatHistory));
        }
        return Send(fighter, history, content, now);
    }

    private ClanSocialResult Send(Fighter fighter, Queue<ClanLine> history, string? content, long now)
    {
        if (content is null || content.Length > ClanSocialWire.MessageLimit ||
            content.Any(char.IsControl) || string.IsNullOrWhiteSpace(content))
            return ClanSocialResult.InvalidText;
        if (now < fighter.NextClanMessage)
            return ClanSocialResult.TooFast;
        fighter.NextClanMessage = now + 800;
        if (history.Count == ChatHistory)
            history.Dequeue();
        history.Enqueue(new ClanLine(++chatSequence, Label(fighter), content.Trim()));
        return ClanSocialResult.Sent;
    }

    private static string Label(Fighter fighter)
    {
        var suffix = fighter.PublicId.ToString("N")[..4].ToUpperInvariant();
        return $"{(fighter.Alias.Length == 0 ? "Adventurer" : fighter.Alias)} · {suffix}";
    }

    private static ClanSocialResult SetRallyAvailability(Fighter fighter)
    {
        fighter.AcceptsRally = !fighter.AcceptsRally;
        return fighter.AcceptsRally ? ClanSocialResult.RallyEnabled : ClanSocialResult.RallyDisabled;
    }

    private ClanSocialResult BeginRally(Fighter fighter, Guid clan, Guid target, long now)
    {
        if (fighter.Health <= 0 || fighter.Relocation.HasValue || fighter.Rally.HasValue ||
            fighter.Recall.HasValue || fighter.CastAt != 0 || now < fighter.DodgingUntil ||
            now < fighter.NextRecall || (fighter.Pose.Flags & PlayerPose.Airborne) != 0)
            return ClanSocialResult.Busy;
        var ally = FindRallyTarget(fighter, clan, target, now);
        if (ally is null)
            return ClanSocialResult.Unavailable;
        if (fighter.Mana < RallyMana)
            return ClanSocialResult.NoMana;
        if (construction.ReadTravel(fighter.PublicId, null).RuneDust < RallyDust)
            return ClanSocialResult.NoDust;
        if (construction.FindRallyLanding(fighter.PublicId, Location(ally.Pose)) is null)
            return ClanSocialResult.Blocked;

        fighter.Rally = new RallyCast(clan, target, Location(fighter.Pose), now + RallyCastTime);
        return ClanSocialResult.Casting;
    }

    private Fighter? FindRallyTarget(Fighter caller, Guid clan, Guid target, long now) => players.Values.FirstOrDefault(
        friend => friend != caller && friend.PublicId == target &&
        friend.AcceptsRally && friend.Health > 0 && friend.Respawn == RespawnSite.None &&
        !friend.Relocation.HasValue && (friend.Pose.Flags & PlayerPose.Airborne) == 0 &&
        now - friend.Received <= 2500 && construction.Membership(friend.PublicId).Id == clan);

    private void AdvanceRally(Fighter fighter, long now)
    {
        if (fighter.Rally is not { } rally)
            return;

        if (Vector3.DistanceSquared(Position(fighter.Pose), ToVector(rally.Origin)) > 0.6f * 0.6f ||
            (fighter.Pose.Flags & PlayerPose.Airborne) != 0)
        {
            fighter.Rally = null;
            fighter.Notice = CombatNotice.RecallInterrupted;
            return;
        }

        if (now < rally.ReadyAt)
            return;
        fighter.Rally = null;
        var ally = construction.Membership(fighter.PublicId).Id == rally.Clan
            ? FindRallyTarget(fighter, rally.Clan, rally.Target, now) : null;
        var landing = ally is null ? null : construction.FindRallyLanding(fighter.PublicId, Location(ally.Pose));
        if (landing is not { } destination)
        {
            fighter.Notice = CombatNotice.RallyLost;
            return;
        }

        fighter.Notice = construction.SpendRally(fighter.PublicId, destination, RallyDust);
        if (fighter.Notice != CombatNotice.Rallied)
            return;
        fighter.Mana -= RallyMana;
        fighter.NextRecall = now + RallyCooldown;
        fighter.Relocation = destination;
        fighter.Pose = fighter.Pose with { X = destination.X, Y = destination.Y, Z = destination.Z };
    }

    private readonly record struct RallyCast(Guid Clan, Guid Target, TravelPoint Origin, long ReadyAt);
}
