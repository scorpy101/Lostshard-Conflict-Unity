using System.Numerics;
using Lostshard.Protocol;

internal sealed partial class PresenceRoster
{
    private readonly record struct CastLine(TravelPoint Float, Vector3 Origin, long BitesAt, long ExpiresAt);

    private void ShootBow(Fighter fighter, long now)
    {
        if (fighter.Pose.Held != EquipmentLook.Bow || fighter.Stamina < 11)
            return;
        fighter.Notice = construction.SpendArrow(fighter.PublicId);
        if (fighter.Notice != CombatNotice.ArrowFired)
            return;
        fighter.Stamina -= 11;
        fighter.ReadyAt = now + 640;
        if (Hit(fighter, now, 23f, 0.45f, 14 + fighter.Skills.Archery / 2, CombatNotice.ArrowHit))
            TrainCombatSkill(fighter, CombatSkill.Archery);
    }

    private void Fish(Fighter fighter, long now)
    {
        if (fighter.Pose.Held != EquipmentLook.FishingRod || !construction.OwnsTool(fighter.PublicId, ToolsOwned.FishingRod))
            return;
        if (fighter.Line is { } cast)
        {
            fighter.Line = null;
            fighter.Notice = now >= cast.BitesAt && now < cast.ExpiresAt
                ? construction.CatchFish(fighter.PublicId) : CombatNotice.FishMissed;
            return;
        }

        var spot = FishingRules.FindCastSpot(fighter.Pose);
        var eye = CombatAim.Eye(fighter.Pose);
        if (spot is not { } water)
        {
            fighter.Notice = CombatNotice.FishingNeedsWater;
            return;
        }
        var delta = FishingRules.Position(water) - eye;
        var reach = delta.Length();
        if (construction.BlocksSight(eye, delta / reach, reach - 0.07f))
        {
            fighter.Notice = CombatNotice.FishingNeedsWater;
            return;
        }
        var skill = construction.ReadTradeSkills(fighter.PublicId).Fishing;
        var bite = now + Random.Shared.Next(1900, 3900);
        fighter.Line = new CastLine(water, Position(fighter.Pose), bite, bite + SkillTiers.FishingBiteWindow(skill));
        fighter.Notice = CombatNotice.FishingCast;
    }

    private void Tame(Fighter fighter, long now)
    {
        if (fighter.Companion is not null)
        {
            fighter.Notice = CombatNotice.AlreadyHasCompanion;
            return;
        }
        if ((fighter.Pose.Flags & PlayerPose.Crouching) == 0 || fighter.Pose.Held != EquipmentLook.Berries)
        {
            fighter.Notice = CombatNotice.TameNeedsAnimal;
            return;
        }
        var eye = CombatAim.Eye(fighter.Pose);
        var direction = CombatAim.Forward(fighter.Pose);
        Wildlife? target = null;
        var nearest = 3.2f;
        foreach (var animal in wildlife)
        {
            if (animal.Health <= 0 || !HuntRules.IsPassive(animal.Kind))
                continue;
            var along = CombatAim.HitSphere(eye, direction, animal.Location + Vector3.UnitY * animal.AimHeight, 0.49f);
            if (along >= nearest || construction.BlocksSight(eye, direction, along))
                continue;
            nearest = along;
            target = animal;
        }
        if (target is null)
        {
            fighter.Notice = CombatNotice.TameNeedsAnimal;
            return;
        }
        fighter.Notice = construction.AdoptCompanion(fighter.PublicId, target.Kind);
        if (fighter.Notice != CombatNotice.CreatureTamed)
            return;
        fighter.Companion = target.Kind;
        fighter.CompanionPosition = target.Location;
        target.Mode = CreatureMode.Hidden;
        target.Health = 0;
        target.TransitionAt = now + 65_000;
    }

