using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private const double HomePanelWidth = 316;
    private const double HomeStageInset = 132;

    private static class GameLettering
    {
        internal static readonly FontFamily Family = new(new Uri(AppContext.BaseDirectory), "./Fonts/#Comfortaa");
        internal static readonly Typeface Bold = new(Family, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
        internal static readonly Lazy<DrawingImage> Wordmark = new(CreateWordmark);
    }

    private static TextBlock MenuTitle(string text, double size = 26)
    {
        var label = Label(text, size, "#F8E5BC");
        label.FontWeight = FontWeights.Bold;
        return label;
    }

    private static DrawingImage CreateWordmark()
    {
        // Centerlines of the original Lostshard wordmark, drawn on a 24-unit cap height.
        var letters = new[]
        {
            ("M 0,0 V 16 Q 0,24 8,24 H 18", 18), // L
            ("M 24,12 A 12,12 0 1 1 0,12 A 12,12 0 1 1 24,12", 24), // O
            ("M 22,0 H 8 C -2,0 -2,12 8,12 H 15 C 25,12 25,24 15,24 H 1", 22), // S
            ("M 0,2 Q 3,0 7,0 H 17 Q 21,0 24,2 M 12,0 V 24", 24), // T
            ("M 22,0 H 8 C -2,0 -2,12 8,12 H 15 C 25,12 25,24 15,24 H 1", 22), // S
            ("M 0,0 V 24 M 23,0 V 24 M 0,16 Q 0,11 7,11 H 16 Q 23,11 23,16", 23), // H
            ("M 0,24 V 13 C 0,-4 24,-4 24,13 V 24", 24), // A
            ("M 0,0 H 14 C 25,0 25,12 14,12 H 7 Q 0,12 0,19 V 24 M 10,12 Q 18,16 24,24", 24), // R
            ("M 0,0 H 10 C 29,0 29,24 10,24 H 0", 24) // D
        };
        var geometry = new GeometryGroup();
        double offset = 0;
        for (var i = 0; i < letters.Length; i++)
        {
            var (path, width) = letters[i];
            var glyph = Geometry.Parse(path).Clone();
            glyph.Transform = new TranslateTransform(offset, 0);
            geometry.Children.Add(glyph);
            if (i == 6)
                geometry.Children.Add(new EllipseGeometry(new Point(offset + 12, 13), 0.9, 0.9));
            offset += width + 6;
        }
        var mark = new DrawingGroup();
        using (var drawing = mark.Open())
        {
            drawing.DrawGeometry(null, Glow("#2BFF9A4A", 8), geometry);
            drawing.DrawGeometry(null, Glow("#75FFD095", 4.1), geometry);
            drawing.DrawGeometry(null, Glow("#FFF6E4", 2.3), geometry);
        }
        var image = new DrawingImage(mark);
        image.Freeze();
        return image;

        static Pen Glow(string color, double width) => new(Brush(color), width)
        {
            StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round
        };
    }

    private static BitmapImage LoadHomeEmblem()
    {
        var emblem = new BitmapImage(new Uri(Path.Combine(AppContext.BaseDirectory, "Art", "LostshardSpiral.png")));
        emblem.Freeze();
        return emblem;
    }

    private static FrameworkElement HomeArtwork(ImageSource emblem)
    {
        var background = new Grid { IsHitTestVisible = false, Margin = new Thickness(HomePanelWidth, 0, 0, 0) };
        background.Background = new RadialGradientBrush(
            (Color)ColorConverter.ConvertFromString("#30445A"), (Color)ColorConverter.ConvertFromString("#101923"));
        var spiral = new ImageBrush(emblem)
        {
            Viewbox = new Rect(0.12, 0.273, 0.76, 0.419),
            Stretch = Stretch.UniformToFill,
            AlignmentX = AlignmentX.Left,
            Opacity = 0.63
        };
        background.Children.Add(new Border { Background = spiral });
        background.Children.Add(new Border
        {
            Background = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0), EndPoint = new Point(0, 1),
                GradientStops =
                {
                    new GradientStop(Color.FromArgb(235, 13, 20, 29), 0),
                    new GradientStop(Color.FromArgb(0, 13, 20, 29), 0.42),
                    new GradientStop(Color.FromArgb(36, 13, 20, 29), 0.62),
                    new GradientStop(Color.FromArgb(250, 13, 20, 29), 1)
                }
            }
        });
        return background;
    }

    private static FrameworkElement HomeHeader(ImageSource emblem)
    {
        var heading = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        var badge = new Border
        {
            Width = 55, Height = 55, BorderBrush = Brush("#AB7D4F"), BorderThickness = new Thickness(1),
            Margin = new Thickness(0, 0, 10, 0),
            Child = new Image { Source = emblem, Stretch = Stretch.UniformToFill }
        };
        DockPanel.SetDock(badge, Dock.Left);
        heading.Children.Add(badge);
        heading.Children.Add(new Image { Source = GameLettering.Wordmark.Value, Stretch = Stretch.Uniform });
        return heading;
    }
}
