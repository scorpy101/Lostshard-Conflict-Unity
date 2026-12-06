using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;

namespace Lostshard.Protocol;

public sealed class ServerTarget
{
    internal const int InvitePartSize = 32;
    internal static readonly SslProtocols LanProtocols = SslProtocols.Tls12 | SslProtocols.Tls13;
    public static ServerTarget Local { get; } = new(IPAddress.Loopback, null, null);

    private ServerTarget(IPAddress address, byte[]? fingerprint, byte[]? key, int? port = null)
    {
        Address = address;
        Fingerprint = fingerprint;
        Key = key;
        Port = port;
    }

    public static ServerTarget Solo(int port) => port is > 0 and <= 65535
        ? new(IPAddress.Loopback, null, null, port)
        : throw new ArgumentOutOfRangeException(nameof(port));

    public IPAddress Address { get; }
    public bool IsSolo => Port.HasValue && !IsLanInvite;
    internal int? Port { get; }
    public bool IsLanInvite => Key is not null;
    internal byte[]? Fingerprint { get; }
    internal byte[]? Key { get; }

    public static bool TryInvite(string address, string invitation, out ServerTarget? target, int? port = null)
    {
        target = null;
        if (!IPAddress.TryParse(address.Trim(), out var ip) || !IsPrivateAddress(ip))
            return false;
        var code = invitation.Trim();
        if (code.Length != 86 || code.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('-' or '_')))
            return false;
        var bytes = new byte[InvitePartSize * 2];
        if (!Convert.TryFromBase64String(code.Replace('-', '+').Replace('_', '/') + "==", bytes, out var size) ||
            size != bytes.Length)
            return false;
        target = new ServerTarget(ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip, bytes[..InvitePartSize], bytes[InvitePartSize..], port);
        return true;
    }

    public static string MakeInvitation(byte[] fingerprint, byte[] key)
    {
        if (fingerprint.Length != InvitePartSize || key.Length != InvitePartSize)
            throw new ArgumentException("Invalid invite data.");
        var data = new byte[InvitePartSize * 2];
        fingerprint.CopyTo(data, 0);
        key.CopyTo(data, InvitePartSize);
        return Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    public static bool IsPrivateAddress(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6)
            ip = ip.MapToIPv4();
        if (ip.AddressFamily != AddressFamily.InterNetwork)
            return false;
        var octets = ip.GetAddressBytes();
        return IPAddress.IsLoopback(ip) || octets[0] == 10 ||
            octets[0] == 172 && octets[1] is >= 16 and <= 31 ||
            octets[0] == 192 && octets[1] == 168 ||
            octets[0] == 169 && octets[1] == 254;
    }
}

public sealed class GameConnection : IDisposable
{
    private readonly TcpClient socket;
    public Stream Stream { get; }

    private GameConnection(TcpClient socket, Stream stream)
    {
        this.socket = socket;
        Stream = stream;
    }

    public static async Task<GameConnection> ConnectAsync(ServerTarget? address, CancellationToken token)
    {
        var target = address ?? ServerTarget.Local;
        var client = new TcpClient(AddressFamily.InterNetwork) { NoDelay = true };
        Stream? stream = null;
        try
        {
            await client.ConnectAsync(target.Address, target.Port ?? Handshake.Port, token);
            stream = client.GetStream();
            if (target.IsLanInvite)
            {
                var secure = new SslStream(stream, leaveInnerStreamOpen: false, (_, certificate, _, _) =>
                    certificate is not null && CryptographicOperations.FixedTimeEquals(
                        SHA256.HashData(certificate.GetRawCertData()), target.Fingerprint!));
                stream = secure;
                await secure.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
                {
                    TargetHost = "Lostshard private host",
                    EnabledSslProtocols = ServerTarget.LanProtocols
                }, token);
                await stream.WriteAsync(target.Key!, token);
                var response = new byte[1];
                await stream.ReadExactlyAsync(response, token);
                if (response[0] != Handshake.Accepted)
                    throw new IOException("The host rejected the invitation.");
            }

            return new GameConnection(client, stream);
        }
        catch (AuthenticationException error)
        {
            stream?.Dispose();
            client.Dispose();
            throw new IOException("The host certificate does not match this invitation.", error);
        }
        catch
        {
            stream?.Dispose();
            client.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        Stream.Dispose();
        socket.Dispose();
    }
}
