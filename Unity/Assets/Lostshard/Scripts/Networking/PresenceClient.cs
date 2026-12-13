using System;
using System.Buffers.Binary;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Lostshard.UnityGame
{
    public struct PlayerPose
    {
        public float X, Y, Z, Yaw, Pitch;
        public int Outfit, Dyes;
        public byte Flags, Equipment;
        public EquipmentLook Held;

        public static PlayerPose FromTransform(Transform player, float pitch = 0)
        {
            var point = player.position;
            return new PlayerPose
            {
                X = point.x, Y = point.y, Z = point.z,
                Yaw = Mathf.DeltaAngle(0, player.eulerAngles.y) * Mathf.Deg2Rad,
                Pitch = pitch
            };
        }
    }

    public sealed class PresenceState
    {
        public int Health, Mana, Stamina, Murders, Magery, CarriedGold, BankGold;
        public CombatNotice Notice;
        public Alignment Alignment;
        public RespawnSite Respawn;
        public Vector3? Relocation;
        public string ClanName, ClanInvite;
        public int ClanRole, ClanMembers;
        public int Timber, Stone, Sticks, Copper, Iron, Coal, Berries, Planks, StoneBlocks, GlassBlocks;
        public int RuneDust, Feathers, Petals, Embers, CookedMeat, RawMeat;
        public bool HasMoonJump;
        public byte SkyPhase;
        public RemotePose[] Players;
    }

    public struct RemotePose
    {
        public Guid Identity;
        public PlayerPose Pose;
        public Alignment Alignment;
        public bool Down;
    }

    internal static class PresenceClient
    {
        private const int PoseSize = 48, TextSize = 128;
        private const int GlassOffset = 260, LootOffset = 262, HeaderSize = 263;

        internal static Task<PresenceState> ExchangeAsync(string host, int port, Guid identity,
            PlayerPose pose, CombatIntent intent, string text, CancellationToken cancellation)
        {
            if (identity == Guid.Empty)
                throw new ArgumentException("A persistent player identity is required.", nameof(identity));
            var request = new byte[2 + PoseSize + TextSize];
            request[0] = 3; // PresenceWire.Command
            request[1] = (byte)intent;
            WritePose(request, 2, identity, pose);
            for (int i = 0, n = Math.Min(text?.Length ?? 0, TextSize); i < n; i++)
                request[2 + PoseSize + i] = text[i] <= 127 ? (byte)text[i] : (byte)'?';
            return LostshardWire.ExchangeAsync(host, port, request, ReadAsync, cancellation);
        }

        private static async Task<PresenceState> ReadAsync(Stream stream, CancellationToken token)
        {
            var header = await LostshardWire.Read(stream, HeaderSize, token).ConfigureAwait(false);
            var players = header[0];
            var creatures = header[82];
            var trees = BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(196));
            var loot = header[LootOffset];
            if (players >= 16 || creatures > 16 || trees > 1648 || loot > 16)
                throw new IOException("The server returned an invalid Lostshard presence frame.");
            // The remaining creature, tree, loot and optional status bytes are consumed intact.
            var payload = await LostshardWire.Read(stream,
                players * PoseSize + creatures * 20 + trees * 3 + loot * 33 +
                ((header[199] & 128) == 0 ? 0 : TextSize + 1), token).ConfigureAwait(false);
            var state = new PresenceState
            {
                Health = header[1], Mana = header[2], Stamina = header[3], Embers = header[4],
                Notice = (CombatNotice)header[6], Magery = header[8], Alignment = (Alignment)header[9],
                Murders = header[10], Respawn = (RespawnSite)header[11], RuneDust = header[13],
                BankGold = LostshardWire.Int(header, 14), Relocation = header[18] == 0 ? null :
                    new Vector3(LostshardWire.Float(header, 19), LostshardWire.Float(header, 23), LostshardWire.Float(header, 27)),
                Sticks = header[42], Stone = header[43], Timber = header[44], Copper = header[45],
                Iron = header[46], Berries = header[48], Planks = header[49], StoneBlocks = header[50],
                CarriedGold = LostshardWire.Int(header, 61), Petals = header[84], ClanRole = header[87],
                ClanName = LostshardWire.Name(header, 88, 16), ClanInvite = LostshardWire.Name(header, 104, 16),
                Feathers = header[120], ClanMembers = header[121], Coal = header[200],
                RawMeat = header[205], CookedMeat = header[206], GlassBlocks = header[GlassOffset],
                HasMoonJump = (header[202] & 128) != 0, SkyPhase = header[210],
                Players = new RemotePose[players]
            };
            for (var i = 0; i < players; i++)
                state.Players[i] = ReadPose(payload, i * PoseSize);
            return state;
        }

        private static void WritePose(byte[] bytes, int offset, Guid id, PlayerPose pose)
        {
            id.TryWriteBytes(bytes.AsSpan(offset, 16));
            LostshardWire.PutFloat(bytes, offset + 16, pose.X);
            LostshardWire.PutFloat(bytes, offset + 20, pose.Y);
            LostshardWire.PutFloat(bytes, offset + 24, pose.Z);
            LostshardWire.PutFloat(bytes, offset + 28, pose.Yaw);
            bytes[offset + 32] = pose.Flags;
            LostshardWire.PutInt(bytes, offset + 33, pose.Outfit);
            LostshardWire.PutFloat(bytes, offset + 37, pose.Pitch);
            bytes[offset + 41] = pose.Equipment;
            LostshardWire.PutInt(bytes, offset + 42, pose.Dyes);
            bytes[offset + 46] = (byte)pose.Held;
        }

        private static RemotePose ReadPose(byte[] bytes, int offset) => new()
        {
            Identity = new Guid(bytes.AsSpan(offset, 16)),
            Pose = new PlayerPose
            {
                X = LostshardWire.Float(bytes, offset + 16), Y = LostshardWire.Float(bytes, offset + 20),
                Z = LostshardWire.Float(bytes, offset + 24), Yaw = LostshardWire.Float(bytes, offset + 28),
                Flags = bytes[offset + 32], Outfit = LostshardWire.Int(bytes, offset + 33),
                Pitch = LostshardWire.Float(bytes, offset + 37), Equipment = bytes[offset + 41],
                Dyes = LostshardWire.Int(bytes, offset + 42), Held = (EquipmentLook)bytes[offset + 46]
            },
            Alignment = (Alignment)(bytes[offset + 47] & 3),
            Down = (bytes[offset + 47] & 128) != 0
        };
    }
}
