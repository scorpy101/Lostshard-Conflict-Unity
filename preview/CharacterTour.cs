using System.Windows;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureCharacterTourFrame(int frame)
    {
        if (frame == 0)
        {
            StartPlay(false);
            thirdPerson = true;
            position = GroundPoint(TownBanks.Order.X + 0.8, TownBanks.Order.DoorZ + 1.95);
            yaw = Math.PI;
            pitch = -0.04;
            Dress((AdventurerSpecies)0);
        }
        if (frame < 30)
        {
            if (frame < 17)
                Walk();
            ViewPlayer();
            var eye = position + new Vector3D(-3.5 + frame * 0.026, 1.42, 0.68);
            var target = position + new Vector3D(-1.35, 0.94, -0.55);
            SetCamera(eye, target - eye, 68);
        }
        else if (frame < 53)
        {
            if (frame == 30)
            {
                Dress((AdventurerSpecies)3);
                position = GroundPoint(TownBanks.Order.X - 0.85, TownBanks.Order.DoorZ + 1.25);
                yaw = Math.PI;
                grounded = true;
                verticalSpeed = 0;
            }
            Walk();
            ViewPlayer();
            var eye = new Point3D(TownBanks.Order.X - 1.75, position.Y + 1.40, TownBanks.Order.DoorZ - 0.50);
            SetCamera(eye, new Point3D(TownBanks.Order.X + 0.36, position.Y + 1.35, TownBanks.Order.Z) - eye, 68);
        }
        else
        {
            if (frame == 53)
            {
                Dress((AdventurerSpecies)2);
                position = GroundPoint(-14.4, -6.3);
                yaw = -Math.PI / 2;
                grounded = true;
                verticalSpeed = 0;
                creatureLoot = false;
                SetWildlife(
                [
                    Creature(1, CreatureKind.Briarback, -16.7f, -5.4f),
                    Creature(2, CreatureKind.Fieldhen, -16.8f, -7.9f),
                    Creature(3, CreatureKind.MeadowHare, -15.7f, -4.6f)
                ]);
            }
            AnimateWildlife(0.125);
            ViewPlayer();
            var eye = position + new Vector3D(2.0 - (frame - 53) * 0.062, 1.70, 3.35);
            SetCamera(eye, position + new Vector3D(-1.25, 0.86, -0.78) - eye, 65);
        }
        animationTime += 0.125;
        AnimateClouds(animationTime);
        hotbar.Visibility = aimMarker.Visibility = Visibility.Collapsed;

        void Dress(AdventurerSpecies look)
        {
            species = look;
            playerRig = Character(species);
        }

        void Walk()
        {
            for (var i = 0; i < 8; i++)
                Step(1, 0, 1.35, 0.0125);
        }

        static CreaturePose Creature(byte id, CreatureKind kind, float x, float z) =>
            new(id, kind, CreatureMode.Idle, HuntRules.MaxHealth(kind), x, (float)GroundAt(x, z), z, MathF.PI / 3);
    }
}