    private void UpdateOutdoor(Fighter fighter, long now, float seconds)
    {
        var player = Position(fighter.Pose);
        if (fighter.Line is { } line && (fighter.Health <= 0 || now >= line.ExpiresAt ||
            fighter.Pose.Held != EquipmentLook.FishingRod || Vector3.DistanceSquared(player, line.Origin) > 2.25f ||
            fighter.Relocation.HasValue))
        {
            fighter.Line = null;
            if (now >= line.ExpiresAt && fighter.Notice == CombatNotice.None)
                fighter.Notice = CombatNotice.FishMissed;
        }
        if (fighter.Companion is null || fighter.Health <= 0 || seconds <= 0)
            return;
        var side = new Vector3(MathF.Cos(fighter.Pose.Yaw), 0, -MathF.Sin(fighter.Pose.Yaw));
        var tail = new Vector3(-MathF.Sin(fighter.Pose.Yaw), 0, -MathF.Cos(fighter.Pose.Yaw));
        var desired = player + tail * 1.25f + side * 0.85f;
        var position = fighter.CompanionPosition;
        var offset = desired - position;
        offset.Y = 0;
        var distance = offset.Length();
        var relocate = Vector3.DistanceSquared(player, position) > 36 || fighter.Relocation.HasValue;
        fighter.CompanionMoving = !relocate && distance > 0.65f;
        if (!fighter.CompanionMoving && !relocate)
            return;
        var next = relocate ? desired : position + offset * Math.Min(1, seconds * 4.9f / distance);
        var ceiling = Math.Max(player.Y, position.Y) + 0.52f;
        next.Y = ChaosStairs.TryFloor(next.X, next.Z, ceiling, out var stairs) ? (float)stairs :
            player.Y < -1 && ChaosCavern.Contains(next.X, next.Z) ? (float)ChaosCavern.Floor :
            (float)WorldTerrain.GroundAt(next.X, next.Z);
        if (!construction.ValidOperatorDestination(new TravelPoint(next.X, next.Y, next.Z)))
        {
            if (!relocate)
                return;
            next = player;
        }
        fighter.CompanionPosition = next;
        if (distance > 0.01)
            fighter.CompanionYaw = MathF.Atan2(offset.X, offset.Z);
    }

    private static OutdoorStatus OutdoorFor(Fighter fighter, long now) =>
        new(fighter.Skills.Archery, fighter.Line is not { } cast ? FishingPhase.None :
            now >= cast.BitesAt ? FishingPhase.Bite : FishingPhase.Waiting, fighter.Line?.Float, fighter.Companion);
}

internal sealed partial class ConstructionStore
{
    public CombatNotice SpendArrow(Guid player)
    {
        lock (gate)
        {
            var profile = Profile(player);
            var pack = profile.Survival ?? EmptyPack;
            if ((pack.Tools & ToolsOwned.Bow) == 0 || pack.Arrows == 0)
                return CombatNotice.NeedArrows;
            return ReplaceProfile(profile with { Survival = pack with { Arrows = (byte)(pack.Arrows - 1) } })
                ? CombatNotice.ArrowFired : CombatNotice.TravelSaveFailed;
        }
    }

    public CombatNotice CatchFish(Guid player)
    {
        lock (gate)
        {
            var profile = Profile(player);
            var pack = profile.Survival ?? EmptyPack;
            if ((pack.Tools & ToolsOwned.FishingRod) == 0)
                return CombatNotice.FishMissed;
            if (pack.RawFish >= MaterialLimit)
                return CombatNotice.PackFull;
            var skills = profile.TradeSkills;
            var caught = SkillTiers.FishPerCatch(skills.Fishing);
            return ReplaceProfile(profile with
            {
                Survival = pack with { RawFish = (byte)Math.Min(MaterialLimit, pack.RawFish + caught) },
                TradeSkills = skills with { Fishing = TradeSkills.Gain(skills.Fishing) }
            }) ? CombatNotice.FishCaught : CombatNotice.TravelSaveFailed;
        }
    }

    public CreatureKind? Companion(Guid player)
    {
        lock (gate)
            return Profile(player).Companion;
    }

    public CombatNotice AdoptCompanion(Guid player, CreatureKind? kind)
    {
        lock (gate)
        {
            var profile = Profile(player);
            if (kind is null)
            {
                if (profile.Companion is null)
                    return CombatNotice.TameNeedsAnimal;
                return ReplaceProfile(profile with { Companion = null })
                    ? CombatNotice.CompanionReleased : CombatNotice.TravelSaveFailed;
            }
            if (profile.Companion is not null)
                return CombatNotice.AlreadyHasCompanion;
            var pack = profile.Survival ?? EmptyPack;
            var skills = profile.TradeSkills;
            var berries = SkillTiers.TamingBerryCost(skills.Taming);
            if (pack.Berries < berries)
                return CombatNotice.TameNeedsBerries;
            return ReplaceProfile(profile with
            {
                Survival = pack with { Berries = (byte)(pack.Berries - berries) },
                TradeSkills = skills with { Taming = TradeSkills.Gain(skills.Taming) },
                Companion = kind
            }) ? CombatNotice.CreatureTamed : CombatNotice.TravelSaveFailed;
        }
    }
}
