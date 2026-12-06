using System.IO;
using Lostshard.Protocol;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

namespace Lostshard.Preview;

internal sealed partial class Preview : Window
{
    private const int CanvasWidth = 960;
    private const int CanvasHeight = 540;
    private readonly Grid root = new();
    private readonly Viewport3D viewport = new();
    private readonly PerspectiveCamera gameCamera = new() { UpDirection = new Vector3D(0, 1, 0), NearPlaneDistance = 0.09, FarPlaneDistance = 182 };
    private readonly StackPanel panel = new();
    private readonly ModelVisual3D scenery = new();
    private readonly ModelVisual3D avatar = new();
    private readonly Model3DGroup landscape = new();
    private readonly Model3DGroup nearbyLandmark = Terrain();
    private readonly Dictionary<(int X, int Z), Model3DGroup> visibleTerrain = [];
    private readonly Wardrobe wardrobe = new();
    private CharacterRig? creatorRig;
    private readonly Border sidebar;
    private FrameworkElement? shoesRow;
    private static readonly Model3D creatorDais = Dais();

    [STAThread]
    public static void Main(string[] args)
    {
        var preview = new Preview();
        if (args is ["--capture-inventory", var inventoryDirectory])
        {
            preview.CaptureInventory(inventoryDirectory);
            return;
        }
        if (args is ["--capture-screech", var screechDirectory])
        {
            preview.CaptureScreech(screechDirectory);
            return;
        }
        if (args is ["--capture-underworld", var underworldDirectory])
        {
            preview.CaptureUnderworld(underworldDirectory);
            return;
        }
        if (args is ["--capture-cooking", var cookingDirectory])
        {
            preview.CaptureCooking(cookingDirectory);
            return;
        }
        if (args is ["--capture-host", var hostDirectory])
        {
            preview.CaptureHostMenu(hostDirectory);
            return;
        }
        if (args is ["--capture-market-row", var marketDirectory])
        {
            preview.CaptureOrderMarket(marketDirectory);
            return;
        }
        if (args is ["--capture-justice", var justiceDirectory])
        {
            preview.CaptureJustice(justiceDirectory);
            return;
        }
        if (args is ["--capture-vault", var vaultDirectory])
        {
            preview.CaptureStorage(vaultDirectory, vaultOnly: true);
            return;
        }
        if (args is ["--capture-dig", var diggingDirectory])
        {
            preview.CaptureDigging(diggingDirectory);
            return;
        }
        if (args is ["--capture-storage", var storageDirectory])
        {
            preview.CaptureStorage(storageDirectory);
            return;
        }
        if (args is ["--capture-light", var lightDirectory])
        {
            preview.CaptureLight(lightDirectory);
            return;
        }
        if (args is ["--capture-armor", var armorDirectory])
        {
            preview.CaptureArmor(armorDirectory);
            return;
        }
        if (args is ["--capture-solo", var soloDirectory])
        {
            preview.CaptureSolo(soloDirectory);
            return;
        }
        if (args is [var mode, var directory] && mode.StartsWith("--capture", StringComparison.Ordinal) &&
            preview.CaptureMode(mode) is { } render)
        {
            preview.Capture(directory, render);
            return;
        }

        var profileName = args is ["--profile", var profile] ? profile : "default";
        preview.localPlayerId = LoadProfile(profileName);
        preview.soloProfileName = profileName;
        preview.LoadPreferences(profileName);
        preview.clanAlias = profileName == "default" ? "Adventurer" : profileName[..Math.Min(16, profileName.Length)];
        new Application().Run(preview);
    }

