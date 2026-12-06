using Lostshard.Protocol;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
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
            var branches = SurvivalRules.Nodes[0];
            var victim = new PlayerPose(capturePlayerId, branches.X, (float)GroundAt(branches.X, 16.9), 16.9f,
                0f, 0, 3546, (float)Math.Atan2(branches.Y + branches.AimHeight - GroundAt(branches.X, 16.9) - PlayerPose.StandingEyeHeight,
                    branches.Z - 16.9));
            var gathered = Task.Run(() => PresenceWire.ExchangeAsync(victim, CombatIntent.Harvest)).GetAwaiter().GetResult();
            if (gathered.Combat.Survival.Branches != 2)
                throw new InvalidOperationException("The recovery playtest victim did not gather supplies.");
            Thread.Sleep(2600);
            position = new Point3D(2.5, GroundAt(2.5, 9.5), 9.5);
            yaw = Math.PI;
            pitch = -0.19;
            starterGuideEnabled = false;
        }

        var rival = new PlayerPose(capturePlayerId, 2.5f, (float)GroundAt(2.5, 7.45), 7.45f, 0, 0, 3546);
        if (frame < 47)
            Task.Run(() => PresenceWire.ExchangeAsync(rival)).GetAwaiter().GetResult();
        if (frame is 13 or 18 or 23 or 28 or 33 or 38 or 43)
        {
            QueueCombat(CombatIntent.Sword, ToolsOwned.WoodenSword.ToString());
            Thread.Sleep(470);
            ExchangeCaptureAction(CombatNotice.SwordHit);
        }
        var pose = LocalPose();
        var spectators = Task.Run(() => PresenceWire.ExchangeAsync(pose)).GetAwaiter().GetResult();
        SetRemotePlayers(frame < 47 ? spectators.Players : []);
        PresentTrees(spectators.Trees);
        if (frame == 47)
        {
            PresentSparring(spectators.Combat);
            if (bankStatus.Purse is not { } dropped || !bankStatus.NearbySupplies)
                throw new InvalidOperationException("Open-world defeat did not drop a visible satchel.");
            var look = new Point3D(dropped.X, dropped.Y + 0.16, dropped.Z) - CombatEye();
            yaw = Math.Atan2(look.X, look.Z);
            pitch = Math.Atan2(look.Y, Math.Sqrt(look.X * look.X + look.Z * look.Z));
        }
        if (frame == 57)
        {
            QueueCombat(CombatIntent.RecoverGold);
            ExchangeCaptureAction(CombatNotice.PurseRecovered);
            if (survivalStatus.Branches != 5 || bankStatus.Purse is not null)
                throw new InvalidOperationException("Recovering the satchel did not transfer the carried materials.");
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
