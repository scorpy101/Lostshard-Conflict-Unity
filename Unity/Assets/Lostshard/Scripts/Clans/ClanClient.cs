using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Lostshard.UnityGame
{
    [Serializable]
    public sealed class ClanState
    {
        public ClanSocialResult Result;
        public string ClanId;
        public string CharacterName;
        public bool AcceptsRally;
        public ClanMate[] Mates;
        public ClanLine[] Messages;
    }

    [Serializable]
    public sealed class ClanMate
    {
        public string Id, Name;
        public bool AcceptsRally;
    }

    [Serializable]
    public sealed class ClanLine
    {
        public long Sequence;
        public string Speaker, Text;
    }

    internal static class ClanClient
    {
        [Serializable]
        private sealed class Query
        {
            public string Identity, Alias, Text, Target;
            public int Action;
        }

        internal static Task<ClanState> ExchangeAsync(string host, int port, Guid id,
            ClanSocialAction action, string alias, string text, Guid target, CancellationToken cancellation)
        {
            var payload = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Query
            {
                Identity = id.ToString(), Alias = alias ?? "", Text = text ?? "",
                Target = target.ToString(), Action = (int)action
            }));
            if (payload.Length > 1024)
                throw new ArgumentException("The clan message exceeds the Lostshard network limit.");
            var packet = new byte[payload.Length + 5];
            packet[0] = 9;
            LostshardWire.PutInt(packet, 1, payload.Length);
            Buffer.BlockCopy(payload, 0, packet, 5, payload.Length);

            return LostshardWire.ExchangeAsync(host, port, packet, async (stream, token) =>
            {
                var header = await LostshardWire.Read(stream, 4, token).ConfigureAwait(false);
                var size = LostshardWire.Int(header, 0);
                if (size <= 0 || size > 16 * 1024)
                    throw new IOException("Invalid Lostshard clan response length.");
                var response = await LostshardWire.Read(stream, size, token).ConfigureAwait(false);
                return JsonUtility.FromJson<ClanState>(Encoding.UTF8.GetString(response))
                    ?? throw new IOException("The Lostshard clan response was empty.");
            }, cancellation);
        }
    }
}
