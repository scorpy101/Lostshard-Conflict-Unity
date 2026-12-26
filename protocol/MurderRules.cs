namespace Lostshard.Protocol;

public readonly record struct MurderProgress(byte Count, bool PermanentRed, DateTimeOffset? DecayAt);

public static class MurderRules
{
    public const byte GrayThreshold = 5, RedThreshold = 10;
    public static MurderProgress Advance(MurderProgress value, DateTimeOffset utcNow)
    {
        var red = value.PermanentRed || value.Count >= RedThreshold;
        if (value.Count == 0) return new(0, red, null);
        if (value.DecayAt is not { } anchor) return new(value.Count, red, utcNow);
        var days = Math.Max(0, (utcNow - anchor).Ticks / TimeSpan.TicksPerDay);
        var count = (byte)Math.Max(0, value.Count - days);
        return new(count, red, count == 0 ? null : anchor.AddDays(days));
    }
    public static MurderProgress Add(MurderProgress value, DateTimeOffset utcNow)
    {
        value = Advance(value, utcNow);
        var count = (byte)Math.Min(byte.MaxValue, value.Count + 1);
        return new(count, value.PermanentRed || count >= RedThreshold, value.DecayAt ?? utcNow);
    }
    public static int Appearance(byte count, bool permanentRed) =>
        permanentRed || count >= RedThreshold ? 2 : count >= GrayThreshold ? 1 : 0;
}
