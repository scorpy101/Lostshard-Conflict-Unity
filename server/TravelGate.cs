using System.Numerics;
using Lostshard.Protocol;

internal sealed partial class PresenceRoster
{
    private readonly List<OpenGate> gates = [];
    private readonly record struct OpenGate(Guid Owner, int MarkSlot, TravelPoint Origin, TravelPoint Destination, long ClosesAt);

    private void BeginGate(Fighter caster, int slot, long now)
    {
        if (caster.Recall is not null || caster.CastAt != 0 || now < caster.DodgingUntil)
            return;
        if (now < caster.NextGate)
            caster.Notice = CombatNotice.GateCooldown;
        else if (caster.Skills.Magery < GateRules.MageryPoints)
            caster.Notice = CombatNotice.GateNeedsMagery;
        else if (caster.Mana < GateRules.Mana)
            caster.Notice = CombatNotice.NeedMana;
        else
        {
            var origin = Location(caster.Pose);
            var (notice, destination) = construction.CheckGate(caster.PublicId, slot, origin);
            caster.Notice = notice;
            if (destination is { } end)
                caster.Recall = new RecallCast(slot, origin, end, now + GateRules.CastMilliseconds, Gate: true);
        }
    }

    private void FinishGate(Fighter caster, RecallCast cast, long now)
    {
        if (gates.Count >= PresenceWire.MaxPlayers || GateOverlaps(cast.Origin) || GateOverlaps(cast.Destination))
        {
            caster.Notice = CombatNotice.GateBlocked;
            return;
        }
        caster.Notice = construction.CompleteGate(caster.PublicId, cast.Slot, cast.Origin, cast.Destination);
        if (caster.Notice != CombatNotice.GateOpened)
            return;
        caster.Mana -= GateRules.Mana;
        caster.NextGate = now + GateRules.CooldownMilliseconds;
        gates.Add(new OpenGate(caster.PublicId, cast.Slot, cast.Origin, cast.Destination, now + GateRules.OpenMilliseconds));
        TrainCombatSkill(caster, CombatSkill.Magery);
    }

    private bool GateOverlaps(TravelPoint point) => NearestGate(point, GateRules.UseRadius * 2) is not null;

    private TravelPoint? VisibleGate(TravelPoint point) => NearestGate(point, 22)?.Here;

    private (int Index, TravelPoint Here, TravelPoint There)? NearestGate(TravelPoint point, float reach)
    {
        (int, TravelPoint, TravelPoint)? nearest = null;
        var distance = reach * reach;
        var from = ToVector(point);
        for (var i = 0; i < gates.Count; i++)
        {
            var gate = gates[i];
            var origin = Vector3.DistanceSquared(from, ToVector(gate.Origin));
            var destination = Vector3.DistanceSquared(from, ToVector(gate.Destination));
            var near = Math.Min(origin, destination);
            if (near >= distance)
                continue;
            distance = near;
            nearest = origin <= destination ? (i, gate.Origin, gate.Destination) : (i, gate.Destination, gate.Origin);
        }
        return nearest;
    }

    private void UseGate(Fighter traveler, long now)
    {
        if (traveler.Recall is not null || traveler.CastAt > 0 || now < traveler.ReadyAt)
            return;
        if (NearestGate(Location(traveler.Pose), GateRules.UseRadius) is not { } endpoint)
        {
            traveler.Notice = CombatNotice.GateMissing;
            return;
        }
        var gate = gates[endpoint.Index];
        if (!construction.GateStillOpen(gate.Owner, gate.MarkSlot, gate.Origin, gate.Destination))
        {
            gates.RemoveAt(endpoint.Index);
            traveler.Notice = CombatNotice.GateBlocked;
            return;
        }
        traveler.Relocation = endpoint.There;
        traveler.Pose = traveler.Pose with { X = endpoint.There.X, Y = endpoint.There.Y, Z = endpoint.There.Z };
        traveler.ReadyAt = now + 500;
        traveler.Notice = CombatNotice.GateTraversed;
    }
}

internal sealed partial class ConstructionStore
{
    public CombatNotice LearnGate(Guid id)
    {
        lock (gate)
        {
            var profile = Profile(id);
            if (profile.KnowsGate || profile.GateScrolls == 0)
                return CombatNotice.GateLocked;
            return ReplaceProfile(profile with { KnowsGate = true, GateScrolls = (byte)(profile.GateScrolls - 1) })
                ? CombatNotice.GateLearned : CombatNotice.TravelSaveFailed;
        }
    }

    public (CombatNotice Notice, TravelPoint? Destination) CheckGate(Guid id, int slot, TravelPoint origin)
    {
        lock (gate)
        {
            var profile = Profile(id);
            if (!profile.KnowsGate)
                return (CombatNotice.GateLocked, null);
            if (profile.Marks[slot] is not { } destination)
                return (CombatNotice.MarkMissing, null);
            if (!CanLand(origin) || !CanLand(destination) || DistanceSquared(origin, destination) < 16)
                return (CombatNotice.GateBlocked, null);
            if (profile.RuneDust == 0 || (profile.Survival ?? EmptyPack).Branches == 0)
                return (CombatNotice.GateNeedsReagents, null);
            return (CombatNotice.GateCasting, destination);
        }
    }

    public CombatNotice CompleteGate(Guid id, int slot, TravelPoint origin, TravelPoint expected)
    {
        lock (gate)
        {
            if (!GateStillOpen(id, slot, origin, expected))
                return CombatNotice.GateBlocked;
            var profile = Profile(id);
            var pack = profile.Survival ?? EmptyPack;
            if (profile.RuneDust == 0 || pack.Branches == 0)
                return CombatNotice.GateNeedsReagents;
            return ReplaceProfile(profile with { RuneDust = (byte)(profile.RuneDust - 1),
                Survival = pack with { Branches = (byte)(pack.Branches - 1) } })
                ? CombatNotice.GateOpened : CombatNotice.TravelSaveFailed;
        }
    }

    public bool GateStillOpen(Guid id, int slot, TravelPoint origin, TravelPoint destination)
    {
        lock (gate)
            return Profile(id).Marks[slot] == destination && CanLand(origin) && CanLand(destination);
    }
}
