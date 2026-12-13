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
        ("Screech", "20 mana, 1 ember and 1 rune dust. Nearby mobs retreat for ten seconds."),
        ("Gate Travel", "Magery level 40. Spend 25 mana, 1 rune dust, and 1 stick to open a two-way gate to a saved mark for ten seconds."),
        ("Moon Jump", $"Magery level {SkillTiers.Level(MoonJumpRules.MageryRequired)}. Spend {MoonJumpRules.Mana} mana, 1 feather and 1 rune dust to jump higher for ten seconds. Two-second cooldown.")
    ];
    private int spellbookSelection;

    private void DrawSpellbook()
    {
        var controls = new StackPanel();
        controls.Children.Add(Label("Spellbook", 23, "#F2E2B4"));
        var entryPanel = new StackPanel();
        var list = new UniformGrid { Columns = 3, Margin = new Thickness(0, 8, 0, 8) };
        for (var i = 0; i < spells.Length; i++)
        {
            var index = i;
            var tab = GameButton(spells[i].Name);
            tab.Click += (_, _) =>
            {
                spellbookSelection = index;
                PresentSpell();
            };
            list.Children.Add(tab);
        }
        controls.Children.Add(list);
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
        PresentSpell();

        void PresentSpell()
        {
            var (name, detail) = spells[spellbookSelection];
            var intent = ResolveSpell(name)!.Value.Intent;
            for (var index = 0; index < list.Children.Count; index++)
                ((Button)list.Children[index]).BorderBrush = Brush(index == spellbookSelection ? "#D5BC8E" : "#445567");
            entryPanel.Children.Clear();
            var description = Label(detail, 13, "#E8F3EF");
            description.TextWrapping = TextWrapping.Wrap;
            entryPanel.Children.Add(description);
            if (!KnowsSpell(intent))
            {
                var (scrolls, learn, source) = intent switch
                {
                    CombatIntent.Light => (huntStatus.LightScrolls, CombatIntent.LearnLight, "Fieldhen"),
                    CombatIntent.Screech => (huntStatus.ScreechScrolls, CombatIntent.LearnScreech, "Cragwolf"),
                    CombatIntent.Gate1 => (huntStatus.GateScrolls, CombatIntent.LearnGate, "Emberwisp"),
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
                CombatIntent.MoonJump => $"Feathers {huntStatus.Feathers}  |  Rune dust {travelStatus.RuneDust}",
                CombatIntent.Gate1 => $"Rune dust {travelStatus.RuneDust}  |  Sticks {survivalStatus.Branches}",
                _ => $"Embers {currentEmbers}"
            };
            entryPanel.Children.Add(Label(reagent, 13, "#CDE4D9"));
            if (intent == CombatIntent.Gate1)
            {
                entryPanel.Children.Add(Label("Choose a saved mark. Anyone nearby can press E to step through.", 12, "#CDE4D9"));
                var gates = new UniformGrid { Columns = 3 };
                for (var i = 0; i < 3; i++)
                {
                    var mark = i + 1;
                    if ((travelStatus.Marks & (1 << i)) != 0)
                        AddInventoryAction(gates, $"Open to mark {mark}", () =>
                        {
                            ToggleInventory();
                            RunSpell($"Gate {mark}");
                        });
                }
                entryPanel.Children.Add(gates);
                entryPanel.Children.Add(Label("Use /bind gate 1, /bind gate 2, or /bind gate 3 to bind a mark to a stick.", 12, "#CDE4D9"));
                return;
            }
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
