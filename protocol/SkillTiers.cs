namespace Lostshard.Protocol;

public static class SkillTiers
{
    public const int PointsPerTier = 5;
    public const int MaximumTier = 4;

    public static int Tier(int points) => Math.Clamp(points / PointsPerTier, 0, MaximumTier);
    public static int Level(int points) => Math.Clamp(points * 5, 0, 100);

    public static double SwordBleedChance(int points) => Bleed[Tier(points)];
    public static double FistStunChance(int points) => Stun[Tier(points)];
    public static double ArrowPierceChance(int points) => Pierce[Tier(points)];
    public static double ArrowKnockbackChance(int points) => Knockback[Tier(points)];
    public static int AxeDamageBonus(int points) => AxeBonus[Tier(points)];
    public static double BonusTimberChance(int points) => TimberBonus[Tier(points)];
    public static double BonusOreChance(int points) => Tier(points) * 0.08;
    public static int FishPerCatch(int points) => Tier(points) >= 2 ? 2 : 1;
    public static int TamingBerryCost(int points) => Tier(points) >= 2 ? 1 : 2;
    public static int FishingBiteWindow(int points) => 1800 + Level(points) * 5;

    private static readonly double[] Bleed = [0, 0.05, 0.10, 0.15, 0.225];
    private static readonly double[] Stun = [0, 0.05, 0.10, 0.125, 0.15];
    private static readonly double[] Pierce = [0, 0.05, 0.075, 0.10, 0.15];
    private static readonly double[] Knockback = [0, 0.07, 0.10, 0.15, 0.20];
    private static readonly int[] AxeBonus = [0, 0, 3, 4, 5];
    private static readonly double[] TimberBonus = [0, 0.15, 0.30, 0.45, 0.65];
}
