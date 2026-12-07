using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureBankInteriorFrame(int frame)
    {
        var phase = frame % 40;
        var bank = frame < 40 ? TownBanks.Order : TownBanks.Chaos;
        if (frame == 0)
        {
            StartPlay(false);
            var order = TownBanks.Order;
            foreach (var lane in new[] { -2.8, 0.0, 2.8 })
            {
                StartAt(order, lane, 2.4);
                grounded = true;
                verticalSpeed = 0;
                for (var i = 0; i < 86; i++)
                    Step(1, 0, 3.4, 0.0125);
                if (order.Local(position.X, position.Z).Forward > TownBank.Depth / 2 - 1.1)
                    throw new InvalidOperationException($"The Order bank's entrance was obstructed at lane {lane}: {position}.");
            }
            foreach (var guard in OrderGuardPosts.All)
                if (order.Covers(guard.X, guard.Z) ||
                    (guard.Name is "Isaac" or "John") &&
                    Math.Abs(order.Local(guard.X, guard.Z).Forward - TownBank.Depth / 2) > 1.2)
                    throw new InvalidOperationException($"Guard {guard.Name} was not placed outside the bank.");
        }
        if (phase == 0)
        {
            StartAt(bank, 0, 2.85);
            grounded = true;
            verticalSpeed = 0;
            nextLightUpdate = 0;
            var flank = bank.Point(TownBank.Width / 2 - 0.16, 1.25);
            foreach (var counter in bank.Counters)
            {
                var customer = bank.Point(counter, 1);
                var stall = bank.Point(counter, 0);
                if (!TownLayout.InBank(customer.X, bank.Floor, customer.Z) ||
                    !TownLayout.SolidStructure(stall.X, bank.Floor + 0.65, stall.Z))
                    throw new InvalidOperationException("A bank teller had no reachable service position or counter.");
            }
            if (!TownLayout.SolidStructure(flank.X, bank.Floor + 1.18, flank.Z))
                throw new InvalidOperationException("The bank's exterior wall was passable.");
        }

        if (phase is >= 4 and <= 23)
            for (var tick = 0; tick < 8; tick++)
                Step(1, 0, 3.15, 0.0125);
        if (phase == 24 && (bank.Local(position.X, position.Z).Forward >= TownBank.Depth / 2 - 0.50 ||
            !TownLayout.InBank(position.X, position.Y, position.Z)))
            throw new InvalidOperationException($"Could not walk to the {(bank.Chaos ? "Chaos" : "Order")} bank counter: {position}.");

        pitch = phase < 8 ? 0.20 : phase < 19 ? 0.12 : 0.015;
        if (phase >= 27)
            yaw = Math.PI + bank.Facing * Math.PI / 180 + (phase - 27) * 0.057;
        AnimateClouds(frame * 0.125);
        ViewPlayer();
        if (phase == 12 && !townLabels.Any(entry =>
            bank.TellerNames.Contains(entry.Key.Text) && entry.Value.Visibility == System.Windows.Visibility.Visible &&
            entry.Value.Child is System.Windows.Controls.TextBlock text &&
            text.Text.EndsWith(" [Banker]", StringComparison.Ordinal)))
            throw new InvalidOperationException("The visible bank tellers did not have Banker nameplates.");

        void StartAt(TownBank target, double across, double outside)
        {
            var (x, z) = target.Point(across, TownBank.Depth / 2 + outside);
            position = new Point3D(x, target.Floor, z);
            yaw = Math.PI + target.Facing * Math.PI / 180;
        }
    }
}
