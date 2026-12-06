using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureVault(string directory, Action restart)
    {
        var vault = ChestBlock.BankVault;
        var bank = TownBanks.Order;
        var guest = Guid.NewGuid();
        var iron = (int)ChestItem.Iron;
        var (x, z) = bank.Point(0, TownBank.Depth / 2 + 1.6);
        position = new Point3D(x, bank.Floor, z);
        yaw = Math.PI + bank.Facing * Math.PI / 180;
        pitch = -0.03;
        var onset = position;
        Capture(directory, frame =>
        {
            if (frame == 0)
            {
                ExchangeCaptureAction();
                Request(ChestNotice.TooFar);
            }
            if (frame is >= 6 and < 19)
                for (var tick = 0; tick < 9; tick++)
                    Step(1, 0, 3.4, 0.0125);
            if (frame == 19)
            {
                Thread.Sleep(850);
                if (!ExchangeCaptureAction().Combat.Bank.AtBank)
                    throw new InvalidOperationException($"The bank did not recognize the customer at {position}.");
                ToggleBank();
                FindCaptureButton(inventoryPanel, "Open personal bank chest");
                PresentChest(vault, Request(ChestNotice.None));
            }
            if (frame == 31)
            {
                ExchangeCaptureAction();
                var stored = Request(ChestNotice.Changed, ChestAction.Store, 3);
                if (stored.Carried[iron] != 1 || stored.Stored[iron] != 3)
                    throw new InvalidOperationException("Bank storage transferred the wrong amount of iron.");
                PresentChest(vault, stored);
                PresenceWire.ExchangeAsync(LocalPose() with { Id = guest }, server: sessionServer).GetAwaiter().GetResult();
                if (Request(ChestNotice.None, player: guest).Stored[iron] != 0)
                    throw new InvalidOperationException("A second customer could see the first customer's banked items.");
                Request(ChestNotice.NothingToMove, ChestAction.Take, player: guest);
            }
            if (frame == 49)
            {
                restart();
                ExchangeCaptureAction();
                var saved = Request(ChestNotice.None);
                if (saved.Stored[iron] != 3 || saved.Carried[iron] != 1)
                    throw new InvalidOperationException("The vault did not persist across a server restart.");
                var withdrawn = Request(ChestNotice.Changed, ChestAction.Take, 2);
                if (withdrawn.Stored[iron] != 1 || withdrawn.Carried[iron] != 3)
                    throw new InvalidOperationException("The withdrawal did not update the carried and vault balances.");
                PresentChest(vault, withdrawn);
            }
            if (frame == 68)
            {
                ToggleInventory();
                position = onset;
                ExchangeCaptureAction();
                Request(ChestNotice.TooFar);
            }
            animationTime += 0.125;
            ViewPlayer();
        });

        ChestReply Request(ChestNotice expected, ChestAction action = ChestAction.Read, byte count = 1, Guid? player = null)
        {
            var reply = ChestWire.ExchangeAsync(vault, player ?? localPlayerId, action, ChestItem.Iron, count, sessionServer)
                .GetAwaiter().GetResult();
            if (reply.Notice != expected)
                throw new InvalidOperationException($"Vault {action}: expected {expected}, received {reply.Notice}.");
            return reply;
        }
    }
}
