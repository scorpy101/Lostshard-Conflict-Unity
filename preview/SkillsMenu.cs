using System.Windows.Controls;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private CombatSkills combatSkills;
    private TradeSkills tradeSkills;
    private bool skillsOpen;
    private string skillNotice = "";

    private void OpenSkills()
    {
        skillsOpen = true;
        plotManagement = false;
        bankMenu = marketMenu = travelMenu = craftingMenu = clanMenu = clanSocialOpen = false;
        inventoryPanel.Width = 360;
        var panel = new StackPanel();
        panel.Children.Add(Label("Skills", 23, "#F2E2B4"));
        panel.Children.Add(Label($"Combat points {combatSkills.Total}/{CombatSkills.TotalCap}", 14, "#CDE4D9"));
        AddSkillRow("⚔", "Swordsmanship", combatSkills.Swordsmanship, () => QueueCombat(CombatIntent.LowerSwordsmanship));
        AddSkillRow("✦", "Magery", combatSkills.Magery, () => QueueCombat(CombatIntent.LowerMagery));
        AddSkillRow("✊", "Brawling", combatSkills.Brawling, () => QueueCombat(CombatIntent.LowerBrawling));
        AddSkillRow("➶", "Archery", combatSkills.Archery, () => QueueCombat(CombatIntent.LowerArchery));
        panel.Children.Add(Label("Gathering", 17, "#F2E2B4"));
        panel.Children.Add(Label($"◆ Mining {survivalStatus.Mining}/20 • Train by mining deposits.", 12, "#CDE4D9"));
        panel.Children.Add(Label($"◆ Lumberjacking {survivalStatus.Woodcutting}/20 • Train by felling trunks.", 12, "#CDE4D9"));
        panel.Children.Add(Label($"◆ Blacksmithy {tradeSkills.Blacksmithy}/20 • Craft stone and metal equipment.", 12, "#CDE4D9"));
        panel.Children.Add(Label($"◆ Survivalism {tradeSkills.Survivalism}/20 • Craft campfires and cook meat.", 12, "#CDE4D9"));
        panel.Children.Add(Label($"◆ Fishing {tradeSkills.Fishing}/20 • Watch your float and reel in a bite.", 12, "#CDE4D9"));
        panel.Children.Add(Label($"◆ Taming {tradeSkills.Taming}/20 • Crouch and offer berries to a hare or hen.", 12, "#CDE4D9"));
        if (outdoors.Companion is { } species)
        {
            panel.Children.Add(Label($"Companion  ·  {HuntRules.Name(species)}", 14, "#F2E2B4"));
            bool confirm = false;
            var release = GameButton("Release companion…");
            release.Click += (_, _) =>
            {
                if (confirm)
                    QueueCombat(CombatIntent.ReleaseCompanion);
                else
                {
                    confirm = true;
                    release.Content = "Confirm release";
                }
            };
            panel.Children.Add(release);
        }
        if (skillNotice.Length > 0)
            panel.Children.Add(Label(skillNotice, 13, "#FFD597"));
        AddInventoryAction(panel, "Back to inventory", UpdateInventory);
        inventoryPanel.Child = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

        void AddSkillRow(string icon, string name, int points, Action lower)
        {
            panel.Children.Add(Label($"{icon} {name} {points}/{CombatSkills.PerSkillCap}", 14, "#E8F3EF"));
            panel.Children.Add(Label(name switch
            {
                "Swordsmanship" => "Sword hits train the skill and increase sword damage.",
                "Magery" => "Successful casts train the skill and strengthen Firebolt.",
                "Archery" => "Bow hits increase arrow damage.",
                _ => "Landing punches trains the skill and increases fist damage."
            }, 12, "#CDE4D9"));
            AddInventoryAction(panel, $"Lower {name} by 1", lower);
            ((Button)panel.Children[^1]).IsEnabled = points > 0;
        }
    }

    private void PresentSkills(CombatStatus status)
    {
        var current = new CombatSkills(status.Swordsmanship, status.Magery, status.Brawling, status.Outdoors.Archery);
        var changed = current != combatSkills || status.TradeSkills != tradeSkills;
        combatSkills = current;
        tradeSkills = status.TradeSkills;
        if (!skillsOpen)
            return;
        var notice = status.Notice switch
        {
            CombatNotice.SkillLowered => "A combat skill point is available to train again.",
            CombatNotice.SkillAtZero => "That skill is already at zero.",
            CombatNotice.TravelSaveFailed => "The server could not save the skill change.",
            _ => ""
        };
        if (notice.Length > 0)
            skillNotice = notice;
        if (changed || notice.Length > 0)
            OpenSkills();
    }
}
