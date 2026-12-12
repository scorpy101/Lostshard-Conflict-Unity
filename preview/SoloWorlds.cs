using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private string SoloRoot => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "LostshardStandalone", "solo", soloProfileName);

    private void ShowSoloWorlds()
    {
        if (soloStarting || networkBusy || startingManagedHost)
            return;
        panel.Children.Clear();
        panel.Children.Add(MenuTitle("Solo worlds"));
        AddButton("Continue original world", () => _ = JoinSolo());

        string[] worlds;
        try
        {
            var directory = Path.Combine(SoloRoot, "worlds");
            worlds = Directory.Exists(directory) ? Directory.EnumerateDirectories(directory)
                .Select(path => Path.GetFileName(path)).Where(IsWorldName).Order(StringComparer.OrdinalIgnoreCase).ToArray() : [];
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            worlds = [];
            panel.Children.Add(Label("Saved worlds could not be read.", 13, "#FFD597"));
        }

        var choices = new StackPanel();
        if (worlds.Length > 0)
        {
            var pager = new MenuPager("saved worlds");
            pager.PageChanged += FillWorlds;
            panel.Children.Add(choices);
            panel.Children.Add(pager);
            FillWorlds();

            void FillWorlds()
            {
                const int worldsPerPage = 3;
                var start = pager.Start(worlds.Length, worldsPerPage);
                choices.Children.Clear();
                foreach (var name in worlds.Skip(start).Take(worldsPerPage))
                    AddInventoryAction(choices, name, () => _ = JoinSolo(name));
            }
        }

        panel.Children.Add(Label("New world name", 14, "#E8F3EF"));
        var input = new TextBox { MaxLength = 24, Padding = new Thickness(6) };
        panel.Children.Add(input);
        AddButton("Create world", () => CreateWorld(input.Text));
        AddButton("Back", ShowCreator);
        joinStatus.Text = "";
        panel.Children.Add(joinStatus);

        void CreateWorld(string text)
        {
            var name = text.Trim();
            if (!IsWorldName(name))
            {
                joinStatus.Text = "Use 1 to 24 letters, numbers, spaces, or hyphens.";
                return;
            }
            if (worlds.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                joinStatus.Text = "Choose a fresh name or select the existing world above.";
                return;
            }
            _ = JoinSolo(name, create: true);
        }
    }

    private static bool IsWorldName(string value)
    {
        if (value.Length is 0 or > 24 || !value.All(c => char.IsLetterOrDigit(c) || c is ' ' or '-'))
            return false;
        var upper = value.ToUpperInvariant();
        return upper is not ("CON" or "PRN" or "AUX" or "NUL") &&
            !(upper.Length == 4 && (upper.StartsWith("COM", StringComparison.Ordinal) ||
                upper.StartsWith("LPT", StringComparison.Ordinal)) && upper[3] is >= '0' and <= '9');
    }
}
