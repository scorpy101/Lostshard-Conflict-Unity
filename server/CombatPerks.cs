using System.Numerics;
using Lostshard.Protocol;

internal sealed partial class PresenceRoster
{
    private bool RollPerk(double chance) => chance > 0 && (perkRoll?.Invoke() ?? Random.Shared.NextDouble()) < chance;

    private void ApplyImpactPerk(Fighter attacker, Fighter target, CombatNotice hit, long now)
    {
        if (target.Health <= 0 || target.Creative)
            return;
        switch (hit)
        {
            case CombatNotice.SwordHit when RollPerk(SkillTiers.SwordBleedChance(attacker.Skills.Swordsmanship)):
                target.BleedTicks = 3;
                target.NextBleed = now + 720;
                attacker.Notice = CombatNotice.BleedStarted;
                break;
            case CombatNotice.FistHit when RollPerk(SkillTiers.FistStunChance(attacker.Skills.Brawling)):
                target.StunnedUntil = Math.Max(target.StunnedUntil, now + 750);
                attacker.Notice = CombatNotice.FistStun;
                if (target.Notice == CombatNotice.Hit)
                    target.Notice = CombatNotice.Stunned;
                break;
            case CombatNotice.ArrowHit when RollPerk(SkillTiers.ArrowKnockbackChance(attacker.Skills.Archery)):
                var direction = Position(target.Pose) - Position(attacker.Pose);
                if ((target.Relocation is not null && !target.DamageKnockback) || construction.KnockbackLanding(target.Pose, direction) is not { } pushed)
                    return;
                target.Relocation = pushed;
                target.Pose = target.Pose with { X = pushed.X, Y = pushed.Y, Z = pushed.Z };
                if (attacker.Notice != CombatNotice.ArrowPierced)
                    attacker.Notice = CombatNotice.ArrowPushed;
                break;
        }
    }

    private static void TickBleed(Fighter target, long now)
    {
        if (target.BleedTicks == 0 || now < target.NextBleed)
            return;
        target.BleedTicks--;
        target.NextBleed = now + 720;
        if (target.Health <= 1 || target.Creative)
            return;
        target.Health = Math.Max(1, target.Health - 2);
        if (target.Notice == CombatNotice.None)
            target.Notice = CombatNotice.Bleeding;
    }
}

internal sealed partial class ConstructionStore
{
    internal bool WildlifeHomeClear(float x, float z)
    {
        lock (gate) return CanLand(new TravelPoint(x, (float)WorldTerrain.GroundAt(x, z), z));
    }

    internal TravelPoint? KnockbackLanding(PlayerPose pose, Vector3 direction, float distance = .93f)
    {
        direction.Y = 0;
        if (direction.LengthSquared() < 0.001f)
            return null;
        direction = Vector3.Normalize(direction);
        lock (gate)
        {
            var body = new Vector3(pose.X, pose.Y + 0.55f, pose.Z);
            foreach (var fraction in new[] { 1f, .7f, .4f })
            {
                var step = distance * fraction;
                if (BlocksSight(body, direction, step + .31f)) continue;
                var x = pose.X + direction.X * step;
                var z = pose.Z + direction.Z * step;
                var support = (float)DestinationSupport(new TravelPoint(x, pose.Y + 0.22f, z));
                var landing = new TravelPoint(x, support, z);
                if (Math.Abs(support - pose.Y) <= 0.36f && CanLand(landing)) return landing;
            }
            return null;
        }
    }
}
