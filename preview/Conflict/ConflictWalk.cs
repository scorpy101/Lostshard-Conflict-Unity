using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static void OpenConflict()
    {
        try
        {
            new Application().Run(new ConflictWalk(AdventurerSpecies.FlameSkull));
        }
        catch (Exception error) when (error is IOException or InvalidDataException or System.Text.Json.JsonException)
        {
            MessageBox.Show("Conflict/world.json has an invalid setting.\n" + error.Message, "Lostshard: Conflict",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private sealed partial class ConflictWalk : Window
    {
        private readonly ConflictSettings settings = ConflictSettings.Load();
        private readonly Grid surface = new();
        private readonly Viewport3D view = new() { IsHitTestVisible = false, ClipToBounds = true };
        private readonly PerspectiveCamera camera = new() { FieldOfView = 76, NearPlaneDistance = 0.12, FarPlaneDistance = 155 };
        private readonly ModelVisual3D ground = new();
        private readonly ModelVisual3D landmarks = new();
        private readonly ModelVisual3D bridge = new();
        private readonly ModelVisual3D crossings = new();
        private readonly ConflictSky sky = new();
        private readonly ModelVisual3D mill = new();
        private readonly ModelVisual3D millWheel = new();
        private readonly AxisAngleRotation3D millSpin = new(new Vector3D(0, 0, 1), 0);
        private readonly Model3DGroup lighting = new();
        private readonly ModelVisual3D actorVisual = new();
        private readonly ModelVisual3D actorShadow = new() { Content = ConflictAir.ContactShadow() };
        private readonly TranslateTransform3D skinShadow = new();
        private readonly Model3DGroup actorModels = new();
        private readonly PointLight handheldGlow = new() { Range = 5.5, ConstantAttenuation = 0.8, QuadraticAttenuation = 0.18 };
        private readonly PointLight[] trailLanterns =
        [
            new() { Range = 10, ConstantAttenuation = 0.76, QuadraticAttenuation = 0.077 },
            new() { Range = 9, ConstantAttenuation = 0.76, QuadraticAttenuation = 0.077 }
        ];
        private readonly TranslateTransform3D actorPosition = new();
        private readonly AxisAngleRotation3D actorHeading = new(new Vector3D(0, 1, 0), 0);
        private readonly AxisAngleRotation3D actorLean = new(new Vector3D(1, 0, 0), 0);
        private readonly Dictionary<(int X, int Z), (bool Near, ModelVisual3D Model)> chunks = new();
        private readonly Dictionary<ConflictSite, Model3D> siteModels = new();
        private ConflictPortalArt[] portalEffects = [];
        private ConflictTownLife? townLife;
        private ConflictChaosArt? lava;
        private ConflictAir? air;
        private readonly Queue<((int X, int Z) Cell, bool Near)> pendingChunks = new();
        private readonly Dictionary<((int X, int Z) Cell, bool Near), (Model3D Mesh, long LastUsed)> terrainCache = new();
        private Task<(ConflictWorld World, (int X, int Z) Cell, bool Near, Model3D Mesh)>? activeChunk;
        private long chunkAccess;
        private readonly TextBlock status = Label("", 15, "#F5E4C4");
        private readonly TextBlock action = Label("", 15, "#F5E4C4");
        private readonly TextBlock expeditionHud = Label("", 13, "#DBE5C6");
        private readonly TextBlock frameStats = Label("", 12, "#BAD7DC");
        private readonly List<Border> overlayCards = [];
        private readonly Stopwatch time = Stopwatch.StartNew();
        private CharacterRig actor;
        private ConflictSpeciesEffects effects;
        private AdventurerSpecies activeSpecies;
        private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
        private readonly double[] frameIntervals = new double[240];
        private double frameSampleAt, priorFrame;
        private int sampledFrames;
        private ConflictWorld world = null!;
        private (int X, int Z) currentCell;
        private Point? dragOrigin;
        private double x, z, yaw, tilt, lastTick;
        private double travelFacing, travelStride, travelGait;
        private bool mined, capturing, frontView, night, diagnostics, shorterView;
        private int ViewRadius => shorterView ? settings.NearRadius + 1 : settings.FarRadius;
        private string notice = "";

        internal ConflictWalk(AdventurerSpecies selected, bool capture = false)
        {
            Title = "Lostshard: Conflict";
            Width = 1100;
            Height = 680;
            MinWidth = 700;
            MinHeight = 460;
            FontFamily = GameLettering.Family;
            capturing = capture;
            actor = Character(selected, detail: 24, vividEffects: true);
            effects = new ConflictSpeciesEffects(selected);
            activeSpecies = selected;
            var transform = new Transform3DGroup
            {
                Children = { new RotateTransform3D(actorLean), new RotateTransform3D(actorHeading), actorPosition }
            };
            view.Camera = camera;
            view.Children.Add(new ModelVisual3D { Content = lighting });
            view.Children.Add(ground);
            view.Children.Add(landmarks);
            view.Children.Add(bridge);
            view.Children.Add(mill);
            view.Children.Add(millWheel);
            view.Children.Add(permitBorder);
            view.Children.Add(plotVisual);
            view.Children.Add(buildTarget);
            view.Children.Add(crossings);
            hunter.Transform = new Transform3DGroup
            {
                Children = { hunterShape, new RotateTransform3D(hunterHeading), hunterPosition }
            };
            danger.Transform = hunterPosition;
            view.Children.Add(danger);
            lostPouch.Transform = lostPouchPosition;
            view.Children.Add(lostPouch);
            view.Children.Add(hunter);
            actorModels.Children.Add(actor.Model);
            actorModels.Children.Add(effects.Model);
            actorVisual.Content = actorModels;
            actorVisual.Transform = transform;
            actorShadow.Transform = skinShadow;
            view.Children.Add(actorShadow);
            view.Children.Add(actorVisual);
            surface.Children.Add(sky);
            surface.Children.Add(view);
            Content = surface;

            var info = new StackPanel { Margin = new Thickness(12, 6, 12, 7) };
            info.Children.Add(Label("Lostshard: Conflict", 22, "#F5E4C4"));
            info.Children.Add(status);
            info.Children.Add(expeditionHud);
            info.Children.Add(action);
            frameStats.Visibility = Visibility.Collapsed;
            info.Children.Add(frameStats);
            AddOverlay(Card(info, HorizontalAlignment.Left, VerticalAlignment.Top));

            var options = new StackPanel { Orientation = Orientation.Horizontal };
            Button Add(string name, Action click)
            {
                var button = new Button
                {
                    Content = name, Margin = new Thickness(4), Padding = new Thickness(9, 5, 9, 5),
                    Focusable = false, Background = Brush("#293E43"), Foreground = Brush("#F7E4C1"),
                    BorderBrush = Brush("#9C8B70"), FontSize = 13
                };
                button.Click += (_, _) => click();
                options.Children.Add(button);
                return button;
            }
            Add("Seed " + settings.Seeds[0], () => ChangeSeed(settings.Seeds[0]));
            Add("Seed " + settings.Seeds[1], () => ChangeSeed(settings.Seeds[1]));
            Add("New world", () => ChangeSeed(Random.Shared.Next()));
            Add("Open seed", AskForSeed);
            Add("Close", Close);
            AddOverlay(Card(options, HorizontalAlignment.Right, VerticalAlignment.Top));
            var keys = Label("WASD move   ·   Drag to look   ·   Click strike   ·   E interact   ·   V supplies in Order/Chaos   ·   B build   ·   F5 view", 13, "#F5E4C4");
            keys.Margin = new Thickness(12, 5, 12, 5);
            AddOverlay(Card(keys, HorizontalAlignment.Center, VerticalAlignment.Bottom));

            surface.MouseLeftButtonDown += (_, e) =>
            {
                dragOrigin = e.GetPosition(surface);
                buildClickOrigin = dragOrigin.Value;
                dragged = false;
                surface.CaptureMouse();
            };
            surface.MouseLeftButtonUp += (_, e) =>
            {
                if (!dragged && dragOrigin.HasValue && buildMode)
                    EditPlot(e.GetPosition(surface), remove: false);
                else if (!dragged && dragOrigin.HasValue)
                    BeginStrike(time.Elapsed.TotalSeconds);
                surface.ReleaseMouseCapture();
            };
            surface.MouseRightButtonUp += (_, e) =>
            {
                if (buildMode)
                    EditPlot(e.GetPosition(surface), remove: true);
            };
            surface.LostMouseCapture += (_, _) => dragOrigin = null;
            surface.MouseMove += (_, e) =>
            {
                if (dragOrigin is not { } previous)
                    return;
                var now = e.GetPosition(surface);
                if (!dragged && (now - buildClickOrigin).Length < 5)
                    return;
                dragged = true;
                yaw += (now.X - previous.X) * 0.007;
                tilt = Math.Clamp(tilt + (now.Y - previous.Y) * 0.004, -0.41, 0.52);
                dragOrigin = now;
            };
            PreviewKeyDown += (_, e) =>
            {
                if (e.Key == Key.Escape)
                    Close();
                if (e.Key == Key.E && !e.IsRepeat)
                    Interact();
                if (e.Key is >= Key.D1 and <= Key.D4 && !e.IsRepeat)
                    SelectSpecies((AdventurerSpecies)(e.Key - Key.D1));
                if (e.Key == Key.F5 && !e.IsRepeat)
                    frontView = !frontView;
                if (e.Key == Key.F3 && !e.IsRepeat)
                    ToggleDiagnostics();
                if (e.Key == Key.F7 && !e.IsRepeat)
                    ToggleDistance();
                if (e.Key == Key.F8 && !e.IsRepeat)
                    SetOverlay(overlayCards[0].Visibility != Visibility.Visible);
                if (e.Key == Key.F6 && !e.IsRepeat)
                {
                    night = !night;
                    UpdateLighting();
                }
                if (e.Key == Key.V && !e.IsRepeat && !buildMode)
                    BuyBuilderBundle();
                if (!e.IsRepeat)
                    BuildKey(e.Key);
            };
            Loaded += (_, _) =>
            {
                if (capturing)
                    return;
                CompositionTarget.Rendering += SampleFrameTime;
                timer.Start();
            };
            Closed += (_, _) =>
            {
                CompositionTarget.Rendering -= SampleFrameTime;
                timer.Stop();
            };
            timer.Tick += (_, _) => Tick();
            ChangeSeed(settings.Seeds[0]);
        }

        private void AddOverlay(Border card)
        {
            overlayCards.Add(card);
            surface.Children.Add(card);
        }

        private void SetOverlay(bool visible)
        {
            foreach (var card in overlayCards)
                card.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        }

        private static Border Card(UIElement content, HorizontalAlignment horizontal, VerticalAlignment vertical) => new()
        {
            Background = Brush("#D51C2931"), BorderBrush = Brush("#B4A18A6B"), BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8), Margin = new Thickness(13), Child = content,
            HorizontalAlignment = horizontal, VerticalAlignment = vertical
        };

        private void SelectSpecies(AdventurerSpecies selected)
        {
            if (selected == activeSpecies)
                return;
            actor = Character(selected, detail: 24, vividEffects: true);
            effects = new ConflictSpeciesEffects(selected);
            activeSpecies = selected;
            actor.Hold(expeditionPack.IronSword ? ironSword : null);
            actorModels.Children.Clear();
            actorModels.Children.Add(actor.Model);
            actorModels.Children.Add(effects.Model);
        }

        private void AskForSeed()
        {
            var content = new StackPanel { Margin = new Thickness(16) };
            var dialog = new Window
            {
                Owner = this, Title = "Open a world seed", Width = 310, SizeToContent = SizeToContent.Height,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, ResizeMode = ResizeMode.NoResize,
                Background = Brush("#26353C"), FontFamily = GameLettering.Family, Content = content
            };
            content.Children.Add(Label("Seed number", 15, "#F5E4C4"));
            var field = new TextBox
            {
                Text = world.Seed.ToString(CultureInfo.InvariantCulture),
                Margin = new Thickness(0, 5, 0, 5), MinHeight = 25, MaxLength = 11
            };
            var tip = Label("", 12, "#EAC8A4");
            var submit = new Button { Content = "Open", IsDefault = true, MinHeight = 28 };
            content.Children.Add(field);
            content.Children.Add(tip);
            content.Children.Add(submit);
            dialog.Loaded += (_, _) => { field.Focus(); field.SelectAll(); };
            dialog.PreviewKeyDown += (_, key) =>
            {
                if (key.Key == Key.Escape)
                    dialog.DialogResult = false;
            };
            var selected = world.Seed;
            submit.Click += (_, _) =>
            {
                if (!int.TryParse(field.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out selected))
                {
                    tip.Text = "Enter a whole number within the seed range.";
                    return;
                }
                dialog.DialogResult = true;
            };
            if (dialog.ShowDialog() == true)
                ChangeSeed(selected);
        }

        private void ToggleDistance()
        {
            shorterView = !shorterView;
            var range = ViewRadius * settings.ChunkSize;
            camera.FarPlaneDistance = Math.Clamp(range * 1.45, 72, 240);
            UpdateChunks(force: true);
            notice = shorterView ? "Near horizon" : "Full horizon";
        }

        private void ToggleDiagnostics()
        {
            diagnostics = !diagnostics;
            sampledFrames = 0;
            priorFrame = 0;
            frameSampleAt = 0;
            frameStats.Text = diagnostics ? "Sampling frame times…" : "";
            frameStats.Visibility = diagnostics ? Visibility.Visible : Visibility.Collapsed;
        }

        private void SampleFrameTime(object? sender, EventArgs args)
        {
            if (!diagnostics || args is not RenderingEventArgs frame)
                return;
            if (!IsActive)
            {
                priorFrame = 0;
                sampledFrames = 0;
                return;
            }
            var stamp = frame.RenderingTime.TotalMilliseconds;
            if (priorFrame == stamp)
                return;
            if (sampledFrames < frameIntervals.Length && priorFrame > 0)
                frameIntervals[sampledFrames++] = stamp - priorFrame;
            else if (priorFrame == 0)
                frameSampleAt = stamp;
            priorFrame = stamp;
            if (stamp - frameSampleAt < 1000 || sampledFrames == 0)
                return;
            Array.Sort(frameIntervals, 0, sampledFrames);
            var p95 = frameIntervals[(int)Math.Ceiling(sampledFrames * 0.95) - 1];
            var fps = 1000 * sampledFrames / (stamp - frameSampleAt);
            frameStats.Text = FormattableString.Invariant($"X {x:F1} · Z {z:F1} · {fps:F0} FPS · {p95:F1} ms P95");
            frameSampleAt = stamp;
            sampledFrames = 0;
        }

        private void ChangeSeed(int seed)
        {
            world = new ConflictWorld(settings, seed);
            ground.Children.Clear();
            landmarks.Children.Clear();
            chunks.Clear();
            siteModels.Clear();
            terrainCache.Clear();
            crossings.Children.Clear();
            mined = false;
            notice = "";
            OpenPlot();
            OpenExpedition();
            UpdateLighting();
            bridge.Content = ConflictWaterside.Bridge(world);
            var waterside = ConflictWaterside.Mill(world);
            mill.Content = waterside.Building;
            millWheel.Content = waterside.Wheel;
            millWheel.Transform = new RotateTransform3D(millSpin, waterside.Axle);
            portalEffects = [new(world, world.Portal), new(world, world.PortalExit)];
            foreach (var portal in portalEffects)
                crossings.Children.Add(portal.Visual);
            if (townLife is not null)
                view.Children.Remove(townLife.Visual);
            townLife = new ConflictTownLife(world);
            view.Children.Insert(view.Children.IndexOf(actorVisual), townLife.Visual);
            if (lava is not null)
                view.Children.Remove(lava.Currents);
            lava = new ConflictChaosArt(world, world.Sites[^1]);
            view.Children.Insert(view.Children.IndexOf(actorVisual), lava.Currents);
            if (air is not null)
                view.Children.Remove(air.Visual);
            air = new ConflictAir(world);
            view.Children.Insert(view.Children.IndexOf(actorVisual), air.Visual);

            z = 12;
            x = world.Road(z);
            yaw = HeadingTowardRoad();
            travelFacing = yaw;
            travelStride = travelGait = 0;
            tilt = 0.04;
            UpdateChunks(force: true);
            FillChunks(capturing ? 9 : 1);
            Draw(0, 0);
        }

        private void UpdateLighting()
        {
            lighting.Children.Clear();
            var shade = night ? Color.FromRgb(77, 94, 130) : world.Highland ? Color.FromRgb(127, 143, 161) : Color.FromRgb(147, 136, 117);
            var style = world.Settings.Style;
            var sunColor = night ? style?.Moonlight ?? "#748EBF" : world.Highland ? style?.HighlandLight ?? "#C4CDDE" : style?.MeadowLight ?? "#FFD39E";
            var sunlight = (Color)ColorConverter.ConvertFromString(sunColor);
            lighting.Children.Add(new AmbientLight(shade));
            lighting.Children.Add(new DirectionalLight(sunlight, new Vector3D(-0.65, -0.65, 0.39)));
            lighting.Children.Add(new DirectionalLight(Color.FromRgb(59, 77, 109), new Vector3D(0.5, -0.24, -0.51)));
            lighting.Children.Add(handheldGlow);
            var village = world.Sites[1];
            var portal = world.Portal;
            trailLanterns[0].Position = new Point3D(village.X, world.Height(village.X, village.Z) + 2.11, village.Z - 3.35);
            trailLanterns[1].Position = new Point3D(portal.X - 0.3, world.Height(portal.X, portal.Z) + 2.15, portal.Z - 2.9);
            foreach (var lantern in trailLanterns)
            {
                lantern.Color = night ? Color.FromRgb(184, 107, 57) : Color.FromRgb(71, 40, 17);
                lighting.Children.Add(lantern);
            }
            sky.SetWorld(world, night);
        }

        private double HeadingTowardRoad() => Math.Atan2(world.Road(z + 12) - x, 12);

        private void Tick()
        {
            var now = time.Elapsed.TotalSeconds;
            var dt = Math.Clamp(now - lastTick, 0, 0.05);
            lastTick = now;
            var forwards = 0;
            var strafe = 0;
            if (IsActive)
            {
                forwards = KeyAxis(Key.W, Key.S);
                strafe = KeyAxis(Key.D, Key.A);
                yaw += KeyAxis(Key.Right, Key.Left) * 1.65 * dt;
                tilt = Math.Clamp(tilt + KeyAxis(Key.Up, Key.Down) * dt, -0.41, 0.52);
            }
            var magnitude = Math.Sqrt(forwards * forwards + strafe * strafe);
            var previousX = x;
            var previousZ = z;
            if (magnitude > 0)
            {
                var step = (Keyboard.IsKeyDown(Key.LeftShift) ? 10 : 5.5) * dt / magnitude;
                var newX = x + (Math.Sin(yaw) * forwards + Math.Cos(yaw) * strafe) * step;
                var newZ = z + (Math.Cos(yaw) * forwards - Math.Sin(yaw) * strafe) * step;
                var limit = settings.HalfExtent - 1;
                var candidateX = Math.Clamp(newX, -limit, limit);
                var candidateZ = Math.Clamp(newZ, -limit, limit);
                var ground = PlotFloor(candidateX, candidateZ, PlotFloor(x, z, double.NegativeInfinity) + 0.48);
                if (!plot.Obstructs(candidateX, ground + 0.02, candidateZ))
                    WalkTo(candidateX, candidateZ);
            }
            if (IsActive)
                UpdateExpedition(now, dt);
            AdvanceTravelPose(previousX, previousZ, dt);
            PumpChunks();
            Draw(now, travelGait);

            static int KeyAxis(Key a, Key b) => (Keyboard.IsKeyDown(a) ? 1 : 0) - (Keyboard.IsKeyDown(b) ? 1 : 0);
        }

        private void AdvanceTravelPose(double previousX, double previousZ, double dt)
        {
            var dx = x - previousX;
            var dz = z - previousZ;
            var distance = Math.Sqrt(dx * dx + dz * dz);
            var speed = dt > 0 ? distance / dt : 0;
            var moving = distance > 0.0001;
            var strideLength = 2.3 + Math.Clamp((speed - 5.5) / 4.5, 0, 1) * 1.2;
            travelStride = (travelStride + distance * Math.Tau / strideLength) % Math.Tau;
            travelGait += (Math.Clamp(speed / 6.2, 0, 1.34) - travelGait) * (1 - Math.Exp(-dt * 13));
            var target = moving && !frontView ? Math.Atan2(dx, dz) : yaw;
            travelFacing += Math.IEEERemainder(target - travelFacing, Math.Tau) * (1 - Math.Exp(-dt * 16));
        }

        private void WalkTo(double newX, double newZ)
        {
            var keepNotice = Math.Abs(newX - x) + Math.Abs(newZ - z) < 0.001;
            if (!keepNotice)
                notice = "";
            x = newX;
            z = newZ;
            UpdateChunks();
        }

        private void UpdateChunks(bool force = false)
        {
            var focus = (X: world.Chunk(x), Z: world.Chunk(z));
            if (!force && focus == currentCell)
                return;
            currentCell = focus;
            pendingChunks.Clear();
            foreach (var cell in chunks.Keys.ToArray())
                if (Distance(cell) > ViewRadius)
                {
                    ground.Children.Remove(chunks[cell].Model);
                    chunks.Remove(cell);
                }
            for (var distance = 0; distance <= ViewRadius; distance++)
            for (var dx = -distance; dx <= distance; dx++)
            for (var dz = -distance; dz <= distance; dz++)
            {
                if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != distance)
                    continue;
                var cell = (focus.X + dx, focus.Z + dz);
                var near = distance <= settings.NearRadius;
                if (!chunks.TryGetValue(cell, out var existing) || existing.Near != near)
                    pendingChunks.Enqueue((cell, near));
            }
            landmarks.Children.Clear();
            foreach (var site in world.Sites)
            {
                if (Distance((world.Chunk(site.X), world.Chunk(site.Z))) <= ViewRadius)
                {
                    if (!siteModels.TryGetValue(site, out var model))
                        siteModels.Add(site, model = ConflictScenery.Site(world, site));
                    landmarks.Children.Add(new ModelVisual3D { Content = model });
                }
            }

            int Distance((int X, int Z) cell) => Math.Max(Math.Abs(cell.X - focus.X), Math.Abs(cell.Z - focus.Z));
        }

        private void FillChunks(int count)
        {
            while (count-- > 0 && pendingChunks.TryDequeue(out var item))
            {
                if (!TryAttachCached(item))
                    AttachChunk(item.Cell, item.Near, ConflictScenery.Chunk(world, item.Cell.X, item.Cell.Z, item.Near));
            }
        }

        private void PumpChunks()
        {
            if (activeChunk is { } job)
            {
                if (!job.IsCompleted)
                    return;
                activeChunk = null;
                var result = job.GetAwaiter().GetResult();
                if (ReferenceEquals(result.World, world))
                {
                    var distance = Math.Max(Math.Abs(result.Cell.X - currentCell.X), Math.Abs(result.Cell.Z - currentCell.Z));
                    if (distance <= ViewRadius && result.Near == (distance <= settings.NearRadius))
                        AttachChunk(result.Cell, result.Near, result.Mesh);
                }
            }

            while (pendingChunks.TryDequeue(out var item))
            {
                if (TryAttachCached(item))
                    continue;
                var snapshot = world;
                activeChunk = Task.Run(() => (snapshot, item.Cell, item.Near,
                    (Model3D)ConflictScenery.Chunk(snapshot, item.Cell.X, item.Cell.Z, item.Near)));
                break;
            }
        }

        private bool TryAttachCached(((int X, int Z) Cell, bool Near) item)
        {
            if (chunks.TryGetValue(item.Cell, out var visible) && visible.Near == item.Near)
                return true;
            if (!terrainCache.TryGetValue(item, out var cached))
                return false;
            AttachChunk(item.Cell, item.Near, cached.Mesh);
            return true;
        }

        private void AttachChunk((int X, int Z) cell, bool near, Model3D mesh)
        {
            terrainCache[(cell, near)] = (mesh, ++chunkAccess);
            const int cacheLimit = 112;
            if (terrainCache.Count > cacheLimit)
                terrainCache.Remove(terrainCache.MinBy(pair => pair.Value.LastUsed).Key);
            if (chunks.Remove(cell, out var previous))
                ground.Children.Remove(previous.Model);
            var visual = new ModelVisual3D { Content = mesh };
            chunks.Add(cell, (near, visual));
            ground.Children.Add(visual);
        }

        private void Draw(double now, double gait)
        {
            var floor = PlotFloor(x, z, double.NegativeInfinity);
            var forward = new Vector3D(Math.Sin(yaw), 0, Math.Cos(yaw));
            var side = new Vector3D(forward.Z, 0, -forward.X);
            actorPosition.OffsetX = x;
            actorPosition.OffsetY = floor;
            actorPosition.OffsetZ = z;
            skinShadow.OffsetX = x - 0.08;
            skinShadow.OffsetY = floor + 0.026;
            skinShadow.OffsetZ = z + 0.07;
            var swingAge = now - swingStarted;
            var swing = swingAge is >= 0 and < 0.36 ? Math.Sin(swingAge / 0.36 * Math.PI) : 0;
            actorHeading.Angle = (gait > 0.04 && !frontView && swing == 0 ? travelFacing : yaw) * 180 / Math.PI;
            actorLean.Angle = gait * (activeSpecies == AdventurerSpecies.Ghost ? 2.1 : 5.2);
            // The Ghost drifts over the ground while the other species take weighted steps.
            actor.Pose(now, activeSpecies == AdventurerSpecies.Ghost ? gait * 0.42 : gait, false, travelStride,
                strike: swing > 0 ? StrikePose.Sample(swingAge / 0.36, sword: true) : null);
            DrawExpedition(now);
            effects.Update(now, gait);
            handheldGlow.Position = new Point3D(x, floor + 1.94, z);
            var heat = 0.90 + Math.Sin(now * 14) * 0.10;
            handheldGlow.Color = activeSpecies == AdventurerSpecies.FlameSkull
                ? Color.FromRgb((byte)(77 * heat), (byte)(33 * heat), (byte)(9 * heat)) : Colors.Black;
            millSpin.Angle = now * -27 % 360;
            foreach (var portal in portalEffects)
                portal.Animate(now);
            townLife?.Tick(now, x, z);
            air?.Animate(now, x, z, night);
            if (world.Sites[^1].Distance(x, z) < 75)
                lava?.Animate(now);
            var target = new Point3D(x, floor + 1.85, z) + forward * 7 + new Vector3D(0, tilt * 10, 0);
            var fighting = expedition.Phase is RuinPhase.Pursuing or RuinPhase.Windup or RuinPhase.Recovery &&
                world.Sites[2].Distance(x, z) < 13;
            var eye = new Point3D(x, floor + 2.93, z) - forward * 7.1 - side * (fighting ? 2.85 : 1.85);
            if (frontView)
            {
                eye = new Point3D(x, floor + 2.28, z) + forward * 3.45 + side * 0.62;
                target = new Point3D(x, floor + 1.21 + tilt, z);
            }
            sky.Look(frontView ? yaw + Math.PI : yaw, tilt);
            var support = world.WalkSurface(eye.X, eye.Z);
            eye.Y = Math.Max(eye.Y, support + 0.65);
            camera.Position = eye;
            camera.LookDirection = target - eye;
            ShowBuildTarget();

            var nearest = world.Sites.MinBy(site => site.Distance(x, z));
            var destination = world.Sites.Where(site => site.Kind != ConflictSiteKind.RemoteVillage && site.Z > z + 5)
                .DefaultIfEmpty().MinBy(site => site.Z);
            var where = nearest.Distance(x, z) < 10 ? nearest.Name : destination.Name is { } name ? $"Road ahead · {name}" : "Outer wilderness";
            var nextStatus = $"Seed {world.Seed}  ·  {where}  ·  {chunks.Count} chunks";
            if (status.Text != nextStatus)
                status.Text = nextStatus;
            var hunt = expeditionPack.HuntActive ? " · Cragwolf contract" :
                expeditionPack.HuntCompleted ? " · Contract ready" : " · No contract";
            var condition = $"Lawful · {expedition.Vitality} HP · {expeditionPack.Gold} gold · Build pieces {expeditionPack.BuildMaterials}{hunt}" +
                (expeditionPack.IronSword ? " · Iron sword" : "");
            if (expeditionHud.Text != condition)
                expeditionHud.Text = condition;
            expeditionHud.Foreground = Brush(now - playerHit < 0.23 ? "#FFAD98" : "#DBE5C6");
            var prompt = notice;
            if (prompt.Length == 0 && !buildMode)
                prompt = ExpeditionPrompt();
            if (prompt.Length == 0 && nearest.Distance(x, z) <= 4)
                prompt = nearest.Kind switch
                {
                    ConflictSiteKind.Portal => "E · Cross toward Chaos past the guard post",
                    ConflictSiteKind.PortalExit => "E · Return to the guarded crossing",
                    ConflictSiteKind.Quarry when !mined => $"E · Mine the vein ({expeditionPack.MiningProgress}/{QuarryStrikes})",
                    _ => ""
                };
            if (buildMode)
                prompt = $"Build · {buildPiece} · Level {buildLevel + 1} · {buildTurn * 90}°   |   {prompt}";
            else if (prompt.Length == 0 && AtHomestead)
                prompt = "B · Build at the homestead";
            if (!buildMode && prompt.Length == 0 && townLife?.Nearby(x, z) is { } local)
                prompt = $"E · Talk to {local.Name}";
            if (action.Text != prompt)
                action.Text = prompt;
        }

        private void Interact()
        {
            if (InteractExpedition())
                return;
            var site = world.Sites.MinBy(point => point.Distance(x, z));
            if (site.Distance(x, z) <= 4 && site.Kind == ConflictSiteKind.Quarry)
            {
                MineQuarry();
                return;
            }
            if (site.Distance(x, z) > 4 || site.Kind is not (ConflictSiteKind.Portal or ConflictSiteKind.PortalExit))
            {
                if (townLife?.Nearby(x, z) is { } local)
                    notice = $"{local.Name} · {local.Line}";
                return;
            }
            var destination = site.Kind == ConflictSiteKind.Portal ? world.PortalExit : world.Portal;
            WalkTo(destination.X, destination.Z + 3);
            FillChunks(capturing ? 9 : 1);
            notice = $"Crossed to {destination.Name}";
            yaw = HeadingTowardRoad();
        }
    }
}
