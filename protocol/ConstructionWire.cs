using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Lostshard.Protocol;

public static class PlayerIdentity
{
    public static Guid PublicId(Guid secret)
    {
        Span<byte> key = stackalloc byte[16];
        Span<byte> hash = stackalloc byte[32];
        secret.TryWriteBytes(key);
        SHA256.HashData(key, hash);
        return new Guid(hash[..16]);
    }
}

public readonly record struct WorldBlock(int X, int Y, int Z, int Material)
{
    public const float CellSize = 0.75f;
    public const int GlassMaterial = 13;
    public bool ValidLocation => X is >= -191 and <= 191 && Z is >= -191 and <= 191 && Y is >= TerrainCell.MinimumY and <= TerrainCell.MaximumY;
    public bool ValidMaterial => Material is >= 0 and <= 2 or ChestBlock.Material or CampfireBlock.Material or GlassMaterial || DoorBlock.IsDoor(Material)||BuildingPlan.IsWindow(Material)||BuildingPlan.IsSlope(Material);
}

public readonly record struct LandPlot(int X, int Z, Guid Owner, Guid TrustedBuilder)
{
    public const int Radius = 6;
    public bool Contains(int x, int z) => Math.Abs((long)x - X) <= Radius && Math.Abs((long)z - Z) <= Radius;
    public bool Intersects(LandPlot other) =>
        Math.Abs((long)X - other.X) <= Radius * 2 && Math.Abs((long)Z - other.Z) <= Radius * 2;
    public bool CanEdit(Guid id) => id == Owner || id != Guid.Empty && id == TrustedBuilder;
}

public enum BuildAction : byte { Read, Place, Remove, Claim = 4, Release, TrustNearest, ClearTrust, Dig, ToggleDoor = 10, PlacePlan=11, ReadModules=40, PlaceModule, ToggleModule, UpgradeModule, RemoveModule, CraftBuildingPlan, StrikeModule, LevelTerrain }
public enum BuildNotice : byte { None, Changed, NeedActivePlayer, OutOfReach, Protected, AlreadyOwnPlot,
    Overlap, Reserved, NeedOwnedPlot, NoBuilderNearby, LimitReached, SaveFailed, Invalid, NeedMaterial, PackFull, NeedPick, AimAtTerrain, DoorNeedsSpace, DoorwayOccupied, ChestNotEmpty, Breaking, NeedAxe, HitCooldown }

public sealed record BuildSnapshot(BuildNotice Notice, long Revision, WorldBlock[]? Blocks, LandPlot[]? Plots, TerrainCell[]? Excavations,
    WorldGeneration Generation = default, byte BreakProgress = 0, TerrainGrade[]? Grades = null)
{
    public bool Accepted => Notice is BuildNotice.None or BuildNotice.Changed;
}

public static class ConstructionWire
{
    public const int MaxBlocks = 8000;
    public const int MaxPlots = 64;
    private const int BlockBytes = 16;
    private const int PlotBytes = 40;
    public const int MaxExcavations = 12000;
    private const int DigBytes = 12;
    private const int HeaderBytes = 31;

