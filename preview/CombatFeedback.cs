using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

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
    private readonly TextBlock targetLaw = new()
    {
        FontSize = 14, Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(0, 80, 0, 0),
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        IsHitTestVisible = false, Visibility = Visibility.Collapsed
    };
    private double hitFeedback, hurtFeedback;
    private byte? lastPresenceHealth;

    private double HurtFlinch => Flinch(hurtFeedback);

    private static double Flinch(double remaining)
    {
        var phase = Math.Clamp(1 - remaining / HurtDuration, 0, 1);
        return Math.Sin(phase * Math.PI) * Math.Pow(1 - phase, 1.7);
    }

    private Vector3D PlayerViewUp(Vector3D look)
    {
        var up = new Vector3D(0, 1, 0);
        if (!playing || thirdPerson || HurtFlinch == 0 || look.LengthSquared < 0.001)
            return up;
        look.Normalize();
        var roll = Matrix3D.Identity;
        roll.Rotate(new Quaternion(look, HurtFlinch * 6));
        return roll.Transform(up);
    }

    private void PresentTargetLaw()
    {
        if (!playing || inventoryOpen || commandOpen || settingsOpen || paused || remoteCharacters.Count == 0)
        {
            targetLaw.Visibility = Visibility.Collapsed;
            return;
        }
        var pose = LocalPose();
        var aim = CombatAim.Forward(pose);
        var origin = CombatAim.Eye(pose);
        var eye = new Point3D(origin.X, origin.Y, origin.Z);
        var ray = new Vector3D(aim.X, aim.Y, aim.Z);
        var reach = 8f;
        Alignment? alignment = null;
        foreach (var actor in remoteCharacters.Values)
        {
            var target = actor.Target;
            if (target.Down)
                continue;
            var distance = CombatAim.HitAdventurer(origin, aim, target, 0.12f);
            if (distance >= reach || !NameInSight(eye, ray * distance))
                continue;
            reach = distance;
            alignment = target.Alignment;
        }
        if (alignment is null)
        {
            targetLaw.Visibility = Visibility.Collapsed;
            return;
        }
        var (label, color) = alignment.Value switch
        {
            Alignment.Criminal => ("Criminal", "#D8D8DD"),
            Alignment.Outlaw => ("Murderer", "#FF9D90"),
            _ => ("Lawful", "#A9D9FF")
        };
        if (targetLaw.Text != label)
        {
            targetLaw.Text = label;
            targetLaw.Foreground = Brush(color);
            targetLaw.Background = Brush("#D017262B");
        }
        targetLaw.Visibility = Visibility.Visible;
    }

    private void ClearCombatFeedback()
    {
        hitFeedback = hurtFeedback = 0;
        lastPresenceHealth = null;
        confirmedHit.Visibility = hurtOverlay.Visibility = Visibility.Collapsed;
        targetLaw.Visibility = Visibility.Collapsed;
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
