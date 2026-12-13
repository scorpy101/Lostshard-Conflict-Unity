using System.Windows;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CapturePunchFrame(int frame)
    {
        if (frame == 0)
        {
            networked = true;
            StartPlay(false);
            yaw = 0;
            pitch = 0;
            var hand = bareHand ?? throw new InvalidOperationException("The player has no fist model.");
            var windup = GripPoint(hand, 0.18);
            var strike = GripPoint(hand, 0.36);
            var followThrough = GripPoint(hand, 0.45);
            var recovery = GripPoint(hand, 0.65);
            var rest = GripPoint(hand, 1);
            if (!(windup.Y > strike.Y && strike.Y > followThrough.Y &&
                windup.X < strike.X && strike.X < followThrough.X &&
                windup.Z < followThrough.Z && recovery.Y < followThrough.Y && rest.X < followThrough.X))
                throw new InvalidOperationException("The fist should sweep down and left from the upper right before recovering below the frame.");
        }

        var cycle = frame % 20;
        var phase = Math.Clamp((cycle - 3) / 12d, 0, 1);
        sparringSwing = cycle is >= 3 and < 15 ? (1 - phase) * MeleeSwingDuration : 0;
        DrawSparring(0);
        ViewPlayer();
    }

    private Point3D GripPoint(Model3D mesh, double phase) =>
        FirstPersonGrip(mesh, 0, (1 - phase) * MeleeSwingDuration).Transform(new Point3D());

    private void CaptureThirdPersonStrikeFrame(int frame)
    {
        var take = frame % 20;
        if (frame == 0)
        {
            VerifyThirdPersonArc();
            networked = true;
            StartPlay(false);
            ToggleCamera();
        }
        if (take == 0)
        {
            species = (AdventurerSpecies)(frame / 20);
            playerRig = CreatePlayerRig();
            position = GroundPoint(0.3, 5.8);
            grounded = true;
            yaw = Math.PI;
            pitch = 0;
        }
        if (take is 0 or 10)
        {
            pendingCombatIntent = CombatIntent.None;
            QueueCombat(CombatIntent.Punch);
        }
        var phase = Math.Min(1, take % 10 * 0.12);
        sparringSwing = (1 - phase) * MeleeSwingDuration;
        animationTime += 0.055;
        DrawSparring(0);
        ViewPlayer();
        var eye = position + new Vector3D(2.5, 1.65, take < 10 ? 2.3 : -2.3);
        SetCamera(eye, position + new Vector3D(0, 0.75, -0.23) - eye, 55);
        hotbar.Visibility = aimMarker.Visibility = Visibility.Collapsed;
    }

    private static void VerifyThirdPersonArc()
    {
        var shoulder = new Point3D(-0.23, 0.83, 0);
        var elbow = new Point3D(-0.34, 0.64, 0.045);
        var fist = new Point3D(-0.46, 0.46, 0.11);
        foreach (var sword in new[] { false, true })
        {
            var wind = StrikePose.Sample(0.20, sword).Arm;
            var hit = StrikePose.Sample(0.43, sword).Arm;
            var finish = StrikePose.Sample(0.56, sword).Arm;
            var high = wind.AtForearm(shoulder, elbow).Transform(fist);
            var contact = hit.AtForearm(shoulder, elbow).Transform(fist);
            var low = finish.AtForearm(shoulder, elbow).Transform(fist);
            var upper = shoulder + (elbow - shoulder) * 0.5;
            if (!(high.Y > contact.Y && contact.Y > low.Y && high.X < contact.X &&
                contact.Z > fist.Z + 0.12 && (hit.AtShoulder(shoulder).Transform(upper) - upper).Length > 0.08 &&
                StrikePose.Sample(1, sword) == default))
                throw new InvalidOperationException("The full arm must strike forward and downward before returning to rest.");
        }
    }
}
