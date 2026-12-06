using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private bool paused;
    private bool helpOpen;
    private readonly Border pausePanel = new()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch,
        VerticalAlignment = VerticalAlignment.Stretch,
        Background = Brush("#B409111B"),
        Visibility = Visibility.Collapsed
    };

    private bool HandleEscape()
    {
        if (inventoryPointer is not null)
            EndInventoryPointer();
        else if (commandOpen)
            CloseCommand();
        else if (helpOpen)
            OpenPause();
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
        helpOpen = false;
        mouseCentered = false;
        Cursor = Cursors.Arrow;
        var actions = new StackPanel();
        actions.Children.Add(Label("Game menu", 30, "#FAE8BF"));
        AddAction("Return to game", ResumeGame, primary: true);
        AddAction("Settings", OpenSettings);
        AddAction("Help", OpenHelp);
        AddAction("Exit to main menu", ShowCreator);
        AddAction("Quit Lostshard", Close);
        if (networked && !sessionServer.IsSolo)
            actions.Children.Add(Label("Players can still act while this menu is open.", 12, "#BCCAD1"));
        pausePanel.Child = MenuCard(actions, 330);
        pausePanel.Visibility = Visibility.Visible;
        ViewPlayer();

        void AddAction(string name, System.Action action, bool primary = false)
        {
            var button = GameButton(name);
            button.MinHeight = 38;
            button.Margin = new Thickness(0, 6, 0, 0);
            if (primary)
            {
                button.Background = Brush("#414940");
                button.BorderBrush = Brush("#C9AB73");
                button.Foreground = Brush("#FFF1D3");
            }
            button.Click += (_, _) => action();
            actions.Children.Add(button);
        }
    }

    private static Border MenuCard(UIElement content, double width) => new()
    {
        Width = width, Padding = new Thickness(22), CornerRadius = new CornerRadius(14),
        VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center,
        Background = Brush("#FA182330"), BorderBrush = Brush("#556575"), BorderThickness = new Thickness(1),
        Child = content
    };

    private void HidePause()
    {
        paused = false;
        helpOpen = false;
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
