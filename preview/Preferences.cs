using System.IO;
using System.Media;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private sealed record PlayerOptions(double Sensitivity = 1, double FieldOfView = 73, double Volume = 0.65,
        bool InvertY = false, bool ShowControls = false, Key Sprint = Key.LeftShift, Key Crouch = Key.LeftCtrl,
        bool ShortView = false, bool ShowFps = false, bool SmoothEdges = false, bool StarterGuide = true);
    private sealed record PreferenceFile(PlayerOptions Options, Slot[] Hotbar, int? Species = null,
        [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        int[]? Appearance = null, Item[]? PackSlots = null);
    private enum AudioCue { Jump, Strike, Spell, Block, Impact, Hurt, Splash }
    private PlayerOptions options = new(ShortView: System.Windows.Media.RenderCapability.Tier == 0);
    private string? preferencePath, worldHotbarPath;
    private Slot[]? profileHotbar;
    private bool settingsOpen;
    private readonly Border settingsPanel = new()
    {
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        Padding = new Thickness(20), Width = 600, Background = Brush("#FA182330"),
        BorderBrush = Brush("#556575"), BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(12), Visibility = Visibility.Collapsed
    };
    private readonly Dictionary<AudioCue, SoundPlayer> soundCues = [];

    private void LoadPreferences(string profile)
    {
        preferencePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "LostshardStandalone", "profiles", profile + ".settings.json");
        if (!File.Exists(preferencePath))
            return;
        try
        {
            var saved = JsonSerializer.Deserialize<PreferenceFile>(File.ReadAllText(preferencePath));
            if (saved is null)
                return;
            if (saved.Options is { } values)
                options = values with
                {
                    Sensitivity = Math.Clamp(values.Sensitivity, 0.35, 2.5),
                    FieldOfView = Math.Clamp(values.FieldOfView, 55, 105),
                    Volume = Math.Clamp(values.Volume, 0, 1),
                    Sprint = CanRebindMovement(values.Sprint) && values.Sprint != values.Crouch ? values.Sprint : Key.LeftShift,
                    Crouch = CanRebindMovement(values.Crouch) && values.Sprint != values.Crouch ? values.Crouch : Key.LeftCtrl
                };
            quickSlots = profileHotbar = ValidHotbar(saved.Hotbar);
            starterGuideEnabled = options.StarterGuide;
            packSlots = ValidPackSlots(saved.PackSlots);
            var formerSpecies = saved.Appearance is { Length: > 11 } appearance ? appearance[11] : 0;
            species = (AdventurerSpecies)Math.Clamp(saved.Species ?? formerSpecies, 0, SpeciesNames.Length - 1);
            ApplyGraphicsOptions();
            ShowCreator();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            Title = "Lostshard (preferences could not load)";
        }
    }

    private static Slot[] ValidHotbar(Slot[]? slots) => slots is { Length: 9 }
        ? slots.Select(slot => Enum.IsDefined(slot.Item) &&
            (slot.Spell is null || slot.Item == Item.Stick && ResolveSpell(slot.Spell) is not null)
            ? slot : new Slot(Item.Empty)).ToArray()
        : new Slot[9];

    private void SelectWorldHotbar(string? world)
    {
        profileHotbar ??= quickSlots;
        worldHotbarPath = world is null ? null : Path.Combine(SoloRoot, "worlds", world, "hotbar.json");
        activeSlot = 0;
        pickedItem = Item.Empty;
        quickSlots = worldHotbarPath is null ? profileHotbar : new Slot[9];
        if (worldHotbarPath is null || !File.Exists(worldHotbarPath))
            return;
        try
        {
            quickSlots = ValidHotbar(JsonSerializer.Deserialize<Slot[]>(File.ReadAllText(worldHotbarPath)));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            Title = "Lostshard (world hotbar could not load)";
        }
    }

    private void SavePreferences()
    {
        if (preferencePath is null)
            return;
        try
        {
            var file = new PreferenceFile(options with { StarterGuide = starterGuideEnabled },
                profileHotbar ?? quickSlots, (int)species, PackSlots: packSlots);
            if (worldHotbarPath is { } path)
            {
                File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(quickSlots));
                File.Move(path + ".tmp", path, overwrite: true);
            }
            File.WriteAllText(preferencePath + ".tmp", JsonSerializer.Serialize(file));
            File.Move(preferencePath + ".tmp", preferencePath, overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Title = "Lostshard (preferences could not save)";
        }
    }

    private void OpenSettings()
    {
        if (inventoryOpen)
            ToggleInventory();
        settingsOpen = true;
        pausePanel.Visibility = Visibility.Collapsed;
        mouseCentered = false;
        Cursor = Cursors.Arrow;
        settingsPanel.Visibility = Visibility.Visible;
        DrawSettings();
        UpdateStarterGuide();
    }

    private void CloseSettings()
    {
        if (!settingsOpen)
            return;
        settingsOpen = false;
        settingsPanel.Visibility = Visibility.Collapsed;
        if (paused)
            pausePanel.Visibility = Visibility.Visible;
        Cursor = playing && !paused ? Cursors.None : Cursors.Arrow;
        mouseCentered = false;
        SavePreferences();
        if (playing)
            Keyboard.Focus(this);
    }

    private void DrawSettings()
    {
        var panel = new StackPanel();
        panel.Children.Add(MenuTitle("Settings"));
        var sections = new UniformGrid { Columns = 2, Margin = new Thickness(0, 8, 0, 6) };
        var controls = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
        var graphics = new StackPanel { Margin = new Thickness(12, 0, 0, 0) };
        sections.Children.Add(controls);
        sections.Children.Add(graphics);
        panel.Children.Add(sections);
        controls.Children.Add(Label("Controls", 16, "#F2E2B4"));
        graphics.Children.Add(Label("Display and sound", 16, "#F2E2B4"));
        AddSlider(controls, "Mouse sensitivity", 0.35, 2.5, options.Sensitivity, value =>
            options = options with { Sensitivity = value }, "0.00");
        AddSlider(graphics, "Field of view", 55, 105, options.FieldOfView, value =>
        {
            options = options with { FieldOfView = value };
            if (playing)
                ViewPlayer();
        }, "0");
        AddSlider(graphics, "Effects volume", 0, 100, options.Volume * 100, value =>
        {
            options = options with { Volume = value / 100 };
            foreach (var effect in soundCues.Values)
                effect.Dispose();
            soundCues.Clear();
        }, "0");
        AddToggle(controls, "Invert mouse Y", options.InvertY, on => options = options with { InvertY = on });
        AddToggle(controls, "Show control hints", options.ShowControls, on =>
        {
            options = options with { ShowControls = on };
            playControls.Visibility = on && playing ? Visibility.Visible : Visibility.Collapsed;
        });
        AddToggle(graphics, "Shorter view distance", options.ShortView, on =>
        {
            options = options with { ShortView = on };
            ApplyGraphicsOptions();
        });
        AddToggle(graphics, "Smooth edges", options.SmoothEdges, on =>
        {
            options = options with { SmoothEdges = on };
            ApplyGraphicsOptions();
        });
        AddToggle(graphics, "Show FPS and frame time", options.ShowFps, on => options = options with { ShowFps = on });
        AddInventoryAction(graphics, "Play sound sample", () => PlayCue(AudioCue.Spell));
        AddInventoryAction(panel, "Back", CloseSettings);
        var keys = new StackPanel { Margin = new Thickness(0, 6, 0, 6) };
        AddBinding("Sprint", options.Sprint, options.Crouch, key => options = options with { Sprint = key });
        AddBinding("Crouch", options.Crouch, options.Sprint, key => options = options with { Crouch = key });
        controls.Children.Add(keys);
        settingsPanel.Child = panel;
        void AddBinding(string name, Key current, Key other, Action<Key> assign)
        {
            var row = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
            row.Children.Add(Label(name, 13, "#E8F3EF"));
            var button = GameButton(KeyName(current));
            button.MinWidth = 105;
            button.HorizontalAlignment = HorizontalAlignment.Right;
            var listening = false;
            button.Click += (_, _) => { listening = true; button.Content = "Press a key"; button.Focus(); };
            button.LostKeyboardFocus += (_, _) => { listening = false; button.Content = KeyName(current); };
            button.PreviewKeyDown += (_, e) =>
            {
                if (!listening)
                    return;
                e.Handled = true;
                if (e.Key == other || !CanRebindMovement(e.Key))
                {
                    button.Content = "Choose another key";
                    return;
                }
                listening = false;
                current = e.Key;
                assign(current);
                button.Content = KeyName(current);
                SavePreferences();
            };
            row.Children.Add(button);
            keys.Children.Add(row);
        }

        void AddSlider(Panel group, string name, double min, double max, double initial, Action<double> change, string format)
        {
            var label = Label($"{name}  {initial.ToString(format)}", 14, "#E8F3EF");
            group.Children.Add(label);
            var slider = new Slider { Minimum = min, Maximum = max, Value = initial,
                Margin = new Thickness(0, 0, 0, 7) };
            slider.ValueChanged += (_, e) =>
            {
                label.Text = $"{name}  {e.NewValue.ToString(format)}";
                change(e.NewValue);
            };
            group.Children.Add(slider);
        }

        void AddToggle(Panel group, string label, bool initial, Action<bool> action)
        {
            var toggle = new CheckBox { Content = label, IsChecked = initial, Foreground = Brush("#E8F3EF"),
                Margin = new Thickness(0, 5, 0, 5) };
            toggle.Checked += (_, _) => action(true);
            toggle.Unchecked += (_, _) => action(false);
            group.Children.Add(toggle);
        }
    }

    private static bool CanRebindMovement(Key key) => Enum.IsDefined(key) &&
        key is not (Key.W or Key.A or Key.S or Key.D or Key.Space or Key.I or Key.E or Key.Escape
            or Key.System or Key.None or Key.M or Key.C or Key.P or Key.H or Key.F or Key.N or Key.J or Key.K
            or Key.G or Key.B or Key.V or Key.T or Key.L or Key.R or Key.Q or Key.F2 or Key.F3 or Key.F5 or Key.Oem2) &&
        !(key >= Key.D0 && key <= Key.D9);

    private void PlayCue(AudioCue cue)
    {
        if (options.Volume <= 0 || preferencePath is null)
            return;
        if (!soundCues.TryGetValue(cue, out var player))
        {
            player = new SoundPlayer(CueWave(cue, options.Volume));
            soundCues.Add(cue, player);
        }
        player.Play();
    }

    private static MemoryStream CueWave(AudioCue cue, double gain)
    {
        const int sampleRate = 16000;
        const int frames = 1760;
        var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, System.Text.Encoding.ASCII, leaveOpen: true);
        writer.Write("RIFF"u8);
        writer.Write(36 + frames * 2);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(sampleRate);
        writer.Write(sampleRate * 2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(frames * 2);
        var pitch = cue switch { AudioCue.Spell => 530, AudioCue.Jump => 235, AudioCue.Block => 122, AudioCue.Impact => 378, AudioCue.Hurt => 94, AudioCue.Splash => 218, _ => 151 };
        for (var i = 0; i < frames; i++)
        {
            var t = (double)i / sampleRate;
            var envelope = Math.Min(1, i / 60.0) * Math.Pow(1 - (double)i / frames, 2);
            var wave = Math.Sin(2 * Math.PI * pitch * t) + 0.18 * Math.Sin(2 * Math.PI * (pitch * 2.02) * t);
            if (cue == AudioCue.Splash)
                wave = (wave + Math.Sin(i * 2.31) * Math.Sin(i * 0.78)) * Math.Exp(-t * 12);
            writer.Write((short)(gain * 8500 * envelope * wave));
        }
        stream.Position = 0;
        return stream;
    }

    private Point? orbitOrigin;
    private double orbitAngle = 0.37;

    private void BeginOrbit(object sender, MouseButtonEventArgs e)
    {
        if (playing || e.GetPosition(root).X < sidebar.ActualWidth)
            return;
        orbitOrigin = e.GetPosition(viewport);
        root.CaptureMouse();
        e.Handled = true;
    }

    private void EndOrbit(object sender, MouseButtonEventArgs e)
    {
        if (orbitOrigin is null)
            return;
        orbitOrigin = null;
        root.ReleaseMouseCapture();
        e.Handled = true;
    }

    private void MoveOrbit(object sender, MouseEventArgs e)
    {
        if (orbitOrigin is not { } old)
            return;
        var current = e.GetPosition(viewport);
        orbitAngle = Math.IEEERemainder(orbitAngle + (current.X - old.X) * 0.006, Math.PI * 2);
        orbitOrigin = current;
        View(0);
    }
}
