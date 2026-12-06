using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private bool paused;
    private readonly Border pausePanel = new()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch,
        VerticalAlignment = VerticalAlignment.Stretch,
        Background = Brush("#A31A282E"),
        Visibility = Visibility.Collapsed
    };

    private bool HandleEscape()
    {
        if (commandOpen)
            CloseCommand();
        else if (settingsOpen)
            CloseSettings();
        else if (paused)
            ResumeGame();
        else if (inventoryOpen)
            ToggleInventory();
        else if (playing)
            OpenPause();
        else
            return false;
        return true;
    }

    private void OpenPause()
    {
        paused = true;
        mouseCentered = false;
        Cursor = Cursors.Arrow;
        var actions = new StackPanel();
        actions.Children.Add(Label("Game menu", 26, "#F2E2B4"));
        AddInventoryAction(actions, "Return to game", ResumeGame);
        AddInventoryAction(actions, "Settings", OpenSettings);
        AddInventoryAction(actions, "Exit to main menu", ShowCreator);
        AddInventoryAction(actions, "Quit Lostshard", Close);
        if (networked)
            actions.Children.Add(Label("The world stays live while this menu is open.", 12, "#CDE4D9"));
        pausePanel.Child = new Border
        {
            Width = 310,
            Padding = new Thickness(22),
            CornerRadius = new CornerRadius(8),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            Background = Brush("#F517262B"),
            Child = actions
        };
        pausePanel.Visibility = Visibility.Visible;
        ViewPlayer();
    }

    private void HidePause()
    {
        paused = false;
        pausePanel.Visibility = Visibility.Collapsed;
    }

    private void ResumeGame()
    {
        HidePause();
        Cursor = Cursors.None;
        mouseCentered = false;
        Keyboard.Focus(this);
        ViewPlayer();
    }
}
