using System.Numerics;

namespace Lostshard.Protocol;

public static class CombatAim
{
    public const float HandReach = 2.6f, SwordReach = 3.0f, ToolReach = 2.85f, ToolRadius = 0.73f;

    public static Vector3 Eye(PlayerPose pose) => new(pose.X, pose.Y + pose.EyeHeight, pose.Z);

    public static Vector3 Forward(PlayerPose pose)
    {
        var horizontal = MathF.Cos(pose.Pitch);
        return new Vector3(MathF.Sin(pose.Yaw) * horizontal, MathF.Sin(pose.Pitch), MathF.Cos(pose.Yaw) * horizontal);
    }

    public static float WildlifeRadius(CreatureKind kind, float attackRadius) =>
        HuntRules.IsPassive(kind) ? Math.Min(0.52f, attackRadius) : attackRadius;

    public static float HitWildlife(Vector3 origin, Vector3 direction, Vector3 feet, CreatureKind kind, float attackRadius)
    {
        var bodyRadius = HuntRules.BodyRadius(kind);
        return HitCapsule(origin, direction, feet + Vector3.UnitY * bodyRadius,
            feet + Vector3.UnitY * (HuntRules.BodyHeight(kind) - bodyRadius),
            Math.Max(bodyRadius, WildlifeRadius(kind, attackRadius)));
    }

    public static float HitCapsule(Vector3 origin, Vector3 direction, Vector3 from, Vector3 to, float radius)
    {
        var closest = Math.Min(HitSphere(origin, direction, from, radius), HitSphere(origin, direction, to, radius));
        var axis = to - from;
        var length = axis.Length();
        if (length < .0001f) return closest;
        axis /= length;
        var offset = origin - from;
        var axial = Vector3.Dot(offset, axis);
        var perpendicular = offset - axis * axial;
        var ray = direction - axis * Vector3.Dot(direction, axis);
        var a = ray.LengthSquared();
        var b = Vector3.Dot(perpendicular, ray);
        var c = perpendicular.LengthSquared() - radius * radius;
        if (c <= 0 && axial >= 0 && axial <= length) return 0;
        var discriminant = b * b - a * c;
        if (a < .000001f || discriminant < 0) return closest;
        var hit = (-b - MathF.Sqrt(discriminant)) / a;
        var height = axial + hit * Vector3.Dot(direction, axis);
        return hit >= 0 && height >= 0 && height <= length ? Math.Min(closest, hit) : closest;
    }


    public static float FirstWater(Vector3 source, Vector3 direction, float reach)
    {
        if (source.Y > WorldTerrain.WaterLevel && direction.Y >= 0)
            return reach;
        var start = direction.Y < 0
            ? Math.Max(0, (float)((WorldTerrain.WaterLevel - source.Y) / direction.Y))
            : 0;
        for (var distance = start; distance < reach; distance += 0.12f)
        {
            var point = source + distance * direction;
            if (WorldTerrain.IsWaterAt(point.X, point.Y, point.Z))
                return distance;
        }
        return reach;
    }

    public static float HitSphere(Vector3 origin, Vector3 direction, Vector3 center, float radius)
    {
        var offset = center - origin;
        var along = Vector3.Dot(offset, direction);
        var discriminant = radius * radius - (offset.LengthSquared() - along * along);
        if (discriminant < 0)
            return float.PositiveInfinity;
        var depth = MathF.Sqrt(discriminant);
        return along + depth < 0 ? float.PositiveInfinity : Math.Max(0, along - depth);
    }

    public static float HitAdventurer(Vector3 origin, Vector3 direction, PlayerPose target, float reachPadding)
    {
        var feet = new Vector3(target.X, target.Y, target.Z);
        var crouched = (target.Flags & PlayerPose.Crouching) != 0;
        var torso = feet + Vector3.UnitY * (crouched ? 0.61f : 0.76f);
        var head = feet + Vector3.UnitY * (crouched ? 0.96f : 1.27f);
        var knees = feet + Vector3.UnitY * 0.38f;
        return Math.Min(HitSphere(origin, direction, torso, 0.38f + reachPadding),
            Math.Min(HitSphere(origin, direction, head, 0.30f + reachPadding),
                HitSphere(origin, direction, knees, 0.30f + reachPadding)));
    }
}
