using System;
using System.Threading;
using UnityEngine;

namespace Lostshard.UnityGame.Editor
{
    public static class DirectConnectionCheck
    {
        public static void Run()
        {
            var port = int.Parse(Environment.GetEnvironmentVariable("LOSTSHARD_UNITY_CHECK_PORT"));
            var identity = Guid.NewGuid();
            var pose = new PlayerPose { X = -11.2f, Y = 2.8f, Z = 5.4f };
            const string host = "127.0.0.1";
            var token = CancellationToken.None;
            var initial = PlotClient.ExchangeAsync(host, port, BuildAction.Read, default, 0, Guid.Empty, token)
                .GetAwaiter().GetResult();
            var name = PresenceClient.ExchangeAsync(host, port, identity, pose, CombatIntent.RegisterName, "Mira Ashbranch", token)
                .GetAwaiter().GetResult();
            var spell = PresenceClient.ExchangeAsync(host, port, identity, pose, CombatIntent.MoonJump, "", token)
                .GetAwaiter().GetResult();
            var found = PresenceClient.ExchangeAsync(host, port, identity, pose, CombatIntent.ClanFound, "Unity Guild", token)
                .GetAwaiter().GetResult();
            var claimed = PlotClient.ExchangeAsync(host, port, BuildAction.Claim, default, 0, identity, token)
                .GetAwaiter().GetResult();
            var clan = ClanClient.ExchangeAsync(host, port, identity, ClanSocialAction.Read, "Mira Ashbranch", "", default, token)
                .GetAwaiter().GetResult();
            var chest = ChestClient.ExchangeAsync(host, port, identity, new WorldBlock { X = -100, Z = -100 },
                ChestAction.Read, ChestItem.Timber, 1, token).GetAwaiter().GetResult();

            if (initial.Seed != 317 || name.Notice != CombatNotice.NameRegistered ||
                spell.Notice != CombatNotice.MoonJumpNeedsMagery || found.Notice != CombatNotice.ClanFormed ||
                claimed.Notice != BuildNotice.Changed || claimed.Plots is not { Length: 1 } ||
                clan.Result != ClanSocialResult.Ready || !Guid.TryParse(clan.ClanId, out var clanId) || clanId == Guid.Empty ||
                found.ClanName != "Unity Guild" || found.ClanMembers != 1 || chest.Notice != ChestNotice.Missing)
                throw new InvalidOperationException($"Direct check failed: {initial.Seed}, {name.Notice}, {spell.Notice}, " +
                    $"{found.Notice}, {claimed.Notice}, plots {claimed.Plots?.Length}, {clan.Result}, " +
                    $"members {clan.Mates?.Length}, {chest.Notice}.");

            Debug.Log("Lostshard direct Unity connection verified: seed, named character, spell rule, clan, plot and chest.");
        }
    }
}
