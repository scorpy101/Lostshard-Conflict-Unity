using System.Buffers.Binary;

namespace Lostshard.Protocol;

public static class ChestBlock
{
    public const int Material = 11;
    public const int PlankCost = 8;
    public const byte CapacityPerItem = 100;
    public const int ItemCount = (int)ChestItem.GlassBlock + 1;
    public static readonly WorldBlock BankVault = new(int.MinValue, 0, 0, Material);
}

public enum ChestItem : byte { Timber, Planks, Sticks, Stone, Copper, Iron, Coal, RuneDust, LightScroll, RawMeat, CookedMeat, ScreechScroll, Stew,
    Arrows, RawFish, CookedFish, GateScroll, StoneBlock, GlassBlock }
public enum ChestAction : byte { Read, Store, Take, ToggleLock }
public enum ChestNotice : byte { None, Changed, TooFar, Missing, Locked, CannotLock, NothingToMove, SaveFailed }

public sealed record ChestReply(ChestNotice Notice, bool Locked, bool CanLock, byte[] Stored, byte[] Carried);

public static class ChestWire
{
    public const byte Command = 12;
    private const int RequestBytes = 31;
    private const int ReplyBytes = 2 + 2 * ChestBlock.ItemCount;

    public static async Task<ChestReply> ExchangeAsync(WorldBlock chest, Guid player, ChestAction action = ChestAction.Read,
        ChestItem item = default, byte quantity = 1, ServerTarget? server = null)
    {
        using var timeout = new CancellationTokenSource(Handshake.Timeout);
        var token = timeout.Token;
        using var connection = await GameConnection.ConnectAsync(server, token);
        var stream = connection.Stream;
        await stream.WriteAsync(new byte[] { Handshake.Version }, token);
        var response = new byte[ReplyBytes];
        await stream.ReadExactlyAsync(response.AsMemory(0, 1), token);
        if (response[0] != Handshake.Accepted)
            throw new IOException("Incompatible server protocol.");

        var request = new byte[RequestBytes + 1];
        request[0] = Command;
        request[1] = (byte)action;
        request[2] = (byte)item;
        request[3] = quantity;
        BinaryPrimitives.WriteInt32LittleEndian(request.AsSpan(4), chest.X);
        BinaryPrimitives.WriteInt32LittleEndian(request.AsSpan(8), chest.Y);
        BinaryPrimitives.WriteInt32LittleEndian(request.AsSpan(12), chest.Z);
        player.TryWriteBytes(request.AsSpan(16));
        await stream.WriteAsync(request, token);
        await stream.ReadExactlyAsync(response, token);
        return new ChestReply((ChestNotice)response[0], (response[1] & 1) != 0, (response[1] & 2) != 0,
            response.AsSpan(2, ChestBlock.ItemCount).ToArray(), response.AsSpan(2 + ChestBlock.ItemCount).ToArray());
    }

    public static async Task ServeAsync(Stream stream,
        Func<Guid, WorldBlock, ChestAction, ChestItem, byte, ChestReply> resolve, CancellationToken token)
    {
        var request = new byte[RequestBytes];
        await stream.ReadExactlyAsync(request, token);
        var block = new WorldBlock(BinaryPrimitives.ReadInt32LittleEndian(request.AsSpan(3)),
            BinaryPrimitives.ReadInt32LittleEndian(request.AsSpan(7)),
            BinaryPrimitives.ReadInt32LittleEndian(request.AsSpan(11)), ChestBlock.Material);
        var reply = resolve(new Guid(request.AsSpan(15, 16)), block, (ChestAction)request[0], (ChestItem)request[1], request[2]);
        var response = new byte[ReplyBytes];
        response[0] = (byte)reply.Notice;
        response[1] = (byte)((reply.Locked ? 1 : 0) | (reply.CanLock ? 2 : 0));
        reply.Stored.AsSpan().CopyTo(response.AsSpan(2, ChestBlock.ItemCount));
        reply.Carried.AsSpan().CopyTo(response.AsSpan(2 + ChestBlock.ItemCount));
        await stream.WriteAsync(response, token);
    }
}
