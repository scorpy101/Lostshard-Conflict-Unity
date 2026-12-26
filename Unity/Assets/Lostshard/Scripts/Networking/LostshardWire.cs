using System;
using System.Buffers.Binary;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Lostshard.UnityGame
{
    internal static class LostshardWire
    {
        internal const int DefaultPort = 26490;
        internal const byte Version = 56;

        internal static async Task<T> ExchangeAsync<T>(string host, int port, byte[] request,
            Func<Stream, CancellationToken, Task<T>> read, CancellationToken cancellation)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            using var socket = new TcpClient { NoDelay = true };
            using var stop = timeout.Token.Register(socket.Dispose);
            try
            {
                await socket.ConnectAsync(host, port).ConfigureAwait(false);
                using var stream = socket.GetStream();
                await Write(stream, new byte[] { Version }, timeout.Token).ConfigureAwait(false);
                var accepted = await Read(stream, 1, timeout.Token).ConfigureAwait(false);
                if (accepted[0] != 1)
                    throw new IOException("Incompatible Lostshard server protocol.");
                await Write(stream, request, timeout.Token).ConfigureAwait(false);
                return await read(stream, timeout.Token).ConfigureAwait(false);
            }
            catch (Exception error) when (timeout.IsCancellationRequested &&
                error is IOException or ObjectDisposedException or SocketException)
            {
                throw new OperationCanceledException("Lostshard network request was cancelled or timed out.", error, timeout.Token);
            }
        }

        internal static Task Write(Stream stream, byte[] bytes, CancellationToken token) =>
            stream.WriteAsync(bytes, 0, bytes.Length, token);

        internal static async Task<byte[]> Read(Stream stream, int size, CancellationToken token)
        {
            var result = new byte[size];
            var offset = 0;
            while (offset < size)
            {
                var read = await stream.ReadAsync(result, offset, size - offset, token).ConfigureAwait(false);
                if (read == 0)
                    throw new EndOfStreamException("The Lostshard server ended its reply early.");
                offset += read;
            }
            return result;
        }

        internal static int Int(byte[] bytes, int offset) => BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(offset));
        internal static float Float(byte[] bytes, int offset) => BitConverter.Int32BitsToSingle(Int(bytes, offset));
        internal static void PutInt(byte[] bytes, int offset, int value) =>
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset), value);
        internal static void PutFloat(byte[] bytes, int offset, float value) =>
            PutInt(bytes, offset, BitConverter.SingleToInt32Bits(value));

        internal static string Name(byte[] bytes, int offset, int size)
        {
            var text = bytes.AsSpan(offset, size);
            var end = text.IndexOf((byte)0);
            return System.Text.Encoding.ASCII.GetString(end < 0 ? text : text[..end]);
        }
    }
}
