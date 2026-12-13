using System.IO;
using System.Text.Json;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureJustice(string directory)
    {
        var test = Path.Combine(Path.GetTempPath(), "lostshard-law-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(test);
        var save = Path.Combine(test, "world.json");
        var offender = Guid.NewGuid();
        var murderer = Guid.NewGuid();
        var attacker = Guid.NewGuid();
        var guardTest = Guid.NewGuid();
        var target = Guid.NewGuid();
        var expired = Guid.NewGuid();
        File.WriteAllText(save, JsonSerializer.Serialize(new
        {
            Blocks = Array.Empty<WorldBlock>(), Plots = Array.Empty<LandPlot>(),
            Clans = new[]
            {
                new { Id = Guid.NewGuid(), Name = "Crossroads", Leader = PlayerIdentity.PublicId(attacker),
                    Members = new[] { PlayerIdentity.PublicId(attacker), PlayerIdentity.PublicId(target) } }
            },
            Travel = new[]
            {
                Seed(offender, 2, true), Seed(murderer, 5, false), Seed(attacker, 4, false), Seed(guardTest, 5, false),
                Seed(expired, 2, true, DateTimeOffset.UtcNow.AddMinutes(-1))
            }
        }));
        try
        {
            using var host = new IsolatedPlaytestHost(save);
            sessionServer = host.Target;
            networked = captureServer = true;
            StartPlay(false);
            EnterNetwork(ReadFromCapture(BuildAction.Read, default));
            starterGuideEnabled = false;
            var offense = At(offender, 4.65f, 78.0f);
            var lawless = At(murderer, 6.50f, 77.0f);
            var claimant = At(attacker, -39.3f, -4.2f);
            var victim = At(target, -39.3f, -2.45f);
            var visitedGuard = OrderGuardPosts.All.ToArray().Single(post => post.Name == "Xavier");
            position = new Point3D(2.51, GroundAt(2.51, 78), 78);
            yaw = Math.PI / 2;
            pitch = 0;
            Capture(directory, frame =>
            {
                var criminals = frame is >= 6 and <= 25 || frame == 33;
                if (criminals)
                {
                    var response = Poll(offense, frame == 12 ? CombatIntent.CallGuards : CombatIntent.None);
                    if (frame == 12 && response.Combat.Notice != CombatNotice.GuardNeedsLawful)
                        throw new InvalidOperationException("An offender was allowed to call the Order guards.");
                    if (frame == 23 && response.Combat.Respawn != RespawnSite.Outlaw)
                        throw new InvalidOperationException("The called guard did not send the offender to Chaos on defeat.");
                }
                if (frame == 2)
                {
                    var response = Poll(victim, CombatIntent.CallGuards);
                    if (response.Combat.Notice != CombatNotice.GuardNeedsOrder || response.Combat.Alignment != Alignment.Lawful)
                        throw new InvalidOperationException("A new player did not arrive lawful, or a guard call succeeded outside Order.");
                    if (Poll(At(expired, -30, -6)).Combat is not { Alignment: Alignment.Lawful, Murders: 2 })
                        throw new InvalidOperationException("An expired crime flag became active again after server launch.");
                }
                if (frame == 14)
                {
                    var far = Poll(lawless, CombatIntent.CallGuards);
                    if (far.Combat.Notice != CombatNotice.GuardNeedsLawful || far.Combat.Murders != 5)
                        throw new InvalidOperationException("A murderer lost their alignment or obtained a guard call.");
                }
                if (frame == 22)
                {
                    HandleCommand("/guards");
                    var response = ExchangeCaptureAction(CombatNotice.GuardCalled);
                    SetRemotePlayers(response.Players);
                }
                if (frame == 32)
                {
                    host.Restart();
                    sessionServer = host.Target;
                    var restored = Poll(offense);
                    if (restored.Combat.Alignment != Alignment.Criminal || restored.Combat.Murders != 2)
                        throw new InvalidOperationException("An offender evaded their recorded alignment on server restart.");
                    if (Poll(lawless).Combat.Alignment != Alignment.Outlaw)
                        throw new InvalidOperationException("Murderer status did not survive restart.");
                }
                if (frame == 44)
                {
                    var atPost = At(guardTest, (float)visitedGuard.X, (float)visitedGuard.Z) with { Y = (float)visitedGuard.Y };
                    var punished = Poll(atPost);
                    if (punished.Combat.Notice != CombatNotice.Guarded || punished.Combat.Respawn != RespawnSite.Outlaw)
                        throw new InvalidOperationException("A murderer could enter the radius of an original guard post.");
                    position = new Point3D(visitedGuard.X + 1.25, visitedGuard.Y, visitedGuard.Z + 2.8);
                    yaw = Math.Atan2(-1.25, -2.8);
                }
                if (frame == 55)
                {
                    var before = Poll(victim).Combat.Health;
                    var hit = Poll(claimant, CombatIntent.Punch);
                    var witnessed = Poll(victim);
                    if (hit.Combat.Notice != CombatNotice.FistHit || hit.Combat.Alignment != Alignment.Criminal ||
                        witnessed.Combat.Health >= before || !witnessed.Players.Any(pose =>
                            pose.Id == PlayerIdentity.PublicId(attacker) && pose.Alignment == Alignment.Criminal))
                        throw new InvalidOperationException("Hitting a lawful clanmate did not add the criminal flag.");
                    var defense = Poll(victim with { Yaw = MathF.PI }, CombatIntent.Punch).Combat;
                    if (defense is not { Notice: CombatNotice.FistHit, Alignment: Alignment.Lawful, Murders: 0 })
                        throw new InvalidOperationException("A lawful player was penalized for defending against a criminal.");
                }
                if (frame == 70)
                {
                    var atShrine = At(murderer, TownLayout.ShrineX, TownLayout.ShrineZ) with { Y = (float)ChaosCavern.Floor };
                    if (Poll(atShrine, CombatIntent.Atone).Combat is not
                        { Notice: CombatNotice.Atoned, Alignment: Alignment.Lawful, Murders: 0 })
                        throw new InvalidOperationException("The Chaos shrine did not clear a murderer's record.");
                }
                if (frame == 64)
                {
                    host.Restart();
                    sessionServer = host.Target;
                    var restored = Poll(claimant);
                    if (restored.Combat.Alignment != Alignment.Criminal || restored.Combat.Murders != 4)
                        throw new InvalidOperationException("A real assault was not preserved in the law record.");
                }

                if (frame != 22)
                    SetRemotePlayers(ExchangeCaptureAction().Players);
                animationTime += 0.125;
                AnimateRemotePlayers(0.125);
                ViewPlayer();
            });

            PlayerPose At(Guid player, float x, float z) =>
                new(player, x, (float)GroundAt(x, z), z, 0, 0, 0, -0.29f);

            PresenceUpdate Poll(PlayerPose pose, CombatIntent intent = CombatIntent.None) =>
                PresenceWire.ExchangeAsync(pose, intent, server: sessionServer).GetAwaiter().GetResult();
        }
        finally
        {
            File.Delete(save);
            File.Delete(save + ".tmp");
            File.Delete(save + ".lock");
            Directory.Delete(test);
        }

        static object Seed(Guid id, byte murders, bool criminal, DateTimeOffset? until = null) => new
        {
            Player = PlayerIdentity.PublicId(id), Marks = new TravelPoint?[3], RuneDust = 0, BankGold = 0,
            Law = new { Murders = murders, Criminal = criminal, CriminalUntil = until }
        };
    }
}