    private Preview()
    {
        Title = "Lostshard";
        Width = CanvasWidth;
        Height = CanvasHeight;
        MinWidth = 780;
        MinHeight = 540;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Content = root;
        root.Background = SkyBackground();
        viewport.IsHitTestVisible = false;
        RenderOptions.SetEdgeMode(viewport, EdgeMode.Aliased);
        root.Children.Add(viewport);
        root.Children.Add(hurtOverlay);
        root.Children.Add(confirmedHit);
        viewport.Camera = gameCamera;
        viewport.Children.Add(new ModelVisual3D
        {
            Content = new Model3DGroup
            {
                Children =
                {
                    worldFill,
                    sunlight,
                    new DirectionalLight(Color.FromRgb(48, 74, 108), new Vector3D(3, -1, 2))
                }
            }
        });
        AddSky();
        viewport.Children.Add(scenery);
        viewport.Children.Add(cavernVisual);
        viewport.Children.Add(guardsVisual);
        viewport.Children.Add(orderWater);
        viewport.Children.Add(avatar);
        viewport.Children.Add(swimWake);
        viewport.Children.Add(campfireEmbers);
        viewport.Children.Add(spellLight);
        viewport.Children.Add(screechPulse);

        sidebar = new Border
        {
            Width = 295,
            HorizontalAlignment = HorizontalAlignment.Left,
            Background = new SolidColorBrush(Color.FromRgb(23, 38, 43)),
            Padding = new Thickness(24),
            Child = panel
        };
        panel.VerticalAlignment = VerticalAlignment.Center;
        root.Children.Add(sidebar);
        root.Children.Add(playControls);
        root.Children.Add(aimMarker);
        root.Children.Add(hotbar);
        root.Children.Add(inventoryPanel);
        root.Children.Add(chatToast);
        root.Children.Add(commandPanel);
        root.Children.Add(pausePanel);
        root.Children.Add(settingsPanel);
        Panel.SetZIndex(inventoryPanel, 10);
        Panel.SetZIndex(commandPanel, 11);
        Panel.SetZIndex(pausePanel, 12);
        Panel.SetZIndex(settingsPanel, 13);
        MouseWheel += CycleHotbar;
        root.PreviewMouseLeftButtonDown += BeginOrbit;
        root.PreviewMouseLeftButtonUp += EndOrbit;
        root.MouseMove += MoveOrbit;
        root.LostMouseCapture += (_, _) => orbitOrigin = null;
        root.Children.Add(networkInfo);
        root.Children.Add(performanceHud);
        root.Children.Add(combatHud);
        root.Children.Add(sparringHud);
        root.Children.Add(plotHud);
        viewport.Children.Add(plotBorders);
        viewport.Children.Add(vendorVisual);
        viewport.Children.Add(resourceVisual);
        viewport.Children.Add(forestVisual);
        viewport.Children.Add(purseVisual);
        viewport.Children.Add(wildlifeVisual);
        root.Children.Add(huntHud);
        root.Children.Add(hillHud);
        root.Children.Add(clanChatHud);
        root.Children.Add(survivalHud);
        root.Children.Add(starterGuide);
        viewport.Children.Add(encounterVisual);
        viewport.Children.Add(sparringWeapon);
        viewport.Children.Add(sparringCast);
        viewport.Children.Add(construction);
        viewport.Children.Add(buildTargetVisual);
        PreviewMouseDown += PlayMouse;
        PreviewKeyDown += PlayKey;
        ShowCreator();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        var last = 0.0;
        timer.Tick += (_, _) =>
        {
            var now = elapsed.Elapsed.TotalSeconds;
            AnimateClouds(now);
            if (playing)
                UpdatePlay(Math.Min(now - last, 0.05));
            else
                View(now);
            last = now;
        };
        Loaded += (_, _) =>
        {
            CompositionTarget.Rendering += MeasurePresentation;
            timer.Start();
        };
        Closed += (_, _) =>
        {
            CompositionTarget.Rendering -= MeasurePresentation;
            timer.Stop();
            networkEpoch++;
            ClosePresenceChannel();
            StopSoloHost();
            CloseManagedHost();
            SaveProgress();
        };
    }

