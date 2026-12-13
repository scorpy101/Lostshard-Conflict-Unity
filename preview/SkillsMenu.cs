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
    private string? selectedSkill;

    private void OpenSkills()
    {
        if (!skillsOpen)
            selectedSkill = null;
        skillsOpen = true;
        plotManagement = false;
        bankMenu = marketMenu = travelMenu = craftingMenu = clanMenu = clanSocialOpen = false;
        inventoryPanel.Width = 670;
        var panel = new StackPanel();
        panel.Children.Add(MenuTitle(selectedSkill ?? "Skills"));
        if (selectedSkill is { } selection)
        {
            DrawSkillTiers(panel, selection);
            inventoryPanel.Child = panel;
            return;
        }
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
            AddInventoryAction(trades, $"{name}   ·   Level {SkillTiers.Level(points)}", () => ShowTiers(name));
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
            var details = GameButton($"{icon}  {name}   ·   Level {SkillTiers.Level(points)}");
            System.Windows.Automation.AutomationProperties.SetName(details, $"{name} tiers");
            details.Click += (_, _) => ShowTiers(name);
            row.Children.Add(details);
            combat.Children.Add(row);
            combat.Children.Add(Label(name switch
            {
                "Swordsmanship" => "Sword hits train the skill and increase sword damage.",
                "Magery" => "Successful casts train the skill and strengthen Firebolt.",
                "Archery" => "Bow hits increase arrow damage.",
                _ => "Landing punches trains the skill and increases fist damage."
            }, 12, "#CDE4D9"));
        }

        void ShowTiers(string skill)
        {
            selectedSkill = skill;
            OpenSkills();
        }
    }

    private void DrawSkillTiers(Panel panel, string name)
    {
        var points = name switch
        {
            "Swordsmanship" => combatSkills.Swordsmanship,
            "Magery" => combatSkills.Magery,
            "Brawling" => combatSkills.Brawling,
            "Archery" => combatSkills.Archery,
            "Mining" => survivalStatus.Mining,
            "Lumberjacking" => survivalStatus.Woodcutting,
            "Blacksmithy" => tradeSkills.Blacksmithy,
            "Survivalism" => tradeSkills.Survivalism,
            "Fishing" => tradeSkills.Fishing,
            _ => tradeSkills.Taming
        };
        var currentTier = SkillTiers.Tier(points);
        panel.Children.Add(Label($"Level {SkillTiers.Level(points)} / 100", 15, "#E8F3EF"));
        for (var tier = 0; tier <= SkillTiers.MaximumTier; tier++)
        {
            var at = tier * SkillTiers.PointsPerTier;
            var description = name switch
            {
                "Swordsmanship" => $"{Chance(SkillTiers.SwordBleedChance(at))} chance to inflict a bleeding wound in PvP.",
                "Brawling" => $"{Chance(SkillTiers.FistStunChance(at))} chance to stun a player for ¾ second.",
                "Archery" => $"{Chance(SkillTiers.ArrowPierceChance(at))} armor pierce · {Chance(SkillTiers.ArrowKnockbackChance(at))} knockback.",
                "Mining" => SkillTiers.BuildingStoneYield(at) is > 0 and var yield
                    ? $"{Chance(SkillTiers.BonusOreChance(at))} extra ore chance · {yield} building stone per outcrop."
                    : $"{Chance(SkillTiers.BonusOreChance(at))} extra ore chance. Building stone unlocks at 50.",
                "Lumberjacking" => $"{Chance(SkillTiers.BonusTimberChance(at))} extra timber chance · +{SkillTiers.AxeDamageBonus(at)} axe damage.",
                "Fishing" => $"{SkillTiers.FishPerCatch(at)} fish per catch · {SkillTiers.FishingBiteWindow(at) / 1000d:F2}s to reel in a bite.",
                "Taming" => $"{SkillTiers.TamingBerryCost(at)} berries to approach and tame a hare or hen.",
                "Magery" => $"Firebolt damage {23 + at} before other effects.",
                "Blacksmithy" => SkillTiers.CanSalvage(at)
                    ? $"Salvage tools and packed armor at a workbench. Recover up to {SkillTiers.SalvageYield(4, at)} materials."
                    : "Craft stone or metal equipment. Salvage unlocks at level 25.",
                _ => SkillTiers.CanTrackPlayers(at) ? "Track creatures or other players."
                    : SkillTiers.CanTrackCreatures(at) ? "Track nearby creatures. Player tracking unlocks at level 100."
                    : "Cook at a campfire or craft one. Creature tracking unlocks at level 50."
            };
            var row = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
            var milestone = Label($"Level {SkillTiers.Level(at)}{(tier == currentTier ? " · Current" : "")}", 13, "#FBEBC9");
            milestone.Width = 140;
            DockPanel.SetDock(milestone, Dock.Left);
            row.Children.Add(milestone);
            row.Children.Add(Label(description, 13, "#CEE0E5"));
            panel.Children.Add(new Border
            {
                Background = Brush(tier == currentTier ? "#3A3E3B" : "#253342"),
                Padding = new Thickness(10, 2, 10, 2), CornerRadius = new CornerRadius(5),
                Margin = new Thickness(0, 2, 0, 2), Child = row
            });
        }
        if (name == "Survivalism")
        {
            var actions = new UniformGrid { Rows = 1 };
            if (SkillTiers.CanTrackCreatures(points))
                AddInventoryAction(actions, "Track creatures", () => QueueCombat(CombatIntent.Track, "creatures"));
            if (SkillTiers.CanTrackPlayers(points))
                AddInventoryAction(actions, "Track players", () => QueueCombat(CombatIntent.Track, "players"));
            panel.Children.Add(actions);
        }
        if (skillNotice.Length > 0)
        {
            var feedback = Label(skillNotice, 13, "#FFD597");
            feedback.TextWrapping = TextWrapping.Wrap;
            panel.Children.Add(feedback);
        }
        AddInventoryAction(panel, "Back to skills", () =>
        {
            selectedSkill = null;
            OpenSkills();
        });

        static string Chance(double probability) => $"{probability * 100:0.#}%";
    }

    private void PresentSkills(CombatStatus status)
    {
        var current = new CombatSkills(status.Swordsmanship, status.Magery, status.Brawling, status.Outdoors.Archery);
        var changed = current != combatSkills || status.TradeSkills != tradeSkills;
        combatSkills = current;
        tradeSkills = status.TradeSkills;
        if (status.SkillReply.Length > 0)
        {
            skillNotice = status.SkillReply;
            ShowCommandNotice(skillNotice);
        }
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
        if (changed || notice.Length > 0 || status.SkillReply.Length > 0)
            OpenSkills();
    }
}
