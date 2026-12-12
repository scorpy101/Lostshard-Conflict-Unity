using System.IO;
using System.Text.Json;
using Lostshard.Protocol;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private byte recoveryStartingBranches;

    private void CaptureRecovery(string directory)
    {
        var temp = Path.Combine(Path.GetTempPath(), "lostshard-recovery-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        var save = Path.Combine(temp, "world.json");
        File.WriteAllText(save, JsonSerializer.Serialize(new
        {
            Blocks = Array.Empty<WorldBlock>(), Plots = Array.Empty<LandPlot>(),
            Travel = new[]
            {
                new { Player = PlayerIdentity.PublicId(capturePlayerId), Marks = new TravelPoint?[3],
                    Survival = new { Branches = 2 }, CarriedGold = 6 }
            }
        }));
        try
        {
            using var host = new IsolatedPlaytestHost(save);
            sessionServer = host.Target;
            captureServer = true;
            Capture(directory, frame =>
            {
                if (frame == 55)
                {
                    host.Restart();
                    sessionServer = host.Target;
                    if (ExchangeCaptureAction().Combat.Bank is not { NearbyLoot: LootKind.Materials, NearbyGold: 6 })
                        throw new InvalidOperationException("The defeated player's pile did not survive restarting the server.");
                }
                CaptureRecoveryFrame(frame);
            });
        }
        finally
        {
            File.Delete(save);
            File.Delete(save + ".tmp");
            File.Delete(save + ".lock");
            Directory.Delete(temp);
        }
    }

    private void CaptureRecoveryFrame(int frame)
    {
        if (frame < 8)
        {
            View(frame * 0.125);
            return;
        }
        if (frame == 8)
        {
            networked = true;
            StartPlay(interactive: false);
            EnterNetwork(ReadFromCapture(BuildAction.Read, default));
            CraftCaptureWoodenSword();
            recoveryStartingBranches = survivalStatus.Branches;
            Thread.Sleep(2600);
            position = new Point3D(2.5, GroundAt(2.5, 9.5), 9.5);
            yaw = Math.PI;
            pitch = -0.19;
            starterGuideEnabled = false;
        }

        var rival = new PlayerPose(capturePlayerId, 2.5f, (float)GroundAt(2.5, 7.45), 7.45f, 0, 0, 3546);
        if (frame < 47)
            Task.Run(() => PresenceWire.ExchangeAsync(rival, server: sessionServer)).GetAwaiter().GetResult();
        if (frame is 13 or 18 or 23 or 28 or 33 or 38 or 43)
        {
            QueueCombat(CombatIntent.Sword, ToolsOwned.WoodenSword.ToString());
            Thread.Sleep(470);
            ExchangeCaptureAction(CombatNotice.SwordHit);
        }
        var pose = LocalPose();
        var spectators = Task.Run(() => PresenceWire.ExchangeAsync(pose, server: sessionServer)).GetAwaiter().GetResult();
        SetRemotePlayers(frame < 47 ? spectators.Players : []);
        PresentTrees(spectators.Trees);
        if (frame == 47)
        {
            PresentSparring(spectators.Combat);
            if (bankStatus is not { Purse: { } dropped, NearbyLoot: LootKind.Materials, NearbyGold: 6 } ||
                playerLoot is not { Model.Children.Count: 4 })
                throw new InvalidOperationException("Open-world defeat did not drop a visible pile of the lost materials and gold.");
            var look = new Point3D(dropped.X, dropped.Y + 0.16, dropped.Z) - CombatEye();
            yaw = Math.Atan2(look.X, look.Z);
            pitch = Math.Atan2(look.Y, Math.Sqrt(look.X * look.X + look.Z * look.Z));
        }
        if (frame == 57)
        {
            QueueCombat(CombatIntent.RecoverGold);
            ExchangeCaptureAction(CombatNotice.PurseRecovered);
            if (survivalStatus.Branches != recoveryStartingBranches + 2 || bankStatus.CarriedGold != 6 ||
                bankStatus.Purse is not null || purseVisual.Content is not null)
                throw new InvalidOperationException("Recovering the pile did not transfer materials and gold and clear the mesh.");
            QueueCombat(CombatIntent.RecoverGold);
            ExchangeCaptureAction(CombatNotice.PurseMissing);
        }
        if (frame == 62)
            ToggleInventory();
        if (frame == 74)
        {
            HandleEscape();
            ToggleCamera();
        }
        animationTime += 0.125;
        AnimateRemotePlayers(0.125);
        DrawSparring(0.125);
        ViewPlayer();
    }
}
