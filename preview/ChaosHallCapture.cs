using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureChaosHallFrame(int frame)
    {
        var merchant = frame < 40 ? ChaosHall.Smith : ChaosHall.MagicShop;
        if (frame == 0)
            StartPlay(false);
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
        pitch = -0.02;
        ViewPlayer();
    }
}
