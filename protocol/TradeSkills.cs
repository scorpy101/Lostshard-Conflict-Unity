namespace Lostshard.Protocol;

public readonly record struct TradeSkills(byte Blacksmithy, byte Survivalism, byte Fishing = 0, byte Taming = 0)
{
    public static byte Gain(byte points) => (byte)Math.Min(20, points + 1);
}
