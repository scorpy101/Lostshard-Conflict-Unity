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
    private readonly PerspectiveCamera gameCamera = new() { UpDirection = new Vector3D(0, 1, 0), NearPlaneDistance = 0.09, FarPlaneDistance = 275 };
    private readonly StackPanel panel = new();
    private readonly ModelVisual3D scenery = new();
    private readonly ModelVisual3D avatar = new();
    private readonly Model3DGroup landscape = new();
    private readonly Model3DGroup nearbyLandmark = Terrain();
    private readonly Dictionary<(int X, int Z), Model3DGroup> visibleTerrain = [];
    private AdventurerSpecies species;
    private CharacterRig? creatorRig;
    private readonly Border sidebar;
    private readonly BitmapImage homeEmblem;
    private readonly FrameworkElement homeArtwork;
    private readonly TextBlock orbitHint;
    private static readonly Model3D creatorDais = Dais();

    [STAThread]
    public static void Main(string[] args)
    {
        if (args is ["--export-unity-wildlife", var wildlifePath])
        {
            ExportUnityWildlife(wildlifePath);
            return;
        }
        if (args is ["--export-unity-skull-lava", var lavaPath])
        {
            ExportUnitySkullLava(lavaPath);
            return;
        }
        if (args is ["--export-unity-districts", var outputDirectory])
        {
            ExportUnityDistricts(outputDirectory);
            return;
        }
        if (args is ["--conflict"])
        {
            OpenConflict();
            return;
        }
        if (args is ["--capture-conflict", var conflictDirectory])
        {
            ConflictWalk.Capture(conflictDirectory);
            return;
        }
        var preview = new Preview();
        if (args is ["--capture-inventory", var inventoryDirectory])
        {
            preview.CaptureInventory(inventoryDirectory);
            return;
        }
        if (args is ["--capture-plot-shop", var shopDirectory])
        {
            preview.CapturePlotShop(shopDirectory);
            return;
        }
        if (args is ["--capture-skill-practice", var skillDirectory])
        {
            preview.CaptureSkillPractice(skillDirectory);
            return;
        }
        if (args is ["--capture-gate", var gateDirectory])
        {
            preview.CaptureTravelGate(gateDirectory);
            return;
        }
        if (args is ["--capture-outdoor-skills", var outdoorDirectory])
        {
            preview.CaptureOutdoor(outdoorDirectory);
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
        if (args is ["--capture-hunt-contract", var contractDirectory])
        {
            preview.CaptureHuntContract(contractDirectory);
            return;
        }
        if (args is ["--capture-quarry", var quarryDirectory])
        {
            preview.CaptureQuarry(quarryDirectory);
            return;
        }
        if (args is ["--capture-moon-jump", var moonJumpDirectory])
        {
            preview.CaptureMoonJump(moonJumpDirectory);
            return;
        }
        if (args is ["--capture-first-shelter", var shelterDirectory])
        {
            preview.CaptureHuntContract(shelterDirectory, firstShelter: true);
            return;
        }
        if (args is ["--capture-wilderness", var wildernessDirectory])
        {
            preview.CaptureWilderness(wildernessDirectory);
            return;
        }
        if (args is ["--capture-streaming", var streamingDirectory])
        {
            preview.CaptureTerrainStreaming(streamingDirectory);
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
        if (args is ["--capture-recovery", var recoveryDirectory])
        {
            preview.CaptureRecovery(recoveryDirectory);
            return;
        }
        if (args is ["--capture-chaos-hall", var chaosHallDirectory])
        {
            preview.CaptureChaosHall(chaosHallDirectory);
            return;
        }
        if (args is ["--capture-crossing", var crossingDirectory])
        {
            preview.CapturePublicCrossing(crossingDirectory);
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

        var profileName = args is ["--profile", var profile] ? profile : "conflict-legacy";
        preview.localPlayerId = LoadProfile(profileName);
        preview.soloProfileName = profileName;
        preview.LoadPreferences(profileName);
        preview.LoadAccountName();
        if (SavedPlaytestMode)
        {
            preview.Title = "Lostshard · Saved playtest";
            preview.joinStatus.Text = "Running the saved build with separate playtest saves.";
        }
        new Application().Run(preview);
    }

    private static bool SavedPlaytestMode => Environment.GetEnvironmentVariable("LOSTSHARD_CHECKPOINT_MODE") == "1" ||
        File.Exists(Path.Combine(AppContext.BaseDirectory, "desktop-fallback.ready"));

    private Preview()
    {
        Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("GameUi.xaml", UriKind.Relative)
        });
        Title = "Lostshard";
        FontFamily = GameLettering.Family;
        FontSize = 13;
        Width = CanvasWidth;
        Height = CanvasHeight;
        MinWidth = 780;
        MinHeight = 540;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Content = root;
        root.Background = SkyBackground();
        homeEmblem = LoadHomeEmblem();
        homeArtwork = HomeArtwork(homeEmblem);
        root.Children.Add(homeArtwork);
        viewport.IsHitTestVisible = false;
        RenderOptions.SetEdgeMode(viewport, EdgeMode.Aliased);
        root.Children.Add(viewport);
        root.Children.Add(waterTint);
        root.Children.Add(townNameplates);
        root.Children.Add(hurtOverlay);
        root.Children.Add(confirmedHit);
        root.Children.Add(targetLaw);
        root.Children.Add(gateHint);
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
        viewport.Children.Add(distantTerrain);
        viewport.Children.Add(scenery);
        viewport.Children.Add(wildernessVisual);
        viewport.Children.Add(cavernVisual);
        viewport.Children.Add(skullLavaVisual);
        viewport.Children.Add(guardsVisual);
        viewport.Children.Add(orderWater);
        viewport.Children.Add(riverFlow);
        viewport.Children.Add(avatar);
        viewport.Children.Add(swimWake);
        viewport.Children.Add(fishingVisual);
        viewport.Children.Add(arrowVisual);
        viewport.Children.Add(campfireEmbers);
        viewport.Children.Add(spellLight);
        viewport.Children.Add(screechPulse);
        viewport.Children.Add(gateVisual);
        viewport.Children.Add(publicCrossingVisual);

        sidebar = new Border
        {
            Width = HomePanelWidth,
            HorizontalAlignment = HorizontalAlignment.Left,
            Background = new LinearGradientBrush(
                (Color)ColorConverter.ConvertFromString("#253044"), (Color)ColorConverter.ConvertFromString("#101820"), 90),
            BorderBrush = Brush("#927355"),
            BorderThickness = new Thickness(0, 0, 1, 0),
            Padding = new Thickness(22, 12, 22, 12),
            Child = panel
        };
        panel.VerticalAlignment = VerticalAlignment.Center;
        root.Children.Add(sidebar);
        orbitHint = Label("Drag to rotate", 17, "#F8E5BC");
        orbitHint.IsHitTestVisible = false;
        orbitHint.HorizontalAlignment = HorizontalAlignment.Center;
        orbitHint.VerticalAlignment = VerticalAlignment.Bottom;
        orbitHint.Margin = new Thickness(HomePanelWidth + HomeStageInset, 0, 0, 15);
        root.Children.Add(orbitHint);
        root.Children.Add(playControls);
        root.Children.Add(aimMarker);
        root.Children.Add(hotbar);
        root.Children.Add(inventoryPanel);
        root.SizeChanged += (_, _) => FitPackToWindow();
        root.Children.Add(chatToast);
        root.Children.Add(commandPanel);
        root.Children.Add(pausePanel);
        root.Children.Add(settingsPanel);
        InitializeInventoryPointer();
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
        root.Children.Add(coordinatesHud);
        root.Children.Add(waypointHud);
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
        viewport.Children.Add(breakVisual);
        PreviewMouseDown += PlayMouse;
        PreviewKeyDown += PlayKey;
        ShowCreator();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        var last = 0.0;
        timer.Tick += (_, _) =>
        {
            var now = elapsed.Elapsed.TotalSeconds;
            if (playing)
            {
                AnimateClouds(now);
                UpdatePlay(Math.Min(now - last, 0.05));
            }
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
            CancelTerrainBuilds();
            StopSoloHost();
            CloseManagedHost();
            SaveProgress();
        };
    }

    private void ShowCreator()
    {
        EndInventoryPointer(redraw: false);
        nameSight.Clear();
        playing = false;
        CancelTerrainBuilds();
        SetWilderness(default);
        RefreshCoordinates();
        markedDestination = null;
        RefreshWaypoint();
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
        fishingVisual.Children.Clear();
        arrowVisual.Content = null;
        campfireCenters.Clear();
        campfireEmbers.Content = null;
        nearbyLamp.Content = null;
        adventurerLamp.Content = null;
        distantTerrain.Content = null;
        distantView = null;
        cavernVisual.Content = null;
        skullLavaVisual.Content = null;
        guardsVisual.Children.Clear();
        nextGuardUpdate = 0;
        orderWater.Content = null;
        PresentRiverFlow();
        SetUnderworldLighting(false);
        skyClouds.Content = null;
        nextLightUpdate = 0;
        construction.Content = null;
        ClearBuildTarget();
        ClearBreakProgress();
        Cursor = System.Windows.Input.Cursors.Arrow;
        sidebar.Visibility = Visibility.Visible;
        homeArtwork.Visibility = orbitHint.Visibility = Visibility.Visible;
        viewport.Margin = new Thickness(sidebar.Width + HomeStageInset, 0, 0, 0);
        RenderOptions.SetEdgeMode(viewport, EdgeMode.Unspecified);
        playControls.Visibility = Visibility.Collapsed;
        starterGuide.Visibility = Visibility.Collapsed;
        avatar.Transform = Transform3D.Identity;
        scenery.Content = creatorDais;
        RefreshCreator();
        panel.Children.Clear();
        panel.Children.Add(HomeHeader(homeEmblem));
        var heading = MenuTitle("Create your adventurer", 19);
        heading.Margin = new Thickness(0, 0, 0, 6);
        panel.Children.Add(heading);
        joinStatus.Text = "";
        AddAccountNameField(panel);
        panel.Children.Add(Label("Species", 13, "#D0E3DA"));
        var choices = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2 };
        System.Windows.Automation.AutomationProperties.SetName(choices, "Species");
        for (var i = 0; i < SpeciesNames.Length; i++)
        {
            var option = (AdventurerSpecies)i;
            var button = GameButton(SpeciesNames[i]);
            button.Click += (_, _) =>
            {
                if (species == option)
                    return;
                species = option;
                MarkSpecies();
                RefreshCreator();
                SavePreferences();
            };
            choices.Children.Add(button);
        }
        MarkSpecies();
        panel.Children.Add(choices);
        var solo = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2, Margin = new Thickness(0, 4, 0, 0) };
        AddInventoryAction(solo, "Play Solo", () => _ = JoinSolo(create: true));
        AddInventoryAction(solo, "Solo Worlds", ShowSoloWorlds);
        ((Button)solo.Children[0]).Background = Brush("#4A3A2D");
        ((Button)solo.Children[0]).BorderBrush = Brush("#B88E5A");
        panel.Children.Add(solo);
        AddButton("Host Server", () => _ = OpenHostMenu());
        AddButton("Join local server", () => _ = JoinServer());
        AddButton("Join with LAN invite", () => { if (ConfirmAccountName()) ShowInviteForm(); });
        AddButton("Explore Conflict prototype", () => new ConflictWalk(species) { Owner = this }.ShowDialog());
        joinStatus.TextWrapping = TextWrapping.Wrap;
        panel.Children.Add(joinStatus);
        View(0);

        void MarkSpecies()
        {
            for (var i = 0; i < choices.Children.Count; i++)
            {
                var button = (Button)choices.Children[i];
                button.BorderBrush = Brush(i == (int)species ? "#D5BC8E" : "#445567");
                button.Background = Brush(i == (int)species ? "#414940" : "#2A3644");
            }
        }
    }

    private void RefreshCreator()
    {
        creatorRig = Character(species, animate: false, vividEffects: true, speciesParticles: true);
        avatar.Content = creatorRig.Model;
    }

    private void AddButton(string text, Action action)
    {
        var button = GameButton(text);
        button.FontSize = 14;
        button.MinHeight = 36;
        button.Margin = new Thickness(0, 6, 0, 0);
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

    private static class UiBrushes
    {
        internal static readonly System.Collections.Concurrent.ConcurrentDictionary<string, SolidColorBrush> Colors = new();
    }

    private static Brush Brush(string color) => UiBrushes.Colors.GetOrAdd(color, static value =>
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(value));
        brush.Freeze();
        return brush;
    });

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
        var cameraUp = PlayerViewUp(look);
        if (gameCamera.UpDirection != cameraUp)
            gameCamera.UpDirection = cameraUp;
        if (gameCamera.Position != eye)
        {
            gameCamera.Position = eye;
            moonMotion.OffsetX = eye.X;
            moonMotion.OffsetY = eye.Y;
            moonMotion.OffsetZ = eye.Z;
        }
        if (gameCamera.LookDirection != look)
        {
            gameCamera.LookDirection = look;
            clouds.Face(look);
        }
        if (gameCamera.FieldOfView != fov)
            gameCamera.FieldOfView = fov;
        PresentWaterTint(eye);
        PresentTownNames(eye, look, fov);
    }

    private Action<int>? CaptureMode(string mode)
    {
        captureServer = mode == "--capture-network";
        captureEncounter = mode == "--capture-combat";
        return mode switch
        {
            "--capture" or "--capture-network" => CaptureConstructionFrame,
            "--capture-combat" => CaptureCombatFrame,
            "--capture-atlas" => CaptureAtlasFrame,
            "--capture-punch" => CapturePunchFrame,
            "--capture-third-person-strike" => CaptureThirdPersonStrikeFrame,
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
            "--capture-doors" => CaptureDoorFrame,
            "--capture-species" => CaptureSpeciesFrame,
            "--capture-character-tour" => CaptureCharacterTourFrame,
            "--capture-ghost-light" => frame => CaptureSpeciesLightFrame(frame, AdventurerSpecies.Ghost),
            "--capture-flame-light" => frame => CaptureSpeciesLightFrame(frame, AdventurerSpecies.FlameSkull),
            "--capture-landmarks" => CaptureLandmarkFrame,
            "--capture-order-crown" => CaptureCrownFrame,
            "--capture-order-skyline" => CaptureOrderSkylineFrame,
            "--capture-bank-interiors" => CaptureBankInteriorFrame,
            "--capture-swimming" => CaptureSwimmingFrame,
            "--capture-willowbank" => CaptureWillowbankFrame,
            "--capture-willowbank-vista" => CaptureWillowbankVistaFrame,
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
    [Flags]
    public enum Faces : byte { Back = 1, Front = 2, Left = 4, Right = 8, Top = 16, Bottom = 32, All = 63 }

    private readonly Dictionary<string, MeshGeometry3D> meshes = new();

    public void Box(double x, double y, double z, double width, double height, double depth, string color,
        Faces faces = Faces.All)
    {
        if (faces == 0)
            return;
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
        if ((faces & Faces.Back) != 0) Face(mesh, b, a, d, c);
        if ((faces & Faces.Front) != 0) Face(mesh, e, f, g, h);
        if ((faces & Faces.Left) != 0) Face(mesh, a, e, h, d);
        if ((faces & Faces.Right) != 0) Face(mesh, f, b, c, g);
        if ((faces & Faces.Top) != 0) Face(mesh, d, h, g, c);
        if ((faces & Faces.Bottom) != 0) Face(mesh, a, b, f, e);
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

    public Model3DGroup Build(Func<string, Material?>? finish = null, bool tileBySize = false)
    {
        var models = new Model3DGroup();
        foreach (var (color, mesh) in meshes)
        {
            var material = finish?.Invoke(color);
            if (material is not null && mesh.TextureCoordinates.Count == 0)
            {
                for (var face = 0; face < mesh.Positions.Count; face += 4)
                {
                    var width = tileBySize ? (mesh.Positions[face + 1] - mesh.Positions[face]).Length : 1;
                    var height = tileBySize ? (mesh.Positions[face + 3] - mesh.Positions[face]).Length : 1;
                    mesh.TextureCoordinates.Add(new Point(0, height));
                    mesh.TextureCoordinates.Add(new Point(width, height));
                    mesh.TextureCoordinates.Add(new Point(width, 0));
                    mesh.TextureCoordinates.Add(new Point(0, 0));
                }
            }
            models.Children.Add(new GeometryModel3D(mesh, material ?? TerrainPalette.Material(color)));
        }

        models.Freeze();
        return models;
    }
}
