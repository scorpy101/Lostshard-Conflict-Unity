using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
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
        inventoryPanel.Width = 670;
        var panel = new StackPanel();
        panel.Children.Add(MenuTitle("Skills"));
        var columns = new UniformGrid { Columns = 2, Margin = new Thickness(0, 5, 0, 4) };
        var combat = new StackPanel { Margin = new Thickness(0, 0, 10, 0) };
        var trades = new StackPanel { Margin = new Thickness(10, 0, 0, 0) };
        columns.Children.Add(combat);
        columns.Children.Add(trades);
        panel.Children.Add(columns);
        combat.Children.Add(Label($"Combat points {combatSkills.Total}/{CombatSkills.TotalCap}", 15, "#F2E2B4"));
        AddSkillRow("⚔", "Swordsmanship", combatSkills.Swordsmanship, () => QueueCombat(CombatIntent.LowerSwordsmanship));
        AddSkillRow("✦", "Magery", combatSkills.Magery, () => QueueCombat(CombatIntent.LowerMagery));
        AddSkillRow("✊", "Brawling", combatSkills.Brawling, () => QueueCombat(CombatIntent.LowerBrawling));
        AddSkillRow("➶", "Archery", combatSkills.Archery, () => QueueCombat(CombatIntent.LowerArchery));
        trades.Children.Add(Label("Craft and survival", 15, "#F2E2B4"));
        AddTrade("Mining", survivalStatus.Mining, "Mine stone and metal deposits.");
        AddTrade("Lumberjacking", survivalStatus.Woodcutting, "Fell trunks and collect timber.");
        AddTrade("Blacksmithy", tradeSkills.Blacksmithy, "Craft stone and metal equipment.");
        AddTrade("Survivalism", tradeSkills.Survivalism, "Craft campfires and cook food.");
        AddTrade("Fishing", tradeSkills.Fishing, "Watch your float and reel in a bite.");
        AddTrade("Taming", tradeSkills.Taming, "Crouch and offer berries to a hare or hen.");
        if (outdoors.Companion is { } species)
        {
            combat.Children.Add(Label($"Companion  ·  {HuntRules.Name(species)}", 14, "#F2E2B4"));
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
            combat.Children.Add(release);
        }
        if (skillNotice.Length > 0)
            panel.Children.Add(Label(skillNotice, 13, "#FFD597"));
        AddInventoryAction(panel, "Back to inventory", UpdateInventory);
        inventoryPanel.Child = panel;

        void AddTrade(string name, int points, string detail)
        {
            trades.Children.Add(Label($"{name}  {points}/20", 14, "#E8F3EF"));
            trades.Children.Add(Label(detail, 12, "#CDE4D9"));
        }

        void AddSkillRow(string icon, string name, int points, Action lower)
        {
            var row = new DockPanel { Margin = new Thickness(0, 2, 0, 0) };
            var reduce = GameButton("−1");
            reduce.IsEnabled = points > 0;
            reduce.ToolTip = $"Lower {name} by 1";
            System.Windows.Automation.AutomationProperties.SetName(reduce, $"Lower {name} by 1");
            reduce.Click += (_, _) => lower();
            DockPanel.SetDock(reduce, Dock.Right);
            row.Children.Add(reduce);
            row.Children.Add(Label($"{icon} {name}  {points}/{CombatSkills.PerSkillCap}", 14, "#E8F3EF"));
            combat.Children.Add(row);
            combat.Children.Add(Label(name switch
            {
                "Swordsmanship" => "Sword hits train the skill and increase sword damage.",
                "Magery" => "Successful casts train the skill and strengthen Firebolt.",
                "Archery" => "Bow hits increase arrow damage.",
                _ => "Landing punches trains the skill and increases fist damage."
            }, 12, "#CDE4D9"));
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
