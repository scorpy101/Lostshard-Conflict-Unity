namespace Lostshard.Protocol;

public enum RuinPhase : byte { Lurking, Pursuing, Windup, Recovery, Fallen }

public sealed class RuinExpedition
{
    public const int UpgradePrice = 12;
    public const int MaxVitality = 100;
    public static int Bounty => UpgradePrice;
    public RuinPhase Phase { get; private set; }
    public int Health { get; private set; } = HuntRules.MaxHealth(CreatureKind.Cragwolf);
    public int Vitality { get; private set; } = MaxVitality;
    public float X { get; private set; }
    public float Z { get; private set; }
    public float Heading { get; private set; }
    private float deadline;
    private float lastStrike = -1;
    private readonly float homeX;
    private readonly float homeZ;

    public RuinExpedition(float homeX, float homeZ)
    {
        X = this.homeX = homeX;
        Z = this.homeZ = homeZ;
    }

    public bool Strike(float x, float z, float heading, bool iron, float now)
    {
        if (Phase == RuinPhase.Fallen || now < lastStrike + 0.47f)
            return false;
        lastStrike = now;
        var dx = X - x;
        var dz = Z - z;
        var distance = MathF.Sqrt(dx * dx + dz * dz);
        if (distance > 2.7f || dx * MathF.Sin(heading) + dz * MathF.Cos(heading) < distance * 0.52f)
            return false;
        Health = Math.Max(0, Health - (iron ? 23 : 16));
        if (Health == 0)
            Phase = RuinPhase.Fallen;
        return true;
    }

    public bool Tick(float x, float z, float seconds, float elapsed)
    {
        if (Phase == RuinPhase.Fallen || Vitality == 0)
            return false;
        var dx = x - X;
        var dz = z - Z;
        var distance = MathF.Sqrt(dx * dx + dz * dz);
        var range = (x - homeX) * (x - homeX) + (z - homeZ) * (z - homeZ);
        if (range > 18 * 18)
        {
            Phase = RuinPhase.Lurking;
            Approach(homeX - X, homeZ - Z, seconds);
            return false;
        }
        if (Phase == RuinPhase.Windup)
        {
            if (elapsed < deadline)
                return false;
            Phase = RuinPhase.Recovery;
            deadline = elapsed + 1.15f;
            if (distance > 2.2f || dx * MathF.Sin(Heading) + dz * MathF.Cos(Heading) < distance * 0.62f)
                return false;
            Vitality = Math.Max(0, Vitality - 27);
            return true;
        }
        if (Phase == RuinPhase.Recovery && elapsed < deadline)
            return false;
        if (distance < 2.05f)
        {
            Heading = MathF.Atan2(dx, dz);
            Phase = RuinPhase.Windup;
            deadline = elapsed + 0.72f;
        }
        else if (distance < 11 || Phase is RuinPhase.Pursuing or RuinPhase.Recovery)
        {
            Phase = RuinPhase.Pursuing;
            Approach(dx, dz, seconds);
        }
        return false;
    }

    public bool LootInReach(float x, float z) => Phase == RuinPhase.Fallen &&
        (x - X) * (x - X) + (z - Z) * (z - Z) <= HuntRules.LootRadius * HuntRules.LootRadius;

    private void Approach(float dx, float dz, float dt)
    {
        var distance = MathF.Sqrt(dx * dx + dz * dz);
        if (distance < 0.02f)
            return;
        Heading = MathF.Atan2(dx, dz);
        var movement = Math.Min(distance, dt * 2.85f) / distance;
        X += dx * movement;
        Z += dz * movement;
    }
}
