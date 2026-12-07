using System.Windows.Media.Media3D;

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
}