    public static async Task<BuildSnapshot> RequestAsync(BuildAction action, WorldBlock block = default,
        long knownRevision = 0, Guid identity = default, ServerTarget? server = null)
    {
        using var timeout = new CancellationTokenSource(Handshake.Timeout);
        var token = timeout.Token;
        using var connection = await GameConnection.ConnectAsync(server, token);
        var stream = connection.Stream;
        await stream.WriteAsync(new byte[] { Handshake.Version }, token);
        var header = new byte[HeaderBytes];
        await stream.ReadExactlyAsync(header.AsMemory(0, 1), token);
        if (header[0] != Handshake.Accepted)
            throw new IOException("Incompatible server protocol.");

        var request = new byte[BlockBytes + 25];
        request[0] = (byte)action;
        WriteBlock(request.AsSpan(1), block);
        BinaryPrimitives.WriteInt64LittleEndian(request.AsSpan(17), knownRevision);
        identity.TryWriteBytes(request.AsSpan(25));
        await stream.WriteAsync(request, token);
        await stream.ReadExactlyAsync(header, token);
        var blockCount = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(1));
        var revision = BinaryPrimitives.ReadInt64LittleEndian(header.AsSpan(5));
        var plotCount = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(13));
        var digCount = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(17));
        var gradeCount=BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(27));
        if(gradeCount<0||gradeCount>TerrainGrading.MaxPatches)throw new IOException("Invalid terrain grades.");
        var notice = (BuildNotice)header[0];
        var generation = new WorldGeneration(BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(21)), header[25]);
        if (!generation.Valid)
            throw new IOException("This world uses an unsupported generator.");
        if (blockCount == -1 && plotCount == -1 && digCount == -1)
            return new BuildSnapshot(notice, revision, null, null, null, generation, header[26]);
        if (blockCount is < 0 or > MaxBlocks || plotCount is < 0 or > MaxPlots || digCount is < 0 or > MaxExcavations)
            throw new IOException("Invalid construction snapshot size.");

        var payload = new byte[BlockBytes * blockCount + PlotBytes * plotCount + DigBytes * digCount + gradeCount*12];
        await stream.ReadExactlyAsync(payload, token);
        var blocks = new WorldBlock[blockCount];
        var plots = new LandPlot[plotCount];
        var excavations = new TerrainCell[digCount];
        for (var i = 0; i < blocks.Length; i++)
            blocks[i] = ReadBlock(payload.AsSpan(i * BlockBytes));
        for (var i = 0; i < plots.Length; i++)
            plots[i] = ReadPlot(payload.AsSpan(blockCount * BlockBytes + i * PlotBytes));
        for (var i = 0; i < excavations.Length; i++)
        {
            var offset = blockCount * BlockBytes + plotCount * PlotBytes + i * DigBytes;
            excavations[i] = new TerrainCell(BinaryPrimitives.ReadInt32LittleEndian(payload.AsSpan(offset)),
                BinaryPrimitives.ReadInt32LittleEndian(payload.AsSpan(offset + 4)),
                BinaryPrimitives.ReadInt32LittleEndian(payload.AsSpan(offset + 8)));
        }
        var grades=new TerrainGrade[gradeCount];
        for(int i=0;i<grades.Length;i++){int offset=BlockBytes*blockCount+PlotBytes*plotCount+DigBytes*digCount+i*12;grades[i]=new TerrainGrade{X=BinaryPrimitives.ReadInt32LittleEndian(payload.AsSpan(offset)),Z=BinaryPrimitives.ReadInt32LittleEndian(payload.AsSpan(offset+4)),Height=BinaryPrimitives.ReadSingleLittleEndian(payload.AsSpan(offset+8))};}
        return new BuildSnapshot(notice, revision, blocks, plots, excavations, generation, header[26],grades);
    }

    public static async Task ServeAsync(Stream stream, BuildAction action,
        Func<BuildAction, WorldBlock, long, Guid, BuildSnapshot> resolve, CancellationToken token)
    {
        var request = new byte[BlockBytes + 24];
        await stream.ReadExactlyAsync(request, token);
        var snapshot = resolve(action, ReadBlock(request), BinaryPrimitives.ReadInt64LittleEndian(request.AsSpan(16)),
            new Guid(request.AsSpan(24, 16)));
        var blocks = snapshot.Blocks;
        var plots = snapshot.Plots;
        var digs = snapshot.Excavations;
        var blockBytes = (blocks?.Length ?? 0) * BlockBytes;
        var plotBytes = (plots?.Length ?? 0) * PlotBytes;
        var grades=snapshot.Grades??[];
        var gradeStart=HeaderBytes+blockBytes+plotBytes+(digs?.Length??0)*DigBytes;
        var response = new byte[gradeStart+grades.Length*12];
        BinaryPrimitives.WriteInt32LittleEndian(response.AsSpan(27),grades.Length);
        for(int i=0;i<grades.Length;i++){int off=gradeStart+i*12;BinaryPrimitives.WriteInt32LittleEndian(response.AsSpan(off),grades[i].X);BinaryPrimitives.WriteInt32LittleEndian(response.AsSpan(off+4),grades[i].Z);BinaryPrimitives.WriteSingleLittleEndian(response.AsSpan(off+8),grades[i].Height);}
        response[0] = (byte)snapshot.Notice;
        BinaryPrimitives.WriteInt32LittleEndian(response.AsSpan(1), blocks?.Length ?? -1);
        BinaryPrimitives.WriteInt64LittleEndian(response.AsSpan(5), snapshot.Revision);
        BinaryPrimitives.WriteInt32LittleEndian(response.AsSpan(13), plots?.Length ?? -1);
        BinaryPrimitives.WriteInt32LittleEndian(response.AsSpan(17), digs?.Length ?? -1);
        BinaryPrimitives.WriteInt32LittleEndian(response.AsSpan(21), snapshot.Generation.Seed);
        response[25] = snapshot.Generation.Version;
        response[26] = snapshot.BreakProgress;
        if (blocks is not null)
            for (var i = 0; i < blocks.Length; i++)
                WriteBlock(response.AsSpan(HeaderBytes + i * BlockBytes), blocks[i]);
        if (plots is not null)
            for (var i = 0; i < plots.Length; i++)
                WritePlot(response.AsSpan(HeaderBytes + blockBytes + i * PlotBytes), plots[i]);
        if (digs is not null)
            for (var i = 0; i < digs.Length; i++)
            {
                var offset = HeaderBytes + blockBytes + plotBytes + i * DigBytes;
                BinaryPrimitives.WriteInt32LittleEndian(response.AsSpan(offset), digs[i].X);
                BinaryPrimitives.WriteInt32LittleEndian(response.AsSpan(offset + 4), digs[i].Y);
                BinaryPrimitives.WriteInt32LittleEndian(response.AsSpan(offset + 8), digs[i].Z);
            }
        await stream.WriteAsync(response, token);
    }

    private static WorldBlock ReadBlock(ReadOnlySpan<byte> data) => new(
        BinaryPrimitives.ReadInt32LittleEndian(data), BinaryPrimitives.ReadInt32LittleEndian(data[4..]),
        BinaryPrimitives.ReadInt32LittleEndian(data[8..]), BinaryPrimitives.ReadInt32LittleEndian(data[12..]));

    private static void WriteBlock(Span<byte> data, WorldBlock block)
    {
        BinaryPrimitives.WriteInt32LittleEndian(data, block.X);
        BinaryPrimitives.WriteInt32LittleEndian(data[4..], block.Y);
        BinaryPrimitives.WriteInt32LittleEndian(data[8..], block.Z);
        BinaryPrimitives.WriteInt32LittleEndian(data[12..], block.Material);
    }

    private static LandPlot ReadPlot(ReadOnlySpan<byte> data) => new(
        BinaryPrimitives.ReadInt32LittleEndian(data), BinaryPrimitives.ReadInt32LittleEndian(data[4..]),
        new Guid(data.Slice(8, 16)), new Guid(data.Slice(24, 16)));

    private static void WritePlot(Span<byte> data, LandPlot plot)
    {
        BinaryPrimitives.WriteInt32LittleEndian(data, plot.X);
        BinaryPrimitives.WriteInt32LittleEndian(data[4..], plot.Z);
        plot.Owner.TryWriteBytes(data[8..]);
        plot.TrustedBuilder.TryWriteBytes(data[24..]);
    }
}
