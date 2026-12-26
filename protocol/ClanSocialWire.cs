using System.Buffers.Binary;

using System.Text.Json;



namespace Lostshard.Protocol;



public enum ClanSocialAction : byte { Read, Speak, Rally, ToggleRally, ReadPublic, SpeakPublic, ReadNames }

public enum ClanSocialResult : byte { Ready, NoSession, NoClan, Sent, InvalidText, TooFast, Unavailable,

    Busy, NoMana, NoDust, Blocked, Casting, RallyEnabled, RallyDisabled }

public sealed record ClanSocialQuery(Guid Identity, ClanSocialAction Action, string Alias,

    string? Text = null, Guid Target = default);

public sealed record ClanMate(Guid Id, string Name, bool AcceptsRally);

public sealed record ClanLine(long Sequence, string Speaker, string Text);

public sealed record ClanSocialSnapshot(ClanSocialResult Result, Guid ClanId, bool AcceptsRally,

    ClanMate[] Mates, ClanLine[] Messages)
{
    public string? CharacterName { get; init; }
}



public static class ClanSocialWire

{

    public const byte Command = 9;

    public const int MessageLimit = 120;

    private const int RequestLimit = 1024;

    private const int ReplyLimit = 16 * 1024;



    public static async Task<ClanSocialSnapshot> RequestAsync(ClanSocialQuery query, ServerTarget? server = null)

    {

        using var timeout = new CancellationTokenSource(Handshake.Timeout);

        var token = timeout.Token;

        using var connection = await GameConnection.ConnectAsync(server, token);

        var stream = connection.Stream;

        await stream.WriteAsync(new byte[] { Handshake.Version }, token);

        var accepted = new byte[1];

        await stream.ReadExactlyAsync(accepted, token);

        if (accepted[0] != Handshake.Accepted)

            throw new IOException("Incompatible server protocol.");

        await stream.WriteAsync(new byte[] { Command }, token);

        await WriteAsync(stream, query, RequestLimit, token);

        return await ReadAsync<ClanSocialSnapshot>(stream, ReplyLimit, token);

    }



    public static async Task ServeAsync(Stream stream, Func<ClanSocialQuery, ClanSocialSnapshot> resolve,

        CancellationToken token)

    {

        var query = await ReadAsync<ClanSocialQuery>(stream, RequestLimit, token);

        await WriteAsync(stream, resolve(query), ReplyLimit, token);

    }



    private static async Task<T> ReadAsync<T>(Stream stream, int limit, CancellationToken token)

    {

        var lengthBytes = new byte[4];

        await stream.ReadExactlyAsync(lengthBytes, token);

        var size = BinaryPrimitives.ReadInt32LittleEndian(lengthBytes);

        if (size <= 0 || size > limit)

            throw new IOException("Invalid clan message length.");

        var payload = new byte[size];

        await stream.ReadExactlyAsync(payload, token);

        try

        {

            return JsonSerializer.Deserialize<T>(payload) ?? throw new IOException("Empty clan message.");

        }

        catch (JsonException error)

        {

            throw new IOException("Invalid clan message.", error);

        }

    }



    private static async Task WriteAsync<T>(Stream stream, T body, int limit, CancellationToken token)

    {

        var data = JsonSerializer.SerializeToUtf8Bytes(body);

        if (data.Length > limit)

            throw new IOException("Clan message exceeds the network limit.");

        var buffer = new byte[data.Length + 4];

        BinaryPrimitives.WriteInt32LittleEndian(buffer, data.Length);

        data.CopyTo(buffer.AsSpan(4));

        await stream.WriteAsync(buffer, token);

    }

}