    private void ShowCreator()
    {
        playing = false;
        HidePause();
        hotbar.Visibility = Visibility.Collapsed;
        CloseCommand();
        CloseSettings();
        HideEncounter();
        networkEpoch++;
        ClearRemotePlayers();
        ClearSparring();
        ClearPlots();
        ClearTravel();
        ClearMarket();
        ClearSurvival();
        ClearForest();
        ClearBank();
        ClearWildlife();
        ClearClan();
        ClearClanSocial();
        ClearPublicChat();
        ApplyExcavations([]);
        networked = false;
        sessionServer = ServerTarget.Local;
        networkBusy = false;
        queuedConstruction = null;
        networkInfo.Visibility = Visibility.Collapsed;
        aimMarker.Visibility = Visibility.Collapsed;
        inventoryOpen = false;
        mapOpen = false;
        openChest = null;
        chestBusy = false;
        inventoryPanel.Visibility = Visibility.Collapsed;
        swimming = false;
        swimWake.Content = null;
        campfireCenters.Clear();
        campfireEmbers.Content = null;
        nearbyLamp.Content = null;
        cavernVisual.Content = null;
        guardsVisual.Children.Clear();
        nextGuardUpdate = 0;
        orderWater.Content = null;
        SetUnderworldLighting(false);
        nextLightUpdate = 0;
        construction.Content = null;
        ClearBuildTarget();
        Cursor = System.Windows.Input.Cursors.Arrow;
        sidebar.Visibility = Visibility.Visible;
        viewport.Margin = new Thickness(sidebar.Width, 0, 0, 0);
        playControls.Visibility = Visibility.Collapsed;
        starterGuide.Visibility = Visibility.Collapsed;
        avatar.Transform = Transform3D.Identity;
        scenery.Content = creatorDais;
        RefreshCreator();
        panel.Children.Clear();
        panel.Children.Add(Label("LOSTSHARD", 32, "#F2E2B4"));
        var heading = Label("Create your adventurer", 16, "#E8F3EF");
        heading.Margin = new Thickness(0, 0, 0, 10);
        panel.Children.Add(heading);
        joinStatus.Text = "";
        var drawer = new StackPanel();
        foreach (var slot in wardrobe.Slots.Where(slot => slot != wardrobe.Species).Prepend(wardrobe.Species))
            AddWardrobeRow(slot, drawer);
        panel.Children.Add(new ScrollViewer { Content = drawer, MaxHeight = 222,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        var solo = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2, Margin = new Thickness(0, 4, 0, 0) };
        AddInventoryAction(solo, "Play Solo", () => _ = JoinSolo());
        AddInventoryAction(solo, "Solo Worlds", ShowSoloWorlds);
        panel.Children.Add(solo);
        AddButton("Host Server", () => _ = OpenHostMenu());
        AddButton("Join local server", () => _ = JoinServer());
        AddButton("Join with LAN invite", ShowInviteForm);
        joinStatus.TextWrapping = TextWrapping.Wrap;
        panel.Children.Add(joinStatus);
        View(0);
    }

    private void RefreshCreator()
    {
        creatorRig = Character(wardrobe);
        avatar.Content = creatorRig.Model;
    }

    private void AddWardrobeRow(WardrobeSlot slot, Panel target)
    {
        var row = new DockPanel { Margin = new Thickness(0, 2, 0, 2) };
        var label = Label(slot.Name, 13, "#D0E3DA");
        label.Width = 70;
        label.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(label);
        var choices = new ComboBox
        {
            ItemsSource = slot.Options,
            SelectedIndex = slot.Selected,
            FontSize = 13,
            MinHeight = 23,
            Padding = new Thickness(5, 1, 3, 1)
        };
        System.Windows.Automation.AutomationProperties.SetName(choices, slot.Name);
        choices.SelectionChanged += (_, _) =>
        {
            if (choices.SelectedIndex >= 0)
            {
                slot.Selected = choices.SelectedIndex;
                if (slot == wardrobe.Species && shoesRow is not null)
                    shoesRow.Visibility = slot.Selected == 3 ? Visibility.Collapsed : Visibility.Visible;
                RefreshCreator();
                SavePreferences();
            }
        };
        if (wardrobe.DyeSlots.Contains(slot))
        {
            var dye = new ComboBox
            {
                Width = 92, FontSize = 11, MinHeight = 23, Margin = new Thickness(5, 0, 0, 0)
            };
            for (var i = 0; i < Wardrobe.DyeNames.Length; i++)
            {
                var name = Wardrobe.DyeNames[i];
                var swatch = new Border
                {
                    Width = 9, Height = 9, Margin = new Thickness(0, 0, 4, 0),
                    Background = Brush(Wardrobe.DyeSwatch(i)), VerticalAlignment = VerticalAlignment.Center,
                    CornerRadius = new CornerRadius(2)
                };
                var swatchRow = new StackPanel { Orientation = Orientation.Horizontal };
                swatchRow.Children.Add(swatch);
                swatchRow.Children.Add(new TextBlock { Text = name });
                var entry = new ComboBoxItem { Content = swatchRow };
                System.Windows.Automation.AutomationProperties.SetName(entry, name);
                dye.Items.Add(entry);
            }
            dye.SelectedIndex = slot.Dye;
            DockPanel.SetDock(dye, Dock.Right);
            System.Windows.Automation.AutomationProperties.SetName(dye, $"{slot.Name} color");
            var none = Array.IndexOf(slot.Options, "None");
            dye.IsEnabled = slot.Selected != none;
            choices.SelectionChanged += (_, _) => dye.IsEnabled = slot.Selected != none;
            dye.SelectionChanged += (_, _) =>
            {
                if (dye.SelectedIndex < 0)
                    return;
                slot.Dye = dye.SelectedIndex;
                RefreshCreator();
                SavePreferences();
            };
            row.Children.Add(dye);
        }
        row.Children.Add(choices);
        if (slot == wardrobe.Shoes)
        {
            shoesRow = row;
            row.Visibility = wardrobe.Species.Selected == 3 ? Visibility.Collapsed : Visibility.Visible;
        }
        target.Children.Add(row);
    }

    private void AddButton(string text, Action action)
    {
        var button = new Button
        {
            Content = text,
            FontSize = 15,
            Padding = new Thickness(12, 8, 12, 8),
            Margin = new Thickness(0, 8, 0, 0),
            Background = Brush("#345756"),
            BorderBrush = Brush("#5D8580"),
            Foreground = Brush("#FFFFFF"),
            Cursor = System.Windows.Input.Cursors.Hand
        };
        button.Click += (_, _) => action();
        panel.Children.Add(button);
    }

    private static TextBlock Label(string text, double size, string color) => new()
    {
        Text = text,
        FontSize = size,
        Foreground = Brush(color),
        Margin = new Thickness(0, 3, 0, 3)
    };

    private static Brush Brush(string color) => new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));

    private void View(double seconds)
    {
        creatorRig?.Pose(seconds, 0, false);
        avatar.Transform = new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0),
            orbitAngle * 180 / Math.PI));
        var target = new Point3D(0, 1.19, 0);
        var eye = new Point3D(0, 2.03, 5.65);
        SetCamera(eye, target - eye, 45);
    }

    private void SetCamera(Point3D eye, Vector3D look, double fov)
    {
        if (gameCamera.Position != eye)
            gameCamera.Position = eye;
        if (gameCamera.LookDirection != look)
            gameCamera.LookDirection = look;
        if (gameCamera.FieldOfView != fov)
            gameCamera.FieldOfView = fov;
    }

    private Action<int>? CaptureMode(string mode)
    {
        captureServer = mode == "--capture-network";
        captureEncounter = mode == "--capture-combat";
        return mode switch
        {
            "--capture" or "--capture-network" => CaptureConstructionFrame,
            "--capture-combat" => CaptureCombatFrame,
            "--capture-sparring" => CaptureSparringFrame,
            "--capture-law" => CaptureLawFrame,
            "--capture-plots" => CapturePlotFrame,
            "--capture-travel" => CaptureTravelFrame,
            "--capture-vendor" => CaptureVendorFrame,
            "--capture-survival" => CaptureControlsFrame,
            "--capture-towns" => CaptureTownFrame,
            "--capture-wildlife" => CaptureWildlifeFrame,
            "--capture-clans" => CaptureClanFrame,
            "--capture-rally" => CaptureRallyFrame,
            "--capture-lan" => CaptureLanFrame,
            "--capture-interface" => CaptureWildlifeFrame,
            "--capture-controls" => CaptureControlsFrame,
            "--capture-recovery" => CaptureRecoveryFrame,
            "--capture-doors" => CaptureDoorFrame,
            "--capture-wardrobe" => CaptureWardrobeFrame,
            "--capture-character-tour" => CaptureCharacterTourFrame,
            "--capture-landmarks" => CaptureLandmarkFrame,
            "--capture-order-crown" => CaptureCrownFrame,
            "--capture-bank-interiors" => CaptureBankInteriorFrame,
            "--capture-swimming" => CaptureSwimmingFrame,
            "--capture-chaos-hall" => CaptureChaosHallFrame,
            "--capture-wildlife-roster" => CaptureWildlifeRosterFrame,
            _ => null
        };
    }

    private void Capture(string directory, Action<int> render)
    {
        Directory.CreateDirectory(directory);
        root.Measure(new Size(CanvasWidth, CanvasHeight));
        root.Arrange(new Rect(0, 0, CanvasWidth, CanvasHeight));
        for (var frame = 0; frame < 80; frame++)
        {
            render(frame);
            RenderCaptureFrame(directory, frame);
        }
    }

    private void CaptureConstructionFrame(int frame)
    {
        if (frame == 10)
        {
            StartPlay(false);
            if (captureServer)
            {
                EnterNetwork(ReadFromCapture(BuildAction.Read, default));
                GatherCaptureTimber();
                QueueCombat(CombatIntent.CraftTimberBlocks);
                ExchangeCaptureAction(CombatNotice.Crafted);
                AssignSlot(4, Item.TimberBlock);
                SetHotbarSlot(4);
                Thread.Sleep(2600);
                position = new Point3D(2.5, GroundAt(2.5, 9.5), 9.5);
            }
            pitch = -0.42;
            yaw = Math.PI;
        }

        if (frame == 17)
            ToggleInventory();
        if (frame == 27)
        {
            if (!captureServer)
                SelectMaterial(1);
            ToggleInventory();
        }

        if (frame == 34 && !EditBlock(place: true))
            throw new InvalidOperationException("Capture could not place a block.");
        if (frame == 42 && !EditBlock(place: true))
            throw new InvalidOperationException("Capture could not place a second block.");
        if (frame == 51 && !EditBlock(place: false))
            throw new InvalidOperationException("Capture could not remove a block.");

        if (frame == 60)
        {
            pitch = -0.18;
            ToggleCamera();
        }

        if (!playing)
        {
            View(frame / 8.0);
            return;
        }
        if (frame >= 60)
            Step(0, -1, 1.7, 0.125);
        if (captureServer && frame >= 59)
            CaptureRemotePlayer(frame);
        ViewPlayer();
    }

    private void RenderCaptureFrame(string directory, int frame)
    {
        root.UpdateLayout();
        var bitmap = new RenderTargetBitmap(CanvasWidth, CanvasHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(root);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(Path.Combine(directory, $"frame{frame:D3}.png"));
        encoder.Save(file);
    }

    private static Model3DGroup Dais()
    {
        var stone = new Shapes();
        stone.Form(0, -0.22, 0, 1.36, 0.22, 1.07, "#746A61", 26);
        stone.Form(0, -0.34, 0, 1.27, 0.17, 1.03, "#514E4F", 26);
        stone.Form(0, -0.105, 0, 1.33, 0.066, 1.07, "#B38E64", 26);
        return stone.Build();
    }

}
internal sealed class Blocks
{
    private readonly Dictionary<string, MeshGeometry3D> meshes = new();

