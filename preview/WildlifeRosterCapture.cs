using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private Point3D fieldhenInitial;
    private bool fieldhenFled;
    private bool cragwolfAttacked;

    private void CaptureWildlifeRosterFrame(int frame)
    {
        if (frame < 6)
        {
            View(frame * 0.125);
            return;
        }
        if (frame == 6)
        {
            networked = true;
            StartPlay(interactive: false);
            EnterNetwork(ReadFromCapture(BuildAction.Read, default));
            starterGuideEnabled = false;
            position = new Point3D(-4.5, GroundAt(-4.5, 6.5), 6.5);
            yaw = 0;
            pitch = -0.33;
        }
        if (frame == 40)
        {
            localPlayerId = Guid.NewGuid();
            position = new Point3D(-26, GroundAt(-26, -11.7), -11.7);
            yaw = Math.PI;
            pitch = -0.35;
        }

        if (frame > 6)
            Thread.Sleep(65);
        var view = ExchangeCaptureAction();
        var kind = frame < 40 ? CreatureKind.Fieldhen : CreatureKind.Cragwolf;
        var creature = view.Creatures.FirstOrDefault(mob => mob.Kind == kind);
        if (creature.Kind != kind)
            throw new InvalidOperationException($"The server did not spawn the expected {kind}.");

        if (frame < 40)
        {
            var point = new Point3D(creature.X, creature.Y, creature.Z);
            if (frame == 6)
                fieldhenInitial = point;
            fieldhenFled |= (point - fieldhenInitial).Length >= 0.45;
            if (view.Combat.Health < 100 || creature.Mode is CreatureMode.Windup or CreatureMode.Strike)
                throw new InvalidOperationException("The passive encounter became hostile.");
            if (frame == 39 && !fieldhenFled)
                throw new InvalidOperationException("The fieldhen did not move away.");
        }
        else
        {
            cragwolfAttacked |= creature.Mode is CreatureMode.Windup or CreatureMode.Strike;
            if (frame == 79 && !cragwolfAttacked)
                throw new InvalidOperationException("The cragwolf never initiated an attack.");
        }

        CaptureAim(creature);
        SetWildlife(view.Creatures);
        animationTime += 0.125;
        AnimateWildlife(0.125);
        DrawSparring(0.125);
        ViewPlayer();
    }
}
