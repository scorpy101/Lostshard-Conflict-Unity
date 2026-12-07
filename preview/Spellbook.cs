using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static readonly (string Name, string Detail)[] spells =
    [
        ("Firebolt", "18 mana and 1 ember. Aim at your target while casting."),
        ("Teleport", "10 mana and 1 feather. Travel up to 24 units toward a safe landing, even when aiming into open air."),
        ("Light", "5 mana and 1 coal. Light follows you for ten seconds."),
        ("Mend", "23 mana and 1 petal. Restore up to 34 health."),
        ("Screech", "20 mana, 1 ember and 1 rune dust. Nearby mobs retreat for ten seconds.")
    ];
    private int spellbookSelection;

    private void DrawSpellbook()
    {
        var controls = new StackPanel();
        controls.Children.Add(Label("Spellbook", 23, "#F2E2B4"));
        var list = new ComboBox { Margin = new Thickness(0, 8, 0, 8) };
        foreach (var entry in spells)
            list.Items.Add(entry.Name);
        list.SelectedIndex = spellbookSelection;
        controls.Children.Add(list);
        var entryPanel = new StackPanel();
        controls.Children.Add(entryPanel);
        var actions = new UniformGrid { Columns = 2 };
        AddInventoryAction(actions, "Marks and Recall", OpenTravelFromInventory);
        AddInventoryAction(actions, "Back to inventory", () =>
        {
            spellbookPage = travelMenu = false;
            UpdateInventory();
        });
        controls.Children.Add(actions);
        inventoryPanel.Child = controls;
        list.SelectionChanged += (_, _) =>
        {
            spellbookSelection = Math.Max(0, list.SelectedIndex);
            PresentSpell();
        };
        PresentSpell();

        void PresentSpell()
        {
            var (name, detail) = spells[spellbookSelection];
            var intent = ResolveSpell(name)!.Value.Intent;
            entryPanel.Children.Clear();
            entryPanel.Children.Add(Label(detail, 13, "#E8F3EF"));
            if (!KnowsSpell(intent))
            {
                var (scrolls, learn, source) = intent switch
                {
                    CombatIntent.Light => (huntStatus.LightScrolls, CombatIntent.LearnLight, "Fieldhen"),
                    CombatIntent.Screech => (huntStatus.ScreechScrolls, CombatIntent.LearnScreech, "Cragwolf"),
                    _ => (huntStatus.MendScrolls, CombatIntent.LearnMend, "Emberwisp")
                };
                if (scrolls != 0)
                    AddInventoryAction(entryPanel, $"Learn {name} scroll", () => QueueCombat(learn));
                else
                    entryPanel.Children.Add(Label($"Learn from a {source} drop.", 13, "#FFD597"));
                return;
            }

            var reagent = intent switch
            {
                CombatIntent.Light => $"Coal {survivalStatus.Coal}",
                CombatIntent.Mend => $"Petals {huntStatus.Petals}",
                CombatIntent.Screech => $"Embers {currentEmbers}  |  Rune dust {travelStatus.RuneDust}",
                CombatIntent.Teleport => $"Feathers {huntStatus.Feathers}",
                _ => $"Embers {currentEmbers}"
            };
            entryPanel.Children.Add(Label(reagent, 13, "#CDE4D9"));
            var buttons = new UniformGrid { Columns = 2 };
            AddInventoryAction(buttons, $"Cast {name}", () =>
            {
                ToggleInventory();
                RunSpell(name);
            });
            if (HasSelectedStick)
                AddInventoryAction(buttons, $"Bind to slot {activeSlot + 1}", () =>
                {
                    BindSpell(name, intent);
                    PresentSpell();
                });
            else
                entryPanel.Children.Add(Label("Select a stick before opening the spellbook to bind a spell.", 12, "#CDE4D9"));
            if (HasSelectedStick && quickSlots[activeSlot].Spell == name)
                entryPanel.Children.Add(Label($"Bound to slot {activeSlot + 1}", 12, "#F2E2B4"));
            entryPanel.Children.Add(buttons);
        }
    }
}
