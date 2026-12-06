using System.Windows.Controls;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private CombatSkills combatSkills;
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
        panel.Children.Add(Label("Gathering", 17, "#F2E2B4"));
        panel.Children.Add(Label($"◆ Mining {survivalStatus.Mining}/20 • Train by mining deposits.", 12, "#CDE4D9"));
        panel.Children.Add(Label($"◆ Woodcutting {survivalStatus.Woodcutting}/20 • Train by felling trunks.", 12, "#CDE4D9"));
        if (skillNotice.Length > 0)
            panel.Children.Add(Label(skillNotice, 13, "#FFD597"));
        AddInventoryAction(panel, "Back to inventory", UpdateInventory);
        inventoryPanel.Child = panel;

        void AddSkillRow(string icon, string name, int points, Action lower)
        {
            panel.Children.Add(Label($"{icon} {name} {points}/{CombatSkills.PerSkillCap}", 14, "#E8F3EF"));
            panel.Children.Add(Label(name switch
            {
                "Swordsmanship" => "Sword hits train the skill and increase sword damage.",
                "Magery" => "Successful casts train the skill and strengthen Firebolt.",
                _ => "Landing punches trains the skill and increases fist damage."
            }, 12, "#CDE4D9"));
            AddInventoryAction(panel, $"Lower {name} by 1", lower);
            ((Button)panel.Children[^1]).IsEnabled = points > 0;
        }
    }

    private void PresentSkills(CombatStatus status)
    {
        var current = new CombatSkills(status.Swordsmanship, status.Magery, status.Brawling);
        var changed = current != combatSkills;
        combatSkills = current;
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
