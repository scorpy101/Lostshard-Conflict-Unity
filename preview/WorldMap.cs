using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private bool mapOpen;
    private const double MapWidth = 632, MapHeight = 394;
    private static readonly Lazy<DrawingImage> kingdomMap = new(DrawMapTerrain);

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
        var panel = new StackPanel();
        panel.Children.Add(Label("Map", 23, "#F2E2B4"));
        var canvas = new Canvas { Width = MapWidth, Height = MapHeight, ClipToBounds = true };
        canvas.Children.Add(new Image { Width = MapWidth, Height = MapHeight, Source = kingdomMap.Value, Stretch = Stretch.Fill });

        Mark(2.5, 46.0, "ORDER", "#EAD591", -62);
        Mark(WorldSites.BlueX, WorldSites.BlueZ, "Welcome Hall", "#EAD591", 9, -8);
        Mark(30.5, -26, "CHAOS", "#E8A08A", 8);
        Mark(ChaosCavern.Skull.Surface.X, ChaosCavern.Skull.Surface.Z, "Skull Gate", "#FFC089", 13, 7);
        Mark(ChaosCavern.Back.Surface.X, ChaosCavern.Back.Surface.Z, "Back Passage", "#FFC089", 10, -3);
        Mark(ClanRules.HillX, ClanRules.HillZ, "Hill", "#DFC89F", 8, -15);
        Mark(position.X, position.Z, NearChaosInterior ? "You / underground" : "You", "#FFF0B5", 14, 9);

        var view = new Viewbox
        {
            MaxHeight = 388, Stretch = Stretch.Uniform,
            Child = canvas, HorizontalAlignment = HorizontalAlignment.Center
        };
        panel.Children.Add(view);
        AddInventoryAction(panel, "Return to game", ToggleInventory);
        inventoryPanel.Width = 700;
        inventoryPanel.Child = panel;

        void Mark(double x, double z, string text, string fill, double dx, double dy = -15)
        {
            var point = MapPoint(x, z);
            var marker = new System.Windows.Shapes.Ellipse
            {
                Width = 8, Height = 8, Fill = Brush(fill), Stroke = Brush("#302823"), StrokeThickness = 1.5
            };
            Canvas.SetLeft(marker, point.X - 4);
            Canvas.SetTop(marker, point.Y - 4);
            canvas.Children.Add(marker);
            var plaque = new Border
            {
                Child = Label(text, 12, fill), Background = Brush("#E12D2928"),
                Padding = new Thickness(5, 0, 5, 0), CornerRadius = new CornerRadius(3)
            };
            Canvas.SetLeft(plaque, Math.Clamp(point.X + dx, 5, MapWidth - 102));
            Canvas.SetTop(plaque, Math.Clamp(point.Y + dy, 5, MapHeight - 25));
            canvas.Children.Add(plaque);
        }
    }

    private static Point MapPoint(double x, double z) =>
        new((x + WorldEdge) / (2 * WorldEdge) * MapWidth, (z + WorldEdge) / (2 * WorldEdge) * MapHeight);

    private static DrawingImage DrawMapTerrain()
    {
        var image = new DrawingGroup();
        var heightColors = new[] { "#6D815B", "#778965", "#82916A", "#8D9970", "#9A9C76", "#A6A280", "#B1A88A" };
        var paints = heightColors.Select(Brush).ToArray();
        var roads = Brush("#ADA485");
        var rivers = Brush("#517882");
        var city = Brush("#9A948C");
        var underground = Brush("#806268");
        using (var draw = image.Open())
        {
            const double sample = 3;
            for (double z = -WorldEdge; z < WorldEdge; z += sample)
            for (double x = -WorldEdge; x < WorldEdge; x += sample)
            {
                var here = MapPoint(x, z);
                var next = MapPoint(x + sample, z + sample);
                var grade = WorldTerrain.GroundAt(x, z);
                var shade = Math.Clamp((int)Math.Round(grade * 0.74), 0, paints.Length - 1);
                var paint = TownLayout.Paving(x, z) is not null ? roads :
                    TownLayout.InBlue(x, z) ? city : ChaosCavern.Contains(x, z) ? underground : paints[shade];
                draw.DrawRectangle(paint, null, new Rect(here, next));
            }
            var channel = new StreamGeometry();
            using (var line = channel.Open())
            {
                line.BeginFigure(MapPoint(-WorldEdge, WorldTerrain.River(-WorldEdge)), false, false);
                for (var x = -WorldEdge + 1; x <= WorldEdge; x++)
                    line.LineTo(MapPoint(x, WorldTerrain.River(x)), true, false);
            }
            draw.DrawGeometry(null, new Pen(rivers, 4), channel);
            var gateInk = new Pen(Brush("#5A97D4"), 2.4);
            foreach (var gate in TownGates.Order)
            {
                var from = gate.At(0, -TownGate.HalfOpening);
                var to = gate.At(0, TownGate.HalfOpening);
                draw.DrawLine(gateInk, MapPoint(from.X, from.Z), MapPoint(to.X, to.Z));
            }
            draw.DrawRectangle(null, new Pen(Brush("#A59A7E"), 3), new Rect(0, 0, MapWidth, MapHeight));
            draw.DrawLine(new Pen(Brush("#DBCC9F"), 2), new Point(MapWidth - 22, 46), new Point(MapWidth - 22, 16));
            draw.DrawLine(new Pen(Brush("#DBCC9F"), 2), new Point(MapWidth - 27, 23), new Point(MapWidth - 22, 16));
            draw.DrawLine(new Pen(Brush("#DBCC9F"), 2), new Point(MapWidth - 17, 23), new Point(MapWidth - 22, 16));
        }
        image.Freeze();
        var result = new DrawingImage(image);
        result.Freeze();
        return result;
    }
}
