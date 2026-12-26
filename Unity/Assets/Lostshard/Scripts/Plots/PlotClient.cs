using System;
using System.Buffers.Binary;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Lostshard.UnityGame
{
    public struct WorldBlock
    {
        public int X, Y, Z, Material;
        public const float CellSize = 0.75f;
    }

    public struct LandPlot
    {
        public int X, Z;
        public Guid Owner, TrustedBuilder;
        public const int Radius = 6;
    }

    public struct ExcavatedCell
    {
        public int X, Y, Z;
    }

    public sealed class PlotState
    {
        public BuildNotice Notice;
        public long Revision;
        public int Seed;
        public byte GeneratorVersion, BreakProgress;
        public WorldBlock[] Blocks;
        public LandPlot[] Plots;
        public ExcavatedCell[] Excavations;
        public TerrainGrade[] Grades;
        public bool HasChanges => Blocks != null;
    }

    internal static class PlotClient
    {
        internal static Task<PlotState> ExchangeAsync(string host, int port, BuildAction action,
            WorldBlock block, long revision, Guid identity, CancellationToken cancellation)
        {
            var request = new byte[41];
            request[0] = (byte)action;
            LostshardWire.PutInt(request, 1, block.X);
            LostshardWire.PutInt(request, 5, block.Y);
            LostshardWire.PutInt(request, 9, block.Z);
            LostshardWire.PutInt(request, 13, block.Material);
            BinaryPrimitives.WriteInt64LittleEndian(request.AsSpan(17), revision);
            identity.TryWriteBytes(request.AsSpan(25));
            return LostshardWire.ExchangeAsync(host, port, request, ReadAsync, cancellation);
        }

        private static async Task<PlotState> ReadAsync(Stream stream, CancellationToken token)
        {
            var header = await LostshardWire.Read(stream, 31, token).ConfigureAwait(false);
            var blocks = LostshardWire.Int(header, 1);
            var plots = LostshardWire.Int(header, 13);
            var digs = LostshardWire.Int(header, 17);
            var gradeCount=LostshardWire.Int(header,27);
            if(gradeCount<0||gradeCount>TerrainGrading.MaxPatches)throw new IOException("Invalid terrain grades.");
            var state = new PlotState
            {
                Notice = (BuildNotice)header[0],
                Revision = BinaryPrimitives.ReadInt64LittleEndian(header.AsSpan(5)),
                Seed = LostshardWire.Int(header, 21), GeneratorVersion = header[25], BreakProgress = header[26]
            };
            if (!(state.Seed == 0 && state.GeneratorVersion == 0 || state.Seed != 0 && state.GeneratorVersion == 1))
                throw new IOException("This world uses an unsupported Lostshard generator.");
            if (blocks == -1 && plots == -1 && digs == -1)
                return state;
            if (blocks is < 0 or > 8000 || plots is < 0 or > 64 || digs is < 0 or > 12000)
                throw new IOException("Invalid Lostshard construction snapshot size.");
            var payload = await LostshardWire.Read(stream, blocks * 16 + plots * 40 + digs * 12 + gradeCount*12, token).ConfigureAwait(false);
            state.Blocks = new WorldBlock[blocks];
            state.Plots = new LandPlot[plots];
            state.Excavations = new ExcavatedCell[digs];
            for (int i = 0, offset = 0; i < blocks; i++, offset += 16)
                state.Blocks[i] = new WorldBlock { X = LostshardWire.Int(payload, offset), Y = LostshardWire.Int(payload, offset + 4),
                    Z = LostshardWire.Int(payload, offset + 8), Material = LostshardWire.Int(payload, offset + 12) };
            for (int i = 0, offset = blocks * 16; i < plots; i++, offset += 40)
                state.Plots[i] = new LandPlot { X = LostshardWire.Int(payload, offset), Z = LostshardWire.Int(payload, offset + 4),
                    Owner = new Guid(payload.AsSpan(offset + 8, 16)), TrustedBuilder = new Guid(payload.AsSpan(offset + 24, 16)) };
            for (int i = 0, offset = blocks * 16 + plots * 40; i < digs; i++, offset += 12)
                state.Excavations[i] = new ExcavatedCell { X = LostshardWire.Int(payload, offset), Y = LostshardWire.Int(payload, offset + 4),
                    Z = LostshardWire.Int(payload, offset + 8) };
            state.Grades=new TerrainGrade[gradeCount];
            for(int i=0;i<gradeCount;i++){int off=blocks*16+plots*40+digs*12+i*12;state.Grades[i]=new TerrainGrade{X=LostshardWire.Int(payload,off),Z=LostshardWire.Int(payload,off+4),Height=LostshardWire.Float(payload,off+8)};}
            return state;
        }
    }
}
