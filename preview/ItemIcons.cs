using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ShapePath = System.Windows.Shapes.Path;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static readonly Lazy<Dictionary<Item, Geometry>> inventoryIconGeometry = new(() =>
        Enum.GetValues<Item>().ToDictionary(item => item, item =>
        {
            var geometry = Geometry.Parse(ItemIcon(item).Shape);
            geometry.Freeze();
            return geometry;
        }));

    private static FrameworkElement ItemTile(Item item, int amount, bool available, int key = 0,
        string? subtitle = null)
    {
        var tile = new Grid { MinWidth = 38, Height = 37, Opacity = available ? 1 : 0.58 };
        if (item != Item.Empty && available)
        {
            var (_, color, accent) = ItemIcon(item);
            var icon = new ShapePath
            {
                Data = inventoryIconGeometry.Value[item], Fill = Brush(color), Stroke = Brush(accent),
                StrokeThickness = 0.85, Stretch = Stretch.Uniform, Width = 22, Height = 22,
                Margin = new Thickness(7, 4, 7, subtitle == null ? 2 : 10),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
            };
            tile.Children.Add(icon);
        }
        if (key > 0)
        {
            var number = new TextBlock { Text = key.ToString(), FontSize = 9, Foreground = Brush("#CAD9CF"),
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            tile.Children.Add(number);
        }
        if (amount > 0)
        {
            var count = new TextBlock { Text = amount.ToString(), FontSize = 10, FontWeight = FontWeights.Bold,
                Foreground = Brush("#F0F0D4"), HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom };
            tile.Children.Add(count);
        }
        if (subtitle is not null && available)
            tile.Children.Add(new TextBlock { Text = subtitle, FontSize = 8, Foreground = Brush("#F3D19D"),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 4, 0) });
        return tile;
    }

    private static (string Shape, string Color, string Edge) ItemIcon(Item item) => item switch
    {
        Item.Sword or Item.WoodenSword => ("M2,20 L7,15 L5,13 L7,11 L10,14 L18,4 L22,2 L20,7 L12,16 L14,18 L12,20 L9,18 L4,23 Z",
            item == Item.WoodenSword ? "#C7996C" : "#D6E0DA", "#756146"),
        Item.Pick or Item.WoodenPick or Item.CopperPick => ("M3,6 Q13,1 21,8 L22,13 L18,10 L15,8 L8,22 L4,20 L11,7 Q6,7 3,9 Z",
            item switch { Item.WoodenPick => "#C7996C", Item.CopperPick => "#D09470", _ => "#A3B5B9" }, "#725D52"),
        Item.Axe or Item.WoodenAxe => ("M5,21 L13,7 L10,5 L15,2 L22,5 L20,12 L16,10 L8,23 Z", item == Item.WoodenAxe ? "#C7996C" : "#C6CECD", "#795F50"),
        Item.Campfire => ("M3,20 L8,16 L5,12 L11,14 L14,4 L20,15 L17,17 L22,20 L19,22 L12,20 L5,22 Z",
            "#D88A54", "#7C5146"),
        Item.Stew => ("M2,10 L22,10 L18,18 Q12,23 6,18 Z M7,7 L9,4 M12,7 L14,3 M17,7 L18,4", "#C38C57", "#714D3D"),
        Item.Petal => ("M12,21 Q7,15 5,11 Q2,5 7,4 Q12,4 12,9 Q12,4 17,4 Q22,6 19,11 Q17,17 12,21 Z", "#C37991", "#765064"),
        Item.RawMeat or Item.CookedMeat => ("M5,18 L8,13 Q5,7 11,4 Q17,1 21,6 Q24,11 19,14 L12,15 L8,21 Z",
            item == Item.RawMeat ? "#BC6B70" : "#9B664B", "#775045"),
        Item.Chest => ("M2,9 L5,4 L19,4 L22,9 L22,20 L2,20 Z M2,11 L22,11 M10,10 L14,10 L14,15 L10,15 Z",
            "#BA8B54", "#604836"),
        Item.Door => ("M5,2 L19,2 L19,22 L5,22 Z M8,4 L16,4 L16,10 L8,10 Z M15,14 L18,14",
            "#B38660", "#654933"),
        Item.Stick => ("M4,20 L16,4 L15,2 L20,1 L22,4 L18,6 L8,23 Z", "#B48963", "#695647"),
        Item.TimberBlock => ("M3,5 L21,5 L21,19 L3,19 Z M3,9 L21,9 M3,14 L21,14 M12,9 L12,14",
            "#D6AC7C", "#745644"),
        Item.Timber => ("M3,7 L12,2 L21,7 L21,17 L12,22 L3,17 Z M4,8 L12,12 L20,8 M12,12 L12,21",
            "#B78B63", "#6E5345"),
        Item.Stone or Item.StoneBlock => ("M3,7 L12,2 L21,7 L21,17 L12,22 L3,17 Z M4,8 L12,12 L20,8 M12,12 L12,21",
            "#A3ADB2", "#53636B"),
        Item.GlassBlock => ("M3,7 L12,2 L21,7 L21,17 L12,22 L3,17 Z M4,8 L12,12 L20,8 M12,12 L12,21",
            "#A4CDD5", "#568090"),
        Item.Terracotta or Item.Clay => ("M3,7 L12,2 L21,7 L21,17 L12,22 L3,17 Z M4,8 L12,12 L20,8 M12,12 L12,21",
            "#BC6959", "#784542"),
        Item.Feathers => ("M3,21 Q3,6 20,2 Q24,14 8,19 L5,23 Z M7,18 L19,6", "#F0E5C8", "#A19076"),
        Item.Berries => ("M7,7 A5,5 0 1 1 7,17 A5,5 0 1 1 7,7 M17,9 A5,5 0 1 1 17,19 A5,5 0 1 1 17,9",
            "#C36176", "#6F4559"),
        Item.MendScroll or Item.LightScroll or Item.ScreechScroll or Item.GateScroll => ("M4,3 L20,3 L20,7 L17,10 L17,21 L3,21 L3,17 L6,14 L6,6 Z M9,9 L15,9 M9,12 L15,12",
            "#E1C494", "#826447"),
        Item.Coal => ("M3,14 L9,4 L17,6 L22,15 L16,22 L7,20 Z M9,4 L12,14 L22,15",
            "#605766", "#2E2733"),
        Item.Copper => ("M2,15 L8,6 L15,4 L22,13 L16,21 L7,21 Z", "#DB8964", "#815846"),
        Item.Iron => ("M2,15 L8,6 L15,4 L22,13 L16,21 L7,21 Z", "#D4C4B4", "#776E68"),
        Item.Bow => ("M6,2 Q22,6 21,18 L18,23 L16,21 Q21,13 13,6 Z M6,2 L15,20", "#C69667", "#A9876C"),
        Item.Arrows => ("M2,19 L16,5 L14,3 L22,2 L21,10 L18,7 L5,22 Z", "#E6C490", "#7E6952"),
        Item.FishingRod => ("M3,21 L13,5 Q16,2 19,4 L17,6 L6,23 Z M19,4 L20,18 Q20,22 16,21", "#C69667", "#A9876C"),
        Item.RawFish or Item.CookedFish => ("M1,7 L7,12 Q15,4 23,12 Q15,20 7,14 L1,19 Z M18,12 L19,12",
            item == Item.RawFish ? "#75BBC1" : "#AF7954", "#606A66"),
        Item.Embers => ("M11,22 Q1,19 8,10 L11,14 Q17,8 13,1 Q24,11 21,18 L17,22 Z", "#E98050", "#864A40"),
        _ => ("M12,2 L21,9 L18,20 L6,20 L3,9 Z M12,2 L10,13 L18,20", "#A691C3", "#66527D")
    };
}
