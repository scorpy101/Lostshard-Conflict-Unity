using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private bool travelMenu;
    private bool spellbookPage;
    private TravelStatus travelStatus;

    private void ClearTravel()
    {
        travelMenu = spellbookPage = false;
        travelStatus = default;
        DrawTravelGate();
        publicCrossingVisual.Children.Clear();
    }

    private void ToggleTravelMenu()
    {
        if (inventoryOpen && travelMenu)
        {
            ToggleInventory();
            return;
        }

        if (!inventoryOpen)
            ToggleInventory();
        OpenTravelFromInventory();
    }

    private void OpenTravelFromInventory() => SetTravelPage(spellbook: false);

    private void OpenSpellbook()
    {
        if (!inventoryOpen)
            ToggleInventory();
        SetTravelPage(spellbook: true);
    }

    private void SetTravelPage(bool spellbook)
    {
        clanMenu = clanSocialOpen = false;
        skillsOpen = operatorMenuOpen = plotManagement = false;
        spellbookPage = spellbook;
        inventoryPanel.Width = spellbook ? 520 : 410;
        marketMenu = false;
        craftingMenu = bankMenu = false;
        travelMenu = true;
        DrawTravelMenu();
    }

    private void DrawTravelMenu()
    {
        if (spellbookPage)
        {
            DrawSpellbook();
            return;
        }
        var controls = new StackPanel();
        controls.Children.Add(Label("Marks and Recall", 23, "#F2E2B4"));
        controls.Children.Add(Label($"Rune dust {travelStatus.RuneDust}  •  Bank gold {travelStatus.BankGold}", 14, "#CDE4D9"));
        controls.Children.Add(Label("Recall costs 25 mana and one rune dust.", 12, "#CDE4D9"));
        controls.Children.Add(Label("Hold still while it casts.", 12, "#CDE4D9"));
        for (var i = 0; i < 3; i++)
        {
            var slot = i;
            var marked = (travelStatus.Marks & (1 << slot)) != 0;
            var row = new UniformRow();
            row.Children.Add(Label($"Mark {slot + 1}  •  {(marked ? "Saved" : "Empty")}", 14, "#F0E9CC"));
            AddInventoryAction(row, marked ? "Replace" : "Save", () => QueueCombat((CombatIntent)((int)CombatIntent.Mark1 + slot)));
            if (marked)
                AddInventoryAction(row, "Recall", () =>
                {
                    QueueCombat((CombatIntent)((int)CombatIntent.Recall1 + slot));
                    ToggleInventory();
                });
            if (marked && huntStatus.KnowsGate)
                AddInventoryAction(row, "Gate", () =>
                {
                    QueueCombat((CombatIntent)((int)CombatIntent.Gate1 + slot));
                    ToggleInventory();
                });
            controls.Children.Add(row);
        }
        AddInventoryAction(controls, "Back to inventory", () =>
        {
            travelMenu = false;
            UpdateInventory();
        });
        inventoryPanel.Child = controls;
    }

    private void PresentTravel(TravelStatus status)
    {
        var update = status != travelStatus;
        travelStatus = status;
        if (status.Relocation is { } point && (update || new Point3D(point.X, point.Y, point.Z) != position))
        {
            position = new Point3D(point.X, point.Y, point.Z);
            lastFooting = null;
            verticalSpeed = 0;
            swimming = false;
            grounded = true;
            if (update)
                FaceChaosPassage(point);
        }
        if (update && travelMenu)
            DrawTravelMenu();
        if (update)
            DrawTravelGate();
    }

    private void FaceChaosPassage(TravelPoint point)
    {
        if (point == PublicCrossing.Order.Arrival)
            yaw = Math.PI / 2;
        else if (point == PublicCrossing.Chaos.Arrival)
            yaw = -Math.PI / 2;
        else if (point == ChaosCavern.Back.Cavern || point == ChaosCavern.Back.Surface)
            yaw = point.Y < 0 ? -Math.PI / 2 : Math.PI / 2;
        else if (point == ChaosCavern.Skull.Cavern || point == ChaosCavern.Skull.Surface)
            yaw = point.Y < 0 ? Math.PI : 0;
    }

    private void CaptureTravelFrame(int frame)
    {
        if (frame == 7)
        {
            StartPlay(false);
            EnterNetwork(ReadFromCapture(BuildAction.Read, default));
            position = new Point3D(-11.2, GroundAt(-11.2, 5.4), 5.4);
            yaw = Math.PI;
            pitch = -0.25;
            ToggleCamera();
            plotBordersVisible = true;
        }
        if (!playing)
        {
            View(frame / 8.0);
            return;
        }

        var local = LocalPose();
        const float ownerX = -12.25f;
        const float ownerZ = 5.1f;
        var owner = local with { Id = capturePlayerId, X = ownerX,
            Y = (float)GroundAt(ownerX, ownerZ), Z = ownerZ };
        if (frame == 9)
        {
            var claim = RequestFromCapture(BuildAction.Claim, default, owner);
            if (!claim.Accepted)
                throw new InvalidOperationException("Travel capture could not claim the test plot.");
            AcceptSnapshot(claim);
        }
        if (frame is 16 or 25 or 33)
            ToggleTravelMenu();

        if (frame is >= 37 and <= 43)
        {
            Step(0, 1, 3.7, 0.125);
            local = LocalPose();
        }
        var action = frame == 18 ? CombatIntent.Mark1
            : frame == 26 ? CombatIntent.Recall1
            : frame == 35 ? CombatIntent.Mark2
            : frame == 46 ? CombatIntent.Recall2 : CombatIntent.None;
        if (frame == 55 && inventoryOpen)
            ToggleInventory();

        var result = Task.Run(async () =>
        {
            TravelStatus? plotOwner = null;
            if (frame == 23)
                plotOwner = (await PresenceWire.ExchangeAsync(owner, CombatIntent.Cleanse)).Combat.Travel;
            var update = await PresenceWire.ExchangeAsync(local, action);
            if (frame == 60 && update.Combat.Travel.Relocation is null && update.Combat.Travel.RuneDust == 4)
            {
                await Task.Delay(1780);
                update = await PresenceWire.ExchangeAsync(local);
            }
            return (update, plotOwner);
        }).GetAwaiter().GetResult();

        if (frame == 23 && (result.plotOwner?.BankGold != 40 || result.update.Combat.Travel.Marks != 0) ||
            frame == 26 && result.update.Combat.Notice != CombatNotice.MarkMissing ||
            frame == 60 && result.update.Combat.Travel.RuneDust != 3)
            throw new InvalidOperationException($"Travel capture failed its server checks at frame {frame}.");

        PresentSparring(result.update.Combat);
        DrawSparring(0.125);
        ViewPlayer();
    }

    private sealed class UniformRow : System.Windows.Controls.Primitives.UniformGrid
    {
        public UniformRow()
        {
            Columns = 3;
            Margin = new Thickness(0, 5, 0, 0);
            VerticalAlignment = VerticalAlignment.Center;
        }
    }
}
