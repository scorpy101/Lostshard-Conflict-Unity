using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly ModelVisual3D purseVisual = new();
    private readonly Dictionary<Guid, (LootPileState State, LootPileVisual Loot, ModelVisual3D Visual)> playerLoot = [];
    private BankStatus bankStatus;
    private bool bankMenu;
    private string bankNotice = "";

    private void ClearBank()
    {
        bankStatus = default;
        bankMenu = false;
        bankNotice = "";
        PresentLootPiles([]);
    }

    private void ToggleBank()
    {
        if (inventoryOpen && bankMenu)
        {
            ToggleInventory();
            return;
        }
        if (!inventoryOpen)
            ToggleInventory();
        OpenBankFromInventory();
    }

    private void OpenBankFromInventory()
    {
        clanMenu = clanSocialOpen = false;
        inventoryPanel.Width = 308;
        travelMenu = marketMenu = craftingMenu = false;
        bankMenu = true;
        DrawBank();
    }

    private void DrawBank()
    {
        var controls = new StackPanel();
        var title = TownLayout.InAsh(position.X, position.Z) ? "Chaos bank" : "Blue Gate bank";
        controls.Children.Add(Label(bankStatus.AtBank ? title : "Banking", 23, "#F2E2B4"));
        controls.Children.Add(Label($"Banked {travelStatus.BankGold}   •   Carried {bankStatus.CarriedGold}", 15, "#E8F3EF"));
        controls.Children.Add(Label("Banked gold is protected on defeat.", 12, "#CDE4D9"));
        if (bankStatus.AtBank)
        {
            AddInventoryAction(controls, "Deposit carried gold", () => QueueCombat(CombatIntent.DepositGold));
            AddInventoryAction(controls, "Withdraw up to 10 gold", () => QueueCombat(CombatIntent.WithdrawGold));
            AddInventoryAction(controls, "Open personal bank chest", () => _ = ChangeChest(ChestBlock.BankVault));
        }
        else
        {
            var text = Label("Visit the banker at Blue Gate or Chaos to transfer gold.", 13, "#CDE4D9");
            text.TextWrapping = TextWrapping.Wrap;
            controls.Children.Add(text);
        }
        if (bankStatus.Purse.HasValue)
            AddInventoryAction(controls, "Recover dropped belongings", () => QueueCombat(CombatIntent.RecoverGold));
        controls.Children.Add(Label(bankNotice, 13, "#FFD597"));
        AddInventoryAction(controls, "Back to inventory", () =>
        {
            bankMenu = false;
            UpdateInventory();
        });
        inventoryPanel.Child = controls;
    }

    private void PresentBank(BankStatus status, CombatNotice notice)
    {
        var changed = status != bankStatus;
        bankStatus = status;
        var message = notice switch
        {
            CombatNotice.Withdrew => "Gold withdrawn.",
            CombatNotice.Deposited => "Gold secured in bank.",
            CombatNotice.BankRequired => "Move closer to the banker.",
            CombatNotice.GoldUnavailable => "No gold available for this transfer.",
            CombatNotice.PurseRecovered => "Recovered dropped belongings.",
            CombatNotice.PurseMissing => "No dropped belongings within reach.",
            CombatNotice.LootAlreadyOwned => "Only spare tools remain. You already own them.",
            _ => ""
        };
        if (message.Length > 0)
            bankNotice = message;
        if (bankMenu && (changed || message.Length > 0))
            DrawBank();
    }

    private void PresentLootPiles(LootPileState[] piles)
    {
        foreach (var pile in piles)
        {
            var existing = playerLoot.TryGetValue(pile.Id, out var shown);
            if (existing && shown.State == pile)
                continue;
            var point = pile.Position;
            var loot = new LootPileVisual(point, pile.Gold, pile.Kinds, scatter: !existing);
            var visual = shown.Visual ?? new ModelVisual3D();
            visual.Transform = Located(new Point3D(point.X, point.Y, point.Z), 0);
            visual.Content = loot.Model;
            if (!existing)
                purseVisual.Children.Add(visual);
            playerLoot[pile.Id] = (pile, loot, visual);
        }
        foreach (var (id, shown) in playerLoot)
        {
            if (Array.Exists(piles, pile => pile.Id == id))
                continue;
            purseVisual.Children.Remove(shown.Visual);
            playerLoot.Remove(id);
        }
    }

    private void CaptureTownFrame(int frame)
    {
        if (frame == 6)
        {
            StartPlay(false);
            EnterNetwork(ReadFromCapture(BuildAction.Read, default));
            position = new Point3D(3.1, GroundAt(3.1, 23.1), 23.1);
            yaw = 0;
            pitch = -0.06;
            ToggleCamera();
        }
        if (!playing)
        {
            View(frame / 8.0);
            return;
        }

        if (frame is >= 8 and <= 25)
            TourStep(TownLayout.BlueBankX + 0.72, TownLayout.BlueBankZ, 26 - frame);
        if (frame == 26)
        {
            yaw = -Math.PI / 2;
            pitch = -0.06;
            ToggleBank();
        }
        if (frame == 43)
        {
            if (inventoryOpen)
                ToggleBank();
            localPlayerId = capturePlayerId;
            position = new Point3D(25.3, ChaosCavern.Floor, -22.8);
            yaw = 0.22;
            pitch = -0.04;
        }
        if (frame is >= 45 and <= 67)
            TourStep(TownLayout.AshBankX - 0.5, TownLayout.AshBankZ, 68 - frame);
        if (frame == 68)
            ToggleBank();

        var intent = frame == 30 || frame == 73 ? CombatIntent.WithdrawGold
            : frame == 38 ? CombatIntent.DepositGold : CombatIntent.None;
        var actor = LocalPose();
        var status = Task.Run(async () => (await PresenceWire.ExchangeAsync(actor, intent, server: sessionServer)).Combat)
            .GetAwaiter().GetResult();
        if (frame is 30 or 73 && (status.Bank.CarriedGold != 10 || status.Travel.BankGold != 50) ||
            frame == 38 && (status.Bank.CarriedGold != 0 || status.Travel.BankGold != 60))
            throw new InvalidOperationException($"Town capture missed its bank transaction at frame {frame}: {status.Notice}.");

        PresentSparring(status);
        ViewPlayer();
        if (frame is >= 7 and <= 17)
            EstablishTown(new Point3D(-7 + (frame - 7) * 0.48, 17, 12), new Point3D(2.6, 0.9, 31));
    }

    private void EstablishTown(Point3D from, Point3D to)
    {
        avatar.Content = null;
        SetCamera(from, to - from, 69);
    }

    private void TourStep(double x, double z, int left)
    {
        var currentX = position.X;
        var currentZ = position.Z;
        var nx = currentX + (x - currentX) / left;
        var nz = currentZ + (z - currentZ) / left;
        var aim = Math.Atan2(nx - currentX, nz - currentZ);
        yaw += Math.IEEERemainder(aim - yaw, Math.PI * 2) * 0.11;
        position = new Point3D(nx, TownLayout.InAsh(nx, nz) ? ChaosCavern.Floor : GroundAt(nx, nz), nz);
        gait = 0.75;
        animationTime += 0.125;
        stridePhase += Math.Sqrt(Math.Pow(nx - currentX, 2) + Math.Pow(nz - currentZ, 2)) * 5.4;
    }
}
