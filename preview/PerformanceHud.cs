using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly TextBlock performanceHud = new()
    {
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Top,
        Margin = new Thickness(13),
        Padding = new Thickness(8, 4, 8, 4),
        Background = Brush("#D017262B"),
        Foreground = Brush("#E8F3EF"),
        IsHitTestVisible = false,
        Visibility = Visibility.Collapsed
    };
    private TimeSpan lastPresented, firstPresented;
    private int presentedFrames;
    private readonly double[] recentFrameTimes = new double[360];
    private int recentFrameCount;
    private long lastWorldHud;
    private readonly TextBlock coordinatesHud = new()
    {
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Top,
        Margin = new Thickness(17, 48, 0, 0),
        Padding = new Thickness(8, 4, 8, 4),
        Background = Brush("#D017262B"),
        Foreground = Brush("#E8F3EF"),
        IsHitTestVisible = false,
        Visibility = Visibility.Collapsed
    };
    private bool showCoordinates;

    private void ToggleCoordinates()
    {
        showCoordinates = !showCoordinates;
        RefreshCoordinates();
    }

    private void RefreshCoordinates()
    {
        coordinatesHud.Visibility = playing && showCoordinates ? Visibility.Visible : Visibility.Collapsed;
        if (coordinatesHud.Visibility == Visibility.Visible)
            coordinatesHud.Text = FormattableString.Invariant($"X {position.X:F1}   Y {position.Y:F1}   Z {position.Z:F1}");
    }

    private void MeasurePresentation(object? sender, EventArgs args)
    {
        if (!playing || !options.ShowFps || args is not RenderingEventArgs frame)
        {
            if (performanceHud.Visibility != Visibility.Collapsed)
                performanceHud.Visibility = Visibility.Collapsed;
            presentedFrames = 0;
            recentFrameCount = 0;
            lastPresented = default;
            return;
        }
        if (presentedFrames == 0)
            firstPresented = frame.RenderingTime;
        if (lastPresented == frame.RenderingTime)
            return;
        if (presentedFrames > 0 && recentFrameCount < recentFrameTimes.Length)
            recentFrameTimes[recentFrameCount++] = (frame.RenderingTime - lastPresented).TotalMilliseconds;
        lastPresented = frame.RenderingTime;
        presentedFrames++;
        var duration = (lastPresented - firstPresented).TotalSeconds;
        if (duration < 1)
            return;
        if (recentFrameCount == 0)
            return;
        Array.Sort(recentFrameTimes, 0, recentFrameCount);
        var slowerFrames = recentFrameTimes[(int)Math.Ceiling(recentFrameCount * 0.95) - 1];
        performanceHud.Text = $"{(presentedFrames - 1) / duration:F0} FPS  ·  {1000 * duration / (presentedFrames - 1):F1} ms avg  ·  {slowerFrames:F1} ms P95";
        performanceHud.Visibility = Visibility.Visible;
        firstPresented = lastPresented;
        presentedFrames = 1;
        recentFrameCount = 0;
    }

    private void RefreshWorldHud()
    {
        var now = Environment.TickCount64;
        if (now - lastWorldHud < 66)
            return;
        lastWorldHud = now;
        RefreshCoordinates();
        RefreshWaypoint();
        UpdatePlotHud();
        UpdateSurvivalHud();
        UpdateHuntHud();
        UpdateStarterGuide();
    }

    private void ApplyGraphicsOptions()
    {
        gameCamera.FarPlaneDistance = options.ShortView ? 104 : 182;
        RenderOptions.SetEdgeMode(viewport, options.SmoothEdges ? EdgeMode.Unspecified : EdgeMode.Aliased);
        activeChunk = null;
        if (playing)
            ViewPlayer();
    }
}
