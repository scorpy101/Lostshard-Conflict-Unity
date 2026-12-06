using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private const double HitDuration = 0.24;
    private const double HurtDuration = 0.43;
    private readonly Border hurtOverlay = new()
    {
        IsHitTestVisible = false,
        Visibility = Visibility.Collapsed,
        Background = new RadialGradientBrush
        {
            Center = new Point(0.5, 0.5),
            RadiusX = 0.68,
            RadiusY = 0.68,
            GradientStops =
            {
                new GradientStop(Colors.Transparent, 0.31),
                new GradientStop(Color.FromArgb(38, 161, 33, 51), 0.53),
                new GradientStop(Color.FromArgb(203, 176, 32, 47), 1)
            }
        }
    };
    private readonly TextBlock confirmedHit = new()
    {
        Text = "×",
        FontSize = 39,
        FontWeight = FontWeights.Bold,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        IsHitTestVisible = false,
        Visibility = Visibility.Collapsed
    };
    private double hitFeedback, hurtFeedback;
    private byte? lastPresenceHealth;

    private void ClearCombatFeedback()
    {
        hitFeedback = hurtFeedback = 0;
        lastPresenceHealth = null;
        confirmedHit.Visibility = hurtOverlay.Visibility = Visibility.Collapsed;
    }

    private void ConfirmHit(bool defeated)
    {
        hitFeedback = HitDuration;
        confirmedHit.Foreground = Brush(defeated ? "#FFB269" : "#FFF3C7");
        PlayCue(AudioCue.Impact);
    }

    private void ShowHurt()
    {
        hurtFeedback = HurtDuration;
        PlayCue(AudioCue.Hurt);
    }

    private void AnimateCombatFeedback(double dt)
    {
        hurtFeedback = Math.Max(0, hurtFeedback - dt);
        hitFeedback = Math.Max(0, hitFeedback - dt);
        hurtOverlay.Visibility = hurtFeedback > 0 ? Visibility.Visible : Visibility.Collapsed;
        hurtOverlay.Opacity = Math.Sqrt(hurtFeedback / HurtDuration);
        confirmedHit.Visibility = hitFeedback > 0 && !inventoryOpen && !commandOpen && !settingsOpen && !paused
            ? Visibility.Visible : Visibility.Collapsed;
        confirmedHit.Opacity = Math.Min(1, hitFeedback * 8);
    }
}
