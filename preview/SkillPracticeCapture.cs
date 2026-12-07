using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureSkillPractice(string directory)
    {
        var save = Path.Combine(Path.GetTempPath(), $"lostshard-skill-practice-{Guid.NewGuid():N}.json");
        File.WriteAllText(save, JsonSerializer.Serialize(new
        {
            Blocks = Array.Empty<WorldBlock>(), Plots = Array.Empty<LandPlot>(),
            Travel = new[]
            {
                new { Player = PlayerIdentity.PublicId(localPlayerId), Marks = new TravelPoint?[3],
                    TradeSkills = new TradeSkills(10, 10),
                    Survival = new { Tools = (int)ToolsOwned.StoneSword } }
            }
        }));
        try
        {
            using var host = new IsolatedPlaytestHost(save);
            sessionServer = host.Target;
            Capture(directory, frame =>
            {
                switch (frame)
                {
                    case 6:
                        networked = true;
                        StartPlay(false);
                        EnterNetwork(ReadFromCapture(BuildAction.Read, default));
                        var x = SurvivalRules.WorkbenchX;
                        var z = SurvivalRules.WorkbenchZ;
                        position = new Point3D(x, GroundAt(x, z), z);
                        ExchangeCaptureAction();
                        AssignSlot(0, Item.Sword);
                        ToggleInventory();
                        OpenSkills();
                        Press("Blacksmithy");
                        break;
                    case 23:
                        HandleCommand("/salvage");
                        var salvaged = ExchangeCaptureAction().Combat;
                        if (!salvaged.SkillReply.StartsWith("Gear salvaged", StringComparison.Ordinal) ||
                            salvaged.Survival.Stone != 1 || salvaged.Survival.Tools != ToolsOwned.None ||
                            salvaged.TradeSkills.Blacksmithy != 11 || salvaged.IsOperator)
                            throw new InvalidOperationException("Workbench salvage did not return material and skill progression.");
                        break;
                    case 42:
                        Press("Back to skills");
                        Press("Survivalism");
                        break;
                    case 51:
                        Press("Track creatures");
                        var tracks = ExchangeCaptureAction().Combat;
                        if (!tracks.SkillReply.Contains("tracks", StringComparison.OrdinalIgnoreCase) || tracks.Stamina > 90)
                            throw new InvalidOperationException("Tracking did not run for the trained player.");
                        break;
                    case 74:
                        QueueCombat(CombatIntent.Track, "players");
                        if (!ExchangeCaptureAction().Combat.SkillReply.Contains("level 100", StringComparison.Ordinal))
                            throw new InvalidOperationException("Player tracking ignored the skill threshold.");
                        break;
                }
                if (playing)
                    ViewPlayer();
                else
                    View(frame / 8.0);
            });
        }
        finally
        {
            File.Delete(save);
            File.Delete(save + ".tmp");
            File.Delete(save + ".lock");
        }

        void Press(string button) => FindCaptureButton(inventoryPanel, button)
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
}
