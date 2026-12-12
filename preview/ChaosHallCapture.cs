using System.IO;
using System.Text.Json;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureChaosHall(string directory)
    {
        var temp = Path.Combine(Path.GetTempPath(), "lostshard-chaos-hall-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        var save = Path.Combine(temp, "world.json");
        File.WriteAllText(save, JsonSerializer.Serialize(new
        {
            Blocks = Array.Empty<WorldBlock>(), Plots = Array.Empty<LandPlot>(),
            Travel = new[] { new { Player = PlayerIdentity.PublicId(localPlayerId), Marks = new TravelPoint?[3], CarriedGold = 14 } }
        }));
        try
        {
            using var host = new IsolatedPlaytestHost(save);
            sessionServer = host.Target;
            networked = captureServer = true;
            Capture(directory, CaptureChaosHallFrame);
        }
        finally
        {
            File.Delete(save);
            File.Delete(save + ".tmp");
            File.Delete(save + ".lock");
            Directory.Delete(temp);
        }
    }

    private void CaptureChaosHallFrame(int frame)
    {
        var merchant = frame < 40 ? ChaosHall.Smith : ChaosHall.MagicShop;
        if (frame == 0)
        {
            StartPlay(false);
            EnterNetwork(ReadFromCapture(BuildAction.Read, default));
        }
        if (frame % 40 == 0)
        {
            position = new Point3D(merchant.X, merchant.Y, merchant.Z + 1.6);
            yaw = Math.PI;
            grounded = true;
            verticalSpeed = 0;
        }
        if (frame % 40 is >= 1 and <= 10)
            for (var tick = 0; tick < 7; tick++)
                Step(1, 0, 1.6, 0.0125);
        if (frame % 40 == 11 && (!ChaosHall.Near(HallPosition(), merchant, 1.6f) ||
            Math.Abs(position.Y - ChaosCavern.Floor) > 0.02))
            throw new InvalidOperationException($"The merchant is unreachable on the Chaos floor: {merchant}.");
        if (frame == 51)
        {
            if (ExchangeCaptureAction().Combat.Market is not { Kind: MarketKind.Hub } shop ||
                shop.X != merchant.X || shop.Z != merchant.Z)
                throw new InvalidOperationException("Marvin's counter did not open the Chaos market.");
            ToggleMarketMenu();
            foreach (var offer in BuilderMarket.Offers)
            {
                PressCaptureButton($"Buy {offer.Pieces} {offer.Item}");
                if (ExchangeCaptureAction(CombatNotice.BuilderBundleBought).Combat.Survival.MaterialCount(offer.Material) != offer.Pieces)
                    throw new InvalidOperationException($"Marvin did not deliver the purchased {offer.Item}.");
            }
            if (bankStatus.CarriedGold != 0)
                throw new InvalidOperationException("Marvin did not charge the listed prices from carried gold.");
            PressCaptureButton("Buy 8 glass blocks");
            ExchangeCaptureAction(CombatNotice.NeedCarriedGold);
        }
        pitch = -0.02;
        ViewPlayer();
    }
}
