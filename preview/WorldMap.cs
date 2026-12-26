using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private enum AtlasRegion { World, Order, Chaos }
    private readonly record struct MapLandmark(string Name, double X, double Z, string Color, bool Underground = false);

    private bool mapOpen;
    private AtlasRegion mapRegion;
    private MapLandmark? markedDestination;
    private const double MapWidth = 474, MapHeight = 337;
    private static readonly Dictionary<AtlasRegion, Lazy<DrawingImage>> atlasMaps = Enum.GetValues<AtlasRegion>()
        .ToDictionary(region => region, region => new Lazy<DrawingImage>(() => DrawMapTerrain(region)));
    private static readonly string[] AtlasHeadings = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];
    private readonly TextBlock waypointHud = new()
    {
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top,
        Margin = new Thickness(0, 15, 0, 0), Padding = new Thickness(10, 5, 10, 5),
        Foreground = Brush("#FFE7AF"), Background = Brush("#E0172630"),
        Visibility = Visibility.Collapsed, IsHitTestVisible = false, FontSize = 14
    };

    private void ToggleWorldMap()
    {
        if (mapOpen)
        {
            ToggleInventory();
            return;
        }
        if (!inventoryOpen)
            ToggleInventory();
        openChest = null;
        bankMenu = marketMenu = travelMenu = spellbookPage = craftingMenu = false;
        plotManagement = clanMenu = clanSocialOpen = skillsOpen = operatorMenuOpen = false;
        mapOpen = true;
        mapRegion = NearChaosInterior ? AtlasRegion.Chaos :
            TownLayout.InBlue(position.X, position.Z) ? AtlasRegion.Order : AtlasRegion.World;
        DrawWorldMap();
    }

    private void DrawWorldMap()
    {
        var panel = new StackPanel();
        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 7) };
        var tabs = new UniformGrid { Rows = 1, Width = 240 };
        DockPanel.SetDock(tabs, Dock.Right);
        header.Children.Add(tabs);
        foreach (var region in Enum.GetValues<AtlasRegion>())
        {
            var button = GameButton(region.ToString());
            if (region == mapRegion)
                button.BorderBrush = Brush("#D4AE78");
            button.Click += (_, _) =>
            {
                mapRegion = region;
                DrawWorldMap();
            };
            tabs.Children.Add(button);
        }
        header.Children.Add(MenuTitle("Map", 23));
        panel.Children.Add(header);

        var layout = new DockPanel();
        var legend = new StackPanel { Width = 163, Margin = new Thickness(10, 0, 0, 0) };
        DockPanel.SetDock(legend, Dock.Right);
        layout.Children.Add(legend);
        var canvas = new Canvas { Width = MapWidth, Height = MapHeight, ClipToBounds = true };
        canvas.Children.Add(new Image { Width = MapWidth, Height = MapHeight, Source = atlasMaps[mapRegion].Value });
        if (mapRegion == AtlasRegion.World)
        {
            PaintTrail(wilderness.Trails.OverlandCrossing, "#F2CE92", 3);
            foreach (var trail in wilderness.Trails.Routes)
                PaintTrail(trail.Points, "#D9BC8F", 2);
        }
        else if (mapRegion == AtlasRegion.Chaos)
        {
            PaintTrail(skullRoute, SkullRouteColor, 2);
            PaintTrail(backRoute, BackRouteColor, 2);
        }
        layout.Children.Add(new Viewbox { MaxHeight = MapHeight, Stretch = Stretch.Uniform, Child = canvas });
        panel.Children.Add(layout);
        foreach (var (place, index) in AtlasLandmarks(mapRegion).Select((landmark, index) => (landmark, index + 1)))
        {
            var button = GameButton($"{index}   {place.Name}");
            button.MinHeight = 28;
            button.Margin = new Thickness(0, 2, 0, 0);
            button.Foreground = Brush(place.Color);
            button.Click += (_, _) => Mark(place);
            if (markedDestination == place)
                button.BorderBrush = Brush("#D5B977");
            legend.Children.Add(button);
            var pin = new Border
            {
                Child = new TextBlock { Text = index.ToString(), Foreground = Brush("#201C1A"),
                    FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center },
                Width = 18, Height = 18, Background = Brush(place.Color), CornerRadius = new CornerRadius(9),
                BorderBrush = Brush(markedDestination == place ? "#FFFFFF" : "#352C27"), BorderThickness = new Thickness(1),
                Cursor = System.Windows.Input.Cursors.Hand, ToolTip = place.Name
            };
            pin.MouseLeftButtonUp += (_, e) => { Mark(place); e.Handled = true; };
            AddPin(pin, MapPoint(mapRegion, place.X, place.Z), 9);
        }

        if ((mapRegion == AtlasRegion.World || (mapRegion == AtlasRegion.Chaos) == NearChaosInterior) &&
            AtlasBounds(mapRegion).Contains(new Point(position.X, position.Z)))
        {
            var point = MapPoint(mapRegion, position.X, position.Z);
            var forward = new Vector(Math.Sin(yaw), Math.Cos(yaw));
            var side = new Vector(forward.Y, -forward.X);
            var player = new Polygon
            {
                Points = { point + forward * 10, point - forward * 6 + side * 6, point - forward * 6 - side * 6 },
                Fill = Brush("#E7FBFC"), Stroke = Brush("#075864"), StrokeThickness = 2, ToolTip = "You"
            };
            canvas.Children.Add(player);
        }
        AddPin(Label("N ↑", 13, "#F4E9CE"), new Point(MapWidth - 26, 15), 9);

        var footer = new DockPanel { Margin = new Thickness(0, 7, 0, 0) };
        var close = GameButton("Return to game");
        close.Click += (_, _) => ToggleInventory();
        DockPanel.SetDock(close, Dock.Right);
        footer.Children.Add(close);
        if (markedDestination is { } marked)
        {
            var clear = GameButton("Clear waypoint");
            clear.Click += (_, _) => { markedDestination = null; DrawWorldMap(); };
            DockPanel.SetDock(clear, Dock.Right);
            footer.Children.Add(clear);
            footer.Children.Add(Label($"Waypoint · {marked.Name}", 13, "#F6DEAA"));
        }
        else
            footer.Children.Add(Label("Select a landmark to set a waypoint.", 12, "#CDD9E0"));
        panel.Children.Add(footer);
        inventoryPanel.Width = 700;
        inventoryPanel.Child = panel;

        void Mark(MapLandmark destination)
        {
            markedDestination = destination;
            DrawWorldMap();
        }

        void PaintTrail(ReadOnlySpan<TrailPoint> points, string color, double width)
        {
            var line = new Polyline
            {
                Stroke = Brush(color), StrokeThickness = width, StrokeLineJoin = PenLineJoin.Round,
                IsHitTestVisible = false
            };
            foreach (var point in points)
                line.Points.Add(MapPoint(mapRegion, point.X, point.Z));
            canvas.Children.Add(line);
        }

        void AddPin(FrameworkElement pin, Point at, double halfSize)
        {
            Canvas.SetLeft(pin, at.X - halfSize);
            Canvas.SetTop(pin, at.Y - halfSize);
            canvas.Children.Add(pin);
        }
    }

    private void RefreshWaypoint()
    {
        waypointHud.Visibility = playing && !inventoryOpen && !paused && !settingsOpen && markedDestination.HasValue
            ? Visibility.Visible : Visibility.Collapsed;
        if (waypointHud.Visibility != Visibility.Visible || markedDestination is not { } point)
            return;
        point = HuntRouteWaypoint(point);
        var dx = point.X - position.X;
        var dz = point.Z - position.Z;
        var distance = Math.Sqrt(dx * dx + dz * dz);
        var heading = (int)Math.Round(Math.Atan2(dx, -dz) * 4 / Math.PI);
        var right = -dx * Math.Cos(yaw) + dz * Math.Sin(yaw);
        var forward = dx * Math.Sin(yaw) + dz * Math.Cos(yaw);
        var turn = (int)Math.Round(Math.Atan2(right, forward) * 4 / Math.PI);
        var arrow = "↑↗→↘↓↙←↖"[(turn + 8) % 8];
        waypointHud.Text = distance < 2.4
            ? $"{point.Name}  ·  {(point.Underground && !NearChaosInterior ? "below you" : "nearby")}"
            : $"{point.Name}  ·  {distance:F0} m {AtlasHeadings[(heading + 8) % 8]}  {arrow}";
    }

    private IEnumerable<MapLandmark> AtlasLandmarks(AtlasRegion region)
    {
        const string town = "#D7E9F1", gold = "#F9D69B", chaos = "#FFC6A6";
        if (region == AtlasRegion.Order)
        {
            foreach (var gate in TownGates.Order.ToArray())
                yield return new MapLandmark($"{gate.Direction} Gate", gate.X, gate.Z, town);
            yield return new MapLandmark("Spiral garden", OrderPlan.CenterX, OrderPlan.CenterZ, gold);
            yield return new MapLandmark("Welcome Hall", WorldSites.BlueX, WorldSites.BlueZ, town);
            yield return new MapLandmark("Order Bank", TownBanks.Order.X, TownBanks.Order.Z, gold);
            yield return new MapLandmark("Market", OrderVendors.ReagentHall.X, OrderVendors.ReagentHall.Z, gold);
            yield return FromPoint("Public crossing to Chaos", PublicCrossing.Order.Arch, "#C6BCE2");
            yield break;
        }
        if (region == AtlasRegion.Chaos)
        {
            yield return FromPoint("Skull Gate stairs", ChaosCavern.Skull.Cavern, chaos, true);
            yield return FromPoint("Back Passage", ChaosCavern.Back.Cavern, chaos, true);
            yield return FromPoint("Ashwatch", ChaosCavern.Spawn, chaos, true);
            yield return new MapLandmark("Chaos Bank", TownBanks.Chaos.X, TownBanks.Chaos.Z, gold, true);
            yield return new MapLandmark("Cake Tree", ChaosRelics.CakeTreeX, ChaosRelics.CakeTreeZ, gold, true);
            yield return FromPoint("Bunt’s forge", ChaosHall.Smith, gold, true);
            yield return FromPoint("Marvin’s shop", ChaosHall.MagicShop, gold, true);
            yield return FromPoint("Public crossing to Order", PublicCrossing.Chaos.Arch, "#C6BCE2", true);
            yield break;
        }
        yield return FromPoint("Order", WorldSites.BlueSpawn, town);
        yield return FromPoint("Skull Gate", ChaosCavern.Skull.Surface, chaos);
        yield return FromPoint("Back Passage", ChaosCavern.Back.Surface, chaos);
        yield return FromPoint("Public crossing to Chaos", PublicCrossing.Order.Arch, "#C6BCE2");
        yield return new MapLandmark("Clan hill", ClanRules.HillX, ClanRules.HillZ, gold);
        yield return new MapLandmark("Willowbank", SurvivalRules.WorkbenchX, SurvivalRules.WorkbenchZ, town);
        foreach (var ruin in wilderness.Ruins.ToArray())
            yield return new MapLandmark(ruin.Name, ruin.X, ruin.Z, "#C6BCE2");

        static MapLandmark FromPoint(string name, TravelPoint point, string color, bool underground = false) =>
            new(name, point.X, point.Z, color, underground);
    }

    private static Rect AtlasBounds(AtlasRegion region) => region switch
    {
        AtlasRegion.Order => new Rect(-39, 13, 82, 68),
        AtlasRegion.Chaos => new Rect(3, -62, 70, 57),
        _ => new Rect(-WorldEdge, -WorldEdge, 2 * WorldEdge, 2 * WorldEdge)
    };

    private static Point MapPoint(AtlasRegion region, double x, double z)
    {
        var bounds = AtlasBounds(region);
        var scale = Math.Min((MapWidth - 16) / bounds.Width, (MapHeight - 16) / bounds.Height);
        return new Point(MapWidth / 2 + (x - bounds.X - bounds.Width / 2) * scale,
            MapHeight / 2 + (z - bounds.Y - bounds.Height / 2) * scale);
    }

    private static DrawingImage DrawMapTerrain(AtlasRegion region)
    {
        var image = new DrawingGroup();
        var paints = new[] { "#6D815B", "#778965", "#82916A", "#8D9970", "#9A9C76", "#A6A280", "#B1A88A" }
            .Select(Brush).ToArray();
        var roads = Brush("#C2B292");
        var city = Brush("#8D9497");
        var stone = Brush("#66515B");
        var refuge = Brush("#9A6F58");
        var bounds = AtlasBounds(region);
        using (var draw = image.Open())
        {
            draw.DrawRectangle(Brush("#202D36"), new Pen(Brush("#657584"), 2), new Rect(0, 0, MapWidth, MapHeight));
            var sample = region == AtlasRegion.World ? 3 : 1.05;
            for (var z = bounds.Top; z < bounds.Bottom; z += sample)
            for (var x = bounds.Left; x < bounds.Right; x += sample)
            {
                var tile = new Rect(MapPoint(region, x, z),
                    MapPoint(region, Math.Min(x + sample, bounds.Right), Math.Min(z + sample, bounds.Bottom)));
                var ground = WorldTerrain.GroundAt(x, z);
                var shade = Math.Clamp((int)Math.Round(ground * 0.74), 0, paints.Length - 1);
                var paint = region == AtlasRegion.Chaos ? ChaosCavern.IsOpen(x, ChaosCavern.Floor + 1, z) ? refuge : stone
                    : TownLayout.Paving(x, z) is not null ? roads
                    : TownLayout.InBlue(x, z) ? city : paints[shade];
                draw.DrawRectangle(paint, null, new Rect(tile.X, tile.Y, tile.Width + 0.38, tile.Height + 0.38));
            }
            if (region == AtlasRegion.Chaos)
            {
                var stair = new Pen(Brush("#F0B77A"), 5) { DashStyle = DashStyles.Dot };
                foreach (var path in new[] { ChaosStairs.Skull, ChaosStairs.Back })
                {
                    var (x1, z1) = path.Point(path.Start, path.Center);
                    var (x2, z2) = path.Point(path.Exit, path.Center);
                    draw.DrawLine(stair, MapPoint(region, x1, z1), MapPoint(region, x2, z2));
                }
            }
            else
            {
                var river = new StreamGeometry();
                using (var line = river.Open())
                {
                    line.BeginFigure(MapPoint(region, bounds.Left, WorldTerrain.River(bounds.Left)), false, false);
                    for (var x = bounds.Left + 1; x <= bounds.Right; x++)
                        line.LineTo(MapPoint(region, x, WorldTerrain.River(x)), true, false);
                }
                var mapArea = new Rect(MapPoint(region, bounds.Left, bounds.Top), MapPoint(region, bounds.Right, bounds.Bottom));
                draw.PushClip(new RectangleGeometry(mapArea));
                draw.DrawGeometry(null, new Pen(Brush("#477782"), 4), river);
                draw.Pop();
                var gateInk = new Pen(Brush("#CCE3FA"), 2.8);
                foreach (var gate in TownGates.Order)
                {
                    var a = gate.At(0, -TownGate.HalfOpening);
                    var b = gate.At(0, TownGate.HalfOpening);
                    draw.DrawLine(gateInk, MapPoint(region, a.X, a.Z), MapPoint(region, b.X, b.Z));
                }
            }
        }
        image.Freeze();
        var result = new DrawingImage(image);
        result.Freeze();
        return result;
    }
}
