using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureChaosHallFrame(int frame)
    {
        var entry = ChaosHall.Entry;
        if (frame == 0)
        {
            networked = true;
            StartPlay(false);
            EnterNetwork(ReadFromCapture(BuildAction.Read, default));
            starterGuideEnabled = false;
            position = new Point3D(entry.X + 1.5, entry.Y, entry.Z);
            QueueCombat(CombatIntent.UseChaosStair);
            ExchangeCaptureAction(CombatNotice.ChaosStairRequired);
            yaw = -Math.PI / 2;
            pitch = -0.11;
        }

        if (frame is >= 2 and <= 7)
            for (var i = 0; i < 6; i++)
                Step(1, 0, 3.7, 0.0125);

        if (frame == 10)
        {
            if (ChaosStairPrompt() is null)
                throw new InvalidOperationException("The Old Hall had no entrance prompt.");
            QueueCombat(CombatIntent.UseChaosStair);
            ExchangeCaptureAction(CombatNotice.ChaosHallEntered);
            if (!ChaosHall.IsOpen(position.X, position.Y + 1.48, position.Z) ||
                ExcavationRules.NaturalAt(position.X, position.Y + 0.7, position.Z) ||
                !ExcavationRules.NaturalAt(position.X, position.Y - 0.10, position.Z))
                throw new InvalidOperationException("The server sent the adventurer to an invalid hall landing.");
        }

        if (frame is >= 11 and <= 21 or >= 33 and <= 40)
            WalkHallToward(ChaosHall.AtSource(379, 42, 77));
        else if (frame is >= 22 and <= 28)
            WalkHallToward(ChaosHall.AtSource(379, 42, 84));
        else if (frame is >= 41 and <= 55 or >= 68 and <= 74)
            WalkHallToward(ChaosHall.AtSource(393, 42, 77));
        else if (frame is >= 56 and <= 63)
            WalkHallToward(ChaosHall.AtSource(393, 42, 71));
        else if (frame is >= 75 and <= 79)
            WalkHallToward(ChaosHall.Landing);

        var update = ExchangeCaptureAction();
        if (frame == 29 && (!update.Combat.Survival.NearWorkbench || ChaosPrompt()?.Contains("Bunt") != true))
            throw new InvalidOperationException($"Bunt's smithy was unreachable from the Old Hall: {position}.");
        if (frame == 64)
        {
            if (update.Combat.Market.X != ChaosHall.MagicShop.X || ChaosPrompt()?.Contains("Marvin") != true)
                throw new InvalidOperationException($"Marvin's magic shop was unreachable from the Old Hall: {position}.");
            QueueCombat(CombatIntent.ShopBuy);
            ExchangeCaptureAction(CombatNotice.VendorNeedGold);
            ToggleMarketMenu();
        }
        if (frame == 67)
            ToggleMarketMenu();
        if (frame == 79)
        {
            QueueCombat(CombatIntent.UseChaosStair);
            ExchangeCaptureAction(CombatNotice.ChaosHallLeft);
            if (Math.Abs(position.Y - entry.Y) > 0.1)
                throw new InvalidOperationException("The Old Hall exit failed to return to the Chaos refuge.");
            yaw = Math.PI;
        }

        ViewPlayer();
    }

    private void WalkHallToward(TravelPoint point)
    {
        for (var tick = 0; tick < 8; tick++)
        {
            var x = point.X - position.X;
            var z = point.Z - position.Z;
            var distance = Math.Sqrt(x * x + z * z);
            if (distance <= 0.018)
                return;
            yaw = Math.Atan2(x, z);
            Step(1, 0, Math.Min(6, distance / 0.0125), 0.0125);
        }
    }
}
