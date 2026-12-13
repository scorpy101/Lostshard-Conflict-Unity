using System.Numerics;
using Lostshard.Protocol;

internal sealed partial class PresenceRoster
{
    private const int RecallMana = 25;
    private const int RecallCastTime = 1750;
    private const int RecallCooldown = 8000;

    private void ApplyTravelIntent(Fighter fighter, CombatIntent intent, long now)
    {
        if (fighter.Recall is not null || fighter.CastAt > 0 || fighter.DodgingUntil > now)
            return;

        var point = Location(fighter.Pose);
        if (intent is >= CombatIntent.Mark1 and <= CombatIntent.Mark3)
        {
            fighter.Notice = (fighter.Pose.Flags & PlayerPose.Airborne) != 0
                ? CombatNotice.MarkBlocked
                : construction.SaveMark(fighter.PublicId, (int)intent - (int)CombatIntent.Mark1, point);
            return;
        }
        if (intent == CombatIntent.Cleanse)
        {
            fighter.Notice = construction.CleanseMarks(fighter.PublicId, point);
            return;
        }

        if (now < fighter.NextRecall)
        {
            fighter.Notice = CombatNotice.RecallCooldown;
            return;
        }
        if (fighter.Mana < RecallMana)
        {
            fighter.Notice = CombatNotice.NeedMana;
            return;
        }
        var slot = (int)intent - (int)CombatIntent.Recall1;
        var (notice, destination) = construction.CheckRecall(fighter.PublicId, slot);
        fighter.Notice = notice;
        if (destination.HasValue)
            fighter.Recall = new RecallCast(slot, point, destination.Value, now + RecallCastTime);
    }

    private void AdvanceRecall(Fighter fighter, long now)
    {
        if (fighter.Recall is not { } recall)
            return;

        if (Vector3.DistanceSquared(Position(fighter.Pose), ToVector(recall.Origin)) > 0.6f * 0.6f ||
            (fighter.Pose.Flags & PlayerPose.Airborne) != 0)
        {
            fighter.Recall = null;
            fighter.Notice = CombatNotice.RecallInterrupted;
            return;
        }
        if (now < recall.ReadyAt)
            return;

        fighter.Recall = null;
        if (recall.Gate)
        {
            FinishGate(fighter, recall, now);
            return;
        }
        fighter.Notice = construction.CompleteRecall(fighter.PublicId, recall.Slot, recall.Destination);
        if (fighter.Notice != CombatNotice.Recalled)
            return;

        fighter.Mana -= RecallMana;
        fighter.NextRecall = now + RecallCooldown;
        fighter.Relocation = recall.Destination;
        fighter.Pose = fighter.Pose with { X = recall.Destination.X, Y = recall.Destination.Y, Z = recall.Destination.Z };
    }

    private void CastLight(Fighter fighter, long now)
    {
        if (now < fighter.LightUntil)
        {
            fighter.Notice = CombatNotice.LightCooldown;
            return;
        }
        if (fighter.Mana < 5)
        {
            fighter.Notice = CombatNotice.NeedMana;
            return;
        }
        fighter.Notice = construction.SpendLightReagent(fighter.PublicId);
        if (fighter.Notice != CombatNotice.LightCast)
            return;
        fighter.Mana -= 5;
        fighter.LightUntil = now + 10_000;
        TrainCombatSkill(fighter, CombatSkill.Magery);
    }

    private void CastTeleport(Fighter fighter, long now)
    {
        if (fighter.Mana < 10)
        {
            fighter.Notice = CombatNotice.NeedMana;
            return;
        }
        var (notice, destination) = construction.Teleport(fighter.PublicId, fighter.Pose);
        fighter.Notice = notice;
        if (destination is not { } point)
            return;
        fighter.Mana -= 10;
        fighter.ReadyAt = now + 900;
        fighter.Relocation = point;
        fighter.Pose = fighter.Pose with { X = point.X, Y = point.Y, Z = point.Z };
    }

    private void UseChaosStair(Fighter fighter, long now)
    {
        var location = Location(fighter.Pose);
        if (ChaosCavern.TryPassage(location, out var passage, out _) && construction.ValidOperatorDestination(passage))
        {
            Move(passage, passage.Y < 0);
            return;
        }
        fighter.Notice = CombatNotice.ChaosStairRequired;

        void Move(TravelPoint destination, bool goingDown)
        {
            fighter.Notice = goingDown ? CombatNotice.ChaosHallEntered : CombatNotice.ChaosHallLeft;
            fighter.ReadyAt = now + 450;
            fighter.Relocation = destination;
            fighter.Pose = fighter.Pose with { X = destination.X, Y = destination.Y, Z = destination.Z };
        }
    }

    private void UsePublicCrossing(Fighter fighter, long now)
    {
        var origin = Location(fighter.Pose);
        if (PublicCrossing.At(origin) is not { } crossing || (fighter.Pose.Flags & PlayerPose.Airborne) != 0)
        {
            fighter.Notice = CombatNotice.PublicCrossingMissing;
            return;
        }
        var destination = crossing.Underground ? PublicCrossing.Order.Arrival : PublicCrossing.Chaos.Arrival;
        if (!construction.ValidOperatorDestination(destination))
        {
            fighter.Notice = CombatNotice.PublicCrossingBlocked;
            return;
        }
        fighter.Relocation = destination;
        fighter.Pose = fighter.Pose with { X = destination.X, Y = destination.Y, Z = destination.Z };
        fighter.ReadyAt = now + 950;
        fighter.Notice = CombatNotice.PublicCrossingUsed;
    }

    private static TravelPoint Location(PlayerPose pose) => new(pose.X, pose.Y, pose.Z);
    private static Vector3 ToVector(TravelPoint point) => new(point.X, point.Y, point.Z);

    private readonly record struct RecallCast(int Slot, TravelPoint Origin, TravelPoint Destination, long ReadyAt, bool Gate = false);
}
