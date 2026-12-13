using System;
using System.Threading;
using System.Threading.Tasks;

namespace Lostshard.UnityGame
{
    public sealed class ChestState
    {
        public ChestNotice Notice;
        public bool Locked, CanLock;
        public byte[] Stored, Carried;
    }

    internal static class ChestClient
    {
        internal static Task<ChestState> ExchangeAsync(string host, int port, Guid player, WorldBlock block,
            ChestAction action, ChestItem item, byte quantity, CancellationToken cancellation)
        {
            var packet = new byte[32];
            packet[0] = 12;
            packet[1] = (byte)action;
            packet[2] = (byte)item;
            packet[3] = quantity;
            LostshardWire.PutInt(packet, 4, block.X);
            LostshardWire.PutInt(packet, 8, block.Y);
            LostshardWire.PutInt(packet, 12, block.Z);
            player.TryWriteBytes(packet.AsSpan(16));
            return LostshardWire.ExchangeAsync(host, port, packet, async (stream, token) =>
            {
                const int entries = (int)ChestItem.GlassBlock + 1;
                var response = await LostshardWire.Read(stream, 2 + entries * 2, token).ConfigureAwait(false);
                return new ChestState
                {
                    Notice = (ChestNotice)response[0], Locked = (response[1] & 1) != 0, CanLock = (response[1] & 2) != 0,
                    Stored = response.AsSpan(2, entries).ToArray(), Carried = response.AsSpan(2 + entries, entries).ToArray()
                };
            }, cancellation);
        }
    }
}
