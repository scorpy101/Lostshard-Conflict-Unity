using System.Text;

namespace Lostshard.Protocol;

public enum ClanRole : byte { None, Member, Leader }

public readonly record struct ClanStatus(ClanRole Role, string Name, string Invite, Guid HeadquartersOwner,
    byte Members, int BonusSeconds);
public readonly record struct HillStatus(string ActiveClan, string StreakClan, string Winner,
    byte Streak, int ClaimSeconds, bool OnHill, bool IsClaimant);

public static class ClanRules
{
    public const int NameBytes = 16;
    public const int MaxMembers = 12;
    public const int MaxClans = 64;
    public const int ClaimSeconds = 200;
    public const int ClaimsToWin = 3;
    public const int BetweenClaimsSeconds = 45;
    public const int BonusSeconds = 600;
    public const float HillX = -39.5f, HillZ = -20.5f;
    public const float HillRadius = 1.65f;

    public static bool ValidName(string? value) => value is { Length: >= 3 and <= NameBytes } &&
        value[0] != ' ' && value[^1] != ' ' &&
        value.All(c => char.IsAsciiLetterOrDigit(c) || c is ' ' or '-');

    public static string ReadName(ReadOnlySpan<byte> buffer)
    {
        var end = buffer.IndexOf((byte)0);
        return Encoding.ASCII.GetString(end < 0 ? buffer : buffer[..end]);
    }

    public static void WriteName(Span<byte> buffer, string value)
    {
        var count = Math.Min(value.Length, buffer.Length);
        for (var i = 0; i < count; i++)
            buffer[i] = value[i] <= 127 ? (byte)value[i] : (byte)'?';
    }

    public static bool AtHill(float x, float y, float z) =>
        WorldSites.Within(x, z, HillX, HillZ, HillRadius) &&
        Math.Abs(y - WorldTerrain.GroundAt(HillX, HillZ)) < 0.65f;
}