    public void Box(double x, double y, double z, double width, double height, double depth, string color)
    {
        if (!meshes.TryGetValue(color, out var mesh))
        {
            mesh = new MeshGeometry3D();
            meshes.Add(color, mesh);
        }

        var right = x + width;
        var top = y + height;
        var front = z + depth;
        var a = new Point3D(x, y, z);
        var b = new Point3D(right, y, z);
        var c = new Point3D(right, top, z);
        var d = new Point3D(x, top, z);
        var e = new Point3D(x, y, front);
        var f = new Point3D(right, y, front);
        var g = new Point3D(right, top, front);
        var h = new Point3D(x, top, front);
        Face(mesh, b, a, d, c);
        Face(mesh, e, f, g, h);
        Face(mesh, a, e, h, d);
        Face(mesh, f, b, c, g);
        Face(mesh, d, h, g, c);
        Face(mesh, a, b, f, e);
    }

    private static void Face(MeshGeometry3D mesh, Point3D a, Point3D b, Point3D c, Point3D d)
    {
        var start = mesh.Positions.Count;
        mesh.Positions.Add(a);
        mesh.Positions.Add(b);
        mesh.Positions.Add(c);
        mesh.Positions.Add(d);
        mesh.TriangleIndices.Add(start);
        mesh.TriangleIndices.Add(start + 1);
        mesh.TriangleIndices.Add(start + 2);
        mesh.TriangleIndices.Add(start);
        mesh.TriangleIndices.Add(start + 2);
        mesh.TriangleIndices.Add(start + 3);
    }

    public Model3DGroup Build()
    {
        var models = new Model3DGroup();
        foreach (var (color, mesh) in meshes)
        {
            var material = TerrainPalette.Material(color);
            models.Children.Add(new GeometryModel3D(mesh, material));
        }

        models.Freeze();
        return models;
    }
}
