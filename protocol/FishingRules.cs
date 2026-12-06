using System.Numerics;

namespace Lostshard.Protocol;

public enum FishingPhase : byte { None, Waiting, Bite }
public readonly record struct OutdoorStatus(byte Archery, FishingPhase Fishing, TravelPoint? Float, CreatureKind? Companion);

public static class FishingRules
{
    public static TravelPoint? FindCastSpot(PlayerPose pose)
    {
        var eye = CombatAim.Eye(pose);
        var look = CombatAim.Forward(pose);
        if (look.Y >= -0.03f || eye.Y <= WorldTerrain.WaterLevel || (pose.Flags & PlayerPose.Swimming) != 0)
            return null;
        var reach = ((float)WorldTerrain.WaterLevel - eye.Y) / look.Y;
        if (reach is < 1.0f or > 8.0f)
            return null;
        var hit = eye + look * reach;
        var point = new TravelPoint(hit.X, (float)WorldTerrain.WaterLevel, hit.Z);
        return point.IsValid && WorldTerrain.IsWaterAt(hit.X, hit.Y - 0.04, hit.Z) ? point : null;
    }

    public static Vector3 Position(TravelPoint point) => new(point.X, point.Y, point.Z);
}
