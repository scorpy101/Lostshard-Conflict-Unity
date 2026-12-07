using System.Windows;
using System.Windows.Controls;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void OpenHelp()
    {
        helpOpen = true;
        var layout = new DockPanel();
        var title = MenuTitle("How to play", 29);
        title.Margin = new Thickness(0, 0, 0, 10);
        DockPanel.SetDock(title, Dock.Top);
        layout.Children.Add(title);
        var footer = GameButton("Back to game menu");
        footer.MinHeight = 36;
        footer.Margin = new Thickness(0, 12, 0, 0);
        footer.Click += (_, _) => OpenPause();
        DockPanel.SetDock(footer, Dock.Bottom);
        layout.Children.Add(footer);
        var tabs = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Margin = new Thickness(0, 0, 0, 8) };
        DockPanel.SetDock(tabs, Dock.Top);
        layout.Children.Add(tabs);
        var pages = new ContentControl { MinHeight = 225 };
        layout.Children.Add(pages);
        var guide = new StackPanel();
        Section("Movement");
        Row("W A S D", "Move. Move the mouse to look around and aim.");
        Row("Space", "Jump. Hold Space to rise while swimming.");
        Row(KeyName(options.Sprint), "Sprint while moving.");
        Row(KeyName(options.Crouch), "Crouch. In creative mode, use this key to fly down.");
        Row("F3", "Show or hide your X, Y, and Z world coordinates.");
        Row("F5", "Cycle first person, third person behind you, and front view.");
        Row("R", "Dodge. Moving sets the dodge direction.");
        Section("Survival");
        Row("Left click", "Punch or swing. Hold on a tree or deposit with the right tool until it breaks. Cut the base to fell the whole tree.");
        Row("E", "Interact with doors, chests, merchants, and bankers. Pick up dropped timber and loot. Use the marked Chaos passages.");
        Row("I", "Open your pack. Drag an item to move or swap it, or drag it to a hotbar slot. Drag a shortcut back to clear it.");
        Row("1–9 / Wheel", "Choose a hotbar slot. Right-click a slot in your inventory to clear its shortcut.");
        Row("C", "Open crafting. Search, choose a category, or use the page arrows. Turn timber into planks and sticks, then make wooden tools to gather stone.");
        Row("Right click", "Place a selected block, eat a selected food, learn from a scroll, or cast a spell bound to a stick.");
        Row("B / L", "Toggle build mode or view plot boundaries. Claim land from the inventory. You can build on unclaimed land and plots you have permission to edit.");
        Row("G / H", "Gather a resource you’re aiming at or eat berries.");
        Row("Q / Ctrl+Q", "Drop one item or its whole stack. Press E near the bag to recover it.");
        Section("Outdoors");
        Row("Left click", "Shoot a bow with arrows in your pack. Craft arrows from sticks, stone, and feathers.");
        Row("Right click", "With a fishing rod, aim at the river to cast. Right-click again when the float dips and the bite prompt appears. Cook the catch at a campfire.");
        Row("Crouch + E", "Select berries, sneak up to a hare or hen, and press E to tame it. Manage your companion from Skills.");
        Section("Towns");
        Row("Enter or /", "Open chat or start a slash command. Use /spellbook to see spells, /cast Firebolt to cast, and /bind Firebolt with a stick selected.");
        Row("T / K / V", "Open the travel marks, bank, or vendor panel. Bank and vendor services require being nearby.");
        Row("M", "Open the world map to find towns and landmarks.");
        Row("N / J / F", "Open clan management, open clan social, or claim the hill during a clan event.");
        Row("P", "Join or leave sparring when you’re in the practice area.");
        Row("F2 / Esc", "Toggle the starter guide or open the game menu.");
        Section("Your first trip");
        var tip = Label("Start by punching a tree and collecting the timber. Craft planks, sticks, and a wooden pickaxe. Bank your gold in Order before heading into the wilderness. Other players can attack away from the guards, and more monsters appear after dark.", 14, "#CDD8DF");
        tip.TextWrapping = TextWrapping.Wrap;
        guide.Children.Add(tip);
        pausePanel.Child = MenuCard(layout, 670);
        footer.Focus();

        void Section(string heading)
        {
            var page = new StackPanel();
            guide = page;
            var tab = GameButton(heading);
            tab.Click += (_, _) => Select();
            tabs.Children.Add(tab);
            if (pages.Content is null)
                Select();

            void Select()
            {
                pages.Content = page;
                foreach (Button other in tabs.Children)
                    other.BorderBrush = Brush(other == tab ? "#D5BC8E" : "#445567");
            }
        }

        void Row(string key, string description)
        {
            var row = new Grid { Margin = new Thickness(0, 2, 9, 2) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
            row.ColumnDefinitions.Add(new ColumnDefinition());
            var cap = new Border
            {
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
                Background = Brush("#334353"), CornerRadius = new CornerRadius(5), Padding = new Thickness(8, 1, 8, 1),
                Child = Label(key, 12, "#FBEBC9")
            };
            var sentence = Label(description, 13, "#D1DCE3");
            sentence.TextWrapping = TextWrapping.Wrap;
            Grid.SetColumn(sentence, 1);
            row.Children.Add(cap);
            row.Children.Add(sentence);
            guide.Children.Add(row);
        }
    }

    private static string KeyName(System.Windows.Input.Key key) => key switch
    {
        System.Windows.Input.Key.LeftShift => "Left Shift",
        System.Windows.Input.Key.RightShift => "Right Shift",
        System.Windows.Input.Key.LeftCtrl => "Left Ctrl",
        System.Windows.Input.Key.RightCtrl => "Right Ctrl",
        _ => key.ToString()
    };
}
