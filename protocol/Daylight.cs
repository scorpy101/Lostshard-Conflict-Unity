namespace Lostshard.Protocol;

public static class Daylight
{
    public const byte Noon = 64;
    public static byte Phase(DateTimeOffset now) =>
        (byte)(now.ToUnixTimeSeconds() % 1200 * 256 / 1200);

    public static double Brightness(byte phase) =>
        Math.Clamp(Math.Sin(phase * Math.Tau / 256) * 2 + 0.35, 0, 1);

    public static bool IsNight(byte phase) => phase is >= 145 and <= 244;
}
