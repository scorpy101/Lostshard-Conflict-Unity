using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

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

    private sealed class ConflictWalk : Window
    {
        private readonly ConflictSettings settings = ConflictSettings.Load();
        private readonly Grid surface = new();
        private readonly Viewport3D view = new() { IsHitTestVisible = false, ClipToBounds = true };
        private readonly PerspectiveCamera camera = new() { FieldOfView = 76, NearPlaneDistance = 0.12, FarPlaneDistance = 155 };
        private readonly ModelVisual3D ground = new();
        private readonly ModelVisual3D landmarks = new();
        private readonly ModelVisual3D clouds = new();
        private readonly Model3DGroup lighting = new();
        private readonly ModelVisual3D actorVisual = new();
        private readonly TranslateTransform3D actorPosition = new();
        private readonly AxisAngleRotation3D actorHeading = new(new Vector3D(0, 1, 0), 0);
        private readonly Dictionary<(int X, int Z), (bool Near, ModelVisual3D Model)> chunks = new();
        private readonly Dictionary<ConflictSite, Model3D> siteModels = new();
        private readonly Queue<((int X, int Z) Cell, bool Near)> pendingChunks = new();
        private readonly TextBlock status = Label("", 15, "#F5E4C4");
        private readonly TextBlock action = Label("", 15, "#F5E4C4");
        private readonly Stopwatch time = Stopwatch.StartNew();
        private CharacterRig actor;
        private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
        private ConflictWorld world = null!;
        private (int X, int Z) currentCell;
        private Point? dragOrigin;
        private double x, z, yaw, tilt, lastTick;
        private bool mined, capturing;
        private string notice = "";

        internal ConflictWalk(AdventurerSpecies selected)
        {
            Title = "Lostshard: Conflict";
            Width = 1100;
            Height = 680;
            MinWidth = 700;
            MinHeight = 460;
            FontFamily = GameLettering.Family;
            actor = Character(selected, detail: 24);
            var transform = new Transform3DGroup
            {
                Children = { new RotateTransform3D(actorHeading), actorPosition }
            };
            view.Camera = camera;
            view.Children.Add(new ModelVisual3D { Content = lighting });
            view.Children.Add(ground);
            view.Children.Add(landmarks);
            view.Children.Add(clouds);
            actorVisual.Content = actor.Model;
            actorVisual.Transform = transform;
            view.Children.Add(actorVisual);
            surface.Children.Add(view);
            Content = surface;

            var info = new StackPanel { Margin = new Thickness(12, 6, 12, 7) };
            info.Children.Add(Label("Lostshard: Conflict", 22, "#F5E4C4"));
            info.Children.Add(status);
            info.Children.Add(action);
            surface.Children.Add(Card(info, HorizontalAlignment.Left, VerticalAlignment.Top));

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
            Add("Close", Close);
            surface.Children.Add(Card(options, HorizontalAlignment.Right, VerticalAlignment.Top));
            var keys = Label("WASD move   ·   Shift sprint   ·   Arrows or drag to look   ·   1–4 species   ·   E interact   ·   Esc close", 13, "#F5E4C4");
            keys.Margin = new Thickness(12, 5, 12, 5);
            surface.Children.Add(Card(keys, HorizontalAlignment.Center, VerticalAlignment.Bottom));

            surface.MouseLeftButtonDown += (_, e) =>
            {
                dragOrigin = e.GetPosition(surface);
                surface.CaptureMouse();
            };
            surface.MouseLeftButtonUp += (_, _) => surface.ReleaseMouseCapture();
            surface.LostMouseCapture += (_, _) => dragOrigin = null;
            surface.MouseMove += (_, e) =>
            {
                if (dragOrigin is not { } previous)
                    return;
                var now = e.GetPosition(surface);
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
            };
            Loaded += (_, _) => { if (!capturing) timer.Start(); };
            Closed += (_, _) => timer.Stop();
            timer.Tick += (_, _) => Tick();
            ChangeSeed(settings.Seeds[0]);
        }

        private static Border Card(UIElement content, HorizontalAlignment horizontal, VerticalAlignment vertical) => new()
        {
            Background = Brush("#D51C2931"), BorderBrush = Brush("#B4A18A6B"), BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8), Margin = new Thickness(13), Child = content,
            HorizontalAlignment = horizontal, VerticalAlignment = vertical
        };

        private void SelectSpecies(AdventurerSpecies selected)
        {
            actor = Character(selected, detail: 24);
            actorVisual.Content = actor.Model;
        }

        private void ChangeSeed(int seed)
        {
            world = new ConflictWorld(settings, seed);
            ground.Children.Clear();
            landmarks.Children.Clear();
            chunks.Clear();
            siteModels.Clear();
            mined = false;
            notice = "";
            lighting.Children.Clear();
            lighting.Children.Add(new AmbientLight(world.Highland ? Color.FromRgb(134, 149, 167) : Color.FromRgb(153, 148, 132)));
            lighting.Children.Add(new DirectionalLight(world.Highland ? Color.FromRgb(196, 205, 222) : Color.FromRgb(255, 225, 173),
                new Vector3D(-0.65, -0.75, 0.39)));
            lighting.Children.Add(new DirectionalLight(Color.FromRgb(64, 81, 114), new Vector3D(0.5, -0.24, -0.51)));
            surface.Background = new LinearGradientBrush(
                world.Highland
                    ? new GradientStopCollection { new(Color.FromRgb(69, 94, 140), 0), new(Color.FromRgb(138, 163, 185), 0.55), new(Color.FromRgb(196, 200, 210), 0.72) }
                    : new GradientStopCollection { new(Color.FromRgb(112, 149, 185), 0), new(Color.FromRgb(206, 184, 172), 0.52), new(Color.FromRgb(239, 210, 163), 0.75) },
                90);
            clouds.Content = ConflictScenery.Sky(world);

            z = 12;
            x = world.Road(z);
            yaw = HeadingTowardRoad();
            tilt = 0.04;
            UpdateChunks(force: true);
            FillChunks((settings.NearRadius * 2 + 1) * (settings.NearRadius * 2 + 1));
            Draw(0, 0);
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
            if (magnitude > 0)
            {
                var step = (Keyboard.IsKeyDown(Key.LeftShift) ? 10 : 5.5) * dt / magnitude;
                var newX = x + (Math.Sin(yaw) * forwards + Math.Cos(yaw) * strafe) * step;
                var newZ = z + (Math.Cos(yaw) * forwards - Math.Sin(yaw) * strafe) * step;
                var limit = settings.HalfExtent - 1;
                WalkTo(Math.Clamp(newX, -limit, limit), Math.Clamp(newZ, -limit, limit));
            }
            FillChunks(1);
            Draw(now, magnitude > 0 ? 0.9 : 0);

            static int KeyAxis(Key a, Key b) => (Keyboard.IsKeyDown(a) ? 1 : 0) - (Keyboard.IsKeyDown(b) ? 1 : 0);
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
                if (Distance(cell) > settings.FarRadius)
                {
                    ground.Children.Remove(chunks[cell].Model);
                    chunks.Remove(cell);
                }
            for (var distance = 0; distance <= settings.FarRadius; distance++)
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
                if (Distance((world.Chunk(site.X), world.Chunk(site.Z))) <= settings.FarRadius)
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
                if (chunks.Remove(item.Cell, out var previous))
                    ground.Children.Remove(previous.Model);
                var visual = new ModelVisual3D { Content = ConflictScenery.Chunk(world, item.Cell.X, item.Cell.Z, item.Near) };
                chunks.Add(item.Cell, (item.Near, visual));
                ground.Children.Add(visual);
            }
        }

        private void Draw(double now, double gait)
        {
            var floor = world.Height(x, z);
            var forward = new Vector3D(Math.Sin(yaw), 0, Math.Cos(yaw));
            var side = new Vector3D(forward.Z, 0, -forward.X);
            actorPosition.OffsetX = x;
            actorPosition.OffsetY = floor;
            actorPosition.OffsetZ = z;
            actorHeading.Angle = yaw * 180 / Math.PI;
            actor.Pose(now, gait, false, now * 7);
            var target = new Point3D(x, floor + 1.85, z) + forward * 7 + new Vector3D(0, tilt * 10, 0);
            var eye = new Point3D(x, floor + 2.93, z) - forward * 7.1 - side * 1.85;
            var support = world.Height(eye.X, eye.Z);
            eye.Y = Math.Max(eye.Y, support + 0.65);
            camera.Position = eye;
            camera.LookDirection = target - eye;

            var nearest = world.Sites.MinBy(site => site.Distance(x, z));
            var destination = world.Sites.FirstOrDefault(site => site.Z > z + 5);
            var where = nearest.Distance(x, z) < 10 ? nearest.Name : destination.Name is { } name ? $"Road ahead · {name}" : "Outer wilderness";
            var nextStatus = $"Seed {world.Seed}  ·  {where}  ·  {chunks.Count} chunks";
            if (status.Text != nextStatus)
                status.Text = nextStatus;
            var prompt = notice;
            if (prompt.Length == 0 && nearest.Distance(x, z) <= 4)
                prompt = nearest.Kind switch
                {
                    ConflictSiteKind.Portal => "E · Cross toward Chaos past the guard post",
                    ConflictSiteKind.PortalExit => "E · Return to the guarded crossing",
                    ConflictSiteKind.Quarry when !mined => "E · Collect a vein sample",
                    _ => ""
                };
            if (action.Text != prompt)
                action.Text = prompt;
        }

        private void Interact()
        {
            var site = world.Sites.MinBy(point => point.Distance(x, z));
            if (site.Distance(x, z) > 4)
                return;
            if (site.Kind == ConflictSiteKind.Quarry && !mined)
            {
                mined = true;
                notice = "Vein sample collected";
                return;
            }
            if (site.Kind is not (ConflictSiteKind.Portal or ConflictSiteKind.PortalExit))
                return;
            var destination = site.Kind == ConflictSiteKind.Portal ? world.PortalExit : world.Portal;
            WalkTo(destination.X, destination.Z + 3);
            FillChunks((settings.NearRadius * 2 + 1) * (settings.NearRadius * 2 + 1));
            notice = $"Crossed to {destination.Name}";
            yaw = HeadingTowardRoad();
        }

        internal static void Capture(string directory)
        {
            Directory.CreateDirectory(directory);
            var test = new ConflictWalk(AdventurerSpecies.FlameSkull) { capturing = true, ShowInTaskbar = false };
            test.Show();
            test.UpdateLayout();
            try
            {
                string?[] previous = new string?[2];
                for (var seedIndex = 0; seedIndex < test.settings.Seeds.Length; seedIndex++)
                {
                    test.ChangeSeed(test.settings.Seeds[seedIndex]);
                    test.SelectSpecies(seedIndex == 0 ? AdventurerSpecies.FlameSkull : AdventurerSpecies.Lizard);
                    var village = test.world.Sites[1];
                    var quarry = test.world.Sites[3];
                    previous[seedIndex] = $"{village.X:F3},{village.Z:F3}/{quarry.X:F3},{quarry.Z:F3}";
                    test.Shot(directory, $"seed-{seedIndex + 1}-village", village.X * 0.38 + test.world.Road(village.Z - 10) * 0.62,
                        village.Z - 10, village.X, village.Z);
                    test.WalkTo(quarry.X, quarry.Z - 2);
                    test.Interact();
                    if (!test.mined)
                        throw new InvalidOperationException("The roadside deposit could not be used.");
                    var portal = test.world.Portal;
                    test.Shot(directory, $"seed-{seedIndex + 1}-portal", test.world.Road(portal.Z - 9),
                        portal.Z - 9, portal.X, portal.Z);
                    test.WalkTo(portal.X, portal.Z - 2);
                    test.Interact();
                    if (test.world.PortalExit.Distance(test.x, test.z) > 4)
                        throw new InvalidOperationException("The crossing never reached the destination.");
                    test.Interact();
                    if (test.world.Portal.Distance(test.x, test.z) > 4)
                        throw new InvalidOperationException("The return crossing never reached the guard post.");
                    var chaos = test.world.Sites[^1];
                    test.Shot(directory, $"seed-{seedIndex + 1}-chaos", test.world.Road(chaos.Z - 13),
                        chaos.Z - 13, chaos.X, chaos.Z);
                    for (var offset = 0; offset < 180; offset += 2)
                    {
                        var nextZ = 12 + offset;
                        test.WalkTo(test.world.Road(nextZ), nextZ);
                        test.FillChunks(4);
                        var max = 2 * test.settings.FarRadius + 1;
                        if (test.chunks.Count > max * max || !test.chunks.ContainsKey(test.currentCell))
                            throw new InvalidOperationException("Chunk streaming lost the active cell or exceeded its radius.");
                    }
                    var motion = Path.Combine(directory, $"seed-{seedIndex + 1}-walk");
                    Directory.CreateDirectory(motion);
                    for (var frame = 0; frame < 32; frame++)
                    {
                        var along = village.Z - 15 + frame * 0.56;
                        test.WalkTo(test.world.Road(along), along);
                        test.yaw = test.HeadingTowardRoad();
                        test.FillChunks(frame == 0 ? int.MaxValue : 3);
                        test.Draw(frame * 0.16, 0.84);
                        test.WriteFrame(motion, $"frame-{frame:D2}");
                    }
                }
                if (previous[0] == previous[1])
                    throw new InvalidOperationException("The seeds generated the same village and quarry.");
            }
            finally { test.Close(); }
        }

        private void Shot(string directory, string file, double fromX, double fromZ, double toX, double toZ)
        {
            WalkTo(fromX, fromZ);
            FillChunks(int.MaxValue);
            yaw = Math.Atan2(toX - fromX, toZ - fromZ);
            tilt = 0.04;
            Draw(0.37, 0);
            WriteFrame(directory, file);
        }

        private void WriteFrame(string directory, string file)
        {
            surface.UpdateLayout();
            var bitmap = new RenderTargetBitmap((int)surface.ActualWidth, (int)surface.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(surface);
            var image = new PngBitmapEncoder();
            image.Frames.Add(BitmapFrame.Create(bitmap));
            using var output = File.Create(Path.Combine(directory, file + ".png"));
            image.Save(output);
        }
    }
}
