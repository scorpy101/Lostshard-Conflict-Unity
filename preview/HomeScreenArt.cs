using System.Globalization;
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
        internal static readonly FontFamily Family = new(new Uri(AppContext.BaseDirectory), "./Fonts/#Caveat");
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
        var lettering = new FormattedText("Lostshard", CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            GameLettering.Bold, 68, Brushes.White, 1);
        var geometry = lettering.BuildGeometry(new Point());
        var finish = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0), EndPoint = new Point(0, 1),
            GradientStops =
            {
                new GradientStop(Color.FromRgb(255, 248, 225), 0),
                new GradientStop(Color.FromRgb(255, 237, 193), 0.44),
                new GradientStop(Color.FromRgb(235, 184, 108), 0.52),
                new GradientStop(Color.FromRgb(255, 222, 147), 1)
            }
        };
        var mark = new DrawingGroup();
        using (var drawing = mark.Open())
        {
            drawing.PushTransform(new TranslateTransform(1, 3));
            drawing.DrawGeometry(Brush("#5B331F"), new Pen(Brush("#5B331F"), 3), geometry);
            drawing.Pop();
            drawing.DrawGeometry(finish, new Pen(Brush("#FFDE9E"), 0.8), geometry);
        }
        var image = new DrawingImage(mark);
        image.Freeze();
        return image;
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
