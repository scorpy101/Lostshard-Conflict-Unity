using System.Net;
using System.Net.Sockets;
using Lostshard.Protocol;

using var client = new TcpClient();
using var timeout = new CancellationTokenSource(Handshake.Timeout);

try
{
    await client.ConnectAsync(IPAddress.Loopback, Handshake.Port, timeout.Token);
    var stream = client.GetStream();
    await stream.WriteAsync(new byte[] { Handshake.Version }, timeout.Token);
    var reply = new byte[1];
    await stream.ReadExactlyAsync(reply, timeout.Token);
    if (reply[0] != Handshake.Accepted)
    {
        Console.Error.WriteLine("The Lostshard server rejected this protocol version.");
        return 1;
    }

    Console.WriteLine($"Connected to Lostshard using protocol {Handshake.Version}.");
    return 0;
}
catch (Exception error) when (error is SocketException or IOException or OperationCanceledException)
{
    Console.Error.WriteLine($"Could not connect to the Lostshard server: {error.Message}");
    return 1;
}
