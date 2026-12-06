namespace Lostshard.Protocol;

public static class Handshake
{
    public const int DefaultPort = 26490;
    public static int Port { get; } = int.TryParse(Environment.GetEnvironmentVariable("LOSTSHARD_PORT"), out var port)
        && port is > 0 and <= 65535 ? port : DefaultPort;
    public const byte Version = 37;
    public const byte Accepted = 1;
    public const byte Incompatible = 0;
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
}
