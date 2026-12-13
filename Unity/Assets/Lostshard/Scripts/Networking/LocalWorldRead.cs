using System;
using System.Buffers.Binary;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Lostshard.UnityGame
{
    // Read-only loopback subset of protocol/Handshake.cs and protocol/ConstructionWire.cs.
    public static class LocalWorldRead
    {
        public const int DefaultPort = 26490;
        private const byte ProtocolVersion = 55;
        private const byte GeneratorVersion = 1;

        public readonly struct Snapshot
        {
            public Snapshot(int seed, byte version, long revision, int blocks, int plots, int excavations)
            {
                Seed = seed;
                Version = version;
                Revision = revision;
                Blocks = blocks;
                Plots = plots;
                Excavations = excavations;
            }

            public int Seed { get; }
            public byte Version { get; }
            public long Revision { get; }
            public int Blocks { get; }
            public int Plots { get; }
            public int Excavations { get; }
        }

        public static async Task<Snapshot> ReadAsync(int port, CancellationToken cancellation = default)
        {
            if (port is < 1 or > 65535)
                throw new ArgumentOutOfRangeException(nameof(port));

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            using var socket = new TcpClient(AddressFamily.InterNetwork) { NoDelay = true };
            using var registration = timeout.Token.Register(socket.Dispose);
            try
            {
                await socket.ConnectAsync(IPAddress.Loopback, port).ConfigureAwait(false);
                using var stream = socket.GetStream();
                var handshake = new byte[] { ProtocolVersion };
                await stream.WriteAsync(handshake, 0, handshake.Length, timeout.Token).ConfigureAwait(false);
                var reply = new byte[1];
                await FillAsync(stream, reply, timeout.Token).ConfigureAwait(false);
                if (reply[0] != 1)
                    throw new IOException("The local server uses a different Lostshard protocol version.");

                // BuildAction.Read, zero block, revision 0, and anonymous read identity.
                var request = new byte[41];
                await stream.WriteAsync(request, 0, request.Length, timeout.Token).ConfigureAwait(false);
                var header = new byte[27];
                await FillAsync(stream, header, timeout.Token).ConfigureAwait(false);
                var blocks = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(1));
                var revision = BinaryPrimitives.ReadInt64LittleEndian(header.AsSpan(5));
                var plots = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(13));
                var excavations = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(17));
                var seed = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(21));
                var version = header[25];
                if (header[0] != 0 ||
                    !(seed == 0 && version == 0 || seed != 0 && version == GeneratorVersion) ||
                    !(blocks == -1 && plots == -1 && excavations == -1 ||
                      blocks is >= 0 and <= 8000 && plots is >= 0 and <= 64 && excavations is >= 0 and <= 12000))
                    throw new IOException("The local server returned an invalid or unsupported world snapshot.");

                if (blocks >= 0)
                    await FillAsync(stream, new byte[blocks * 16 + plots * 40 + excavations * 12], timeout.Token)
                        .ConfigureAwait(false);

                return new Snapshot(seed, version, revision, blocks, plots, excavations);
            }
            catch (Exception error) when (timeout.IsCancellationRequested &&
                error is IOException or ObjectDisposedException or SocketException)
            {
                throw new OperationCanceledException("The local world read was cancelled or timed out.", error, timeout.Token);
            }
        }

        private static async Task FillAsync(Stream stream, byte[] buffer, CancellationToken token)
        {
            var offset = 0;
            while (offset < buffer.Length)
            {
                var received = await stream.ReadAsync(buffer, offset, buffer.Length - offset, token).ConfigureAwait(false);
                if (received == 0)
                    throw new EndOfStreamException("The local server closed its response early.");
                offset += received;
            }
        }
    }
}
