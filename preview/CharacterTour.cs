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
            position = GroundPoint(TownBanks.Order.X + 0.8, TownBanks.Order.DoorZ + 4.7);
            yaw = Math.PI;
            pitch = -0.04;
            Dress(0, 7, 5);
        }
        if (frame < 30)
        {
            if (frame < 17)
                Walk();
            ViewPlayer();
            var eye = position + new Vector3D(2.2, 1.35, 2.8 - frame * 0.022);
            var target = position + new Vector3D(-0.90, 0.98, -1.62);
            SetCamera(eye, target - eye, 68);
        }
        else if (frame < 53)
        {
            if (frame == 30)
            {
                Dress(3, 6, 5);
                position = GroundPoint(TownBanks.Order.X - 0.85, TownBanks.Order.DoorZ + 1.25);
                yaw = Math.PI;
                grounded = true;
                verticalSpeed = 0;
            }
            Walk();
            ViewPlayer();
            var eye = position + new Vector3D(1.2, 1.52, 2.6);
            SetCamera(eye, position + new Vector3D(0.55, 1.32, -1.05) - eye, 66);
        }
        else
        {
            if (frame == 53)
            {
                Dress(2, 5, 3);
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

        void Dress(int species, int shirtDye, int lowerDye)
        {
            wardrobe.Species.Selected = species;
            wardrobe.Shirt.Selected = 2;
            wardrobe.Shirt.Dye = shirtDye;
            wardrobe.Pants.Dye = lowerDye;
            wardrobe.Shoes.Dye = 1;
            wardrobe.Scarf.Selected = species == 2 ? 3 : 1;
            wardrobe.Scarf.Dye = 7;
            playerRig = Character(wardrobe);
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
