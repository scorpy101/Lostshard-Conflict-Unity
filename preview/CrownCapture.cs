using System.Windows;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureCrownFrame(int frame)
    {
        if (frame == 0)
        {
            StartPlay(false);
            VerifyOrderCrown();
            yaw = 0;
            pitch = 0;
            var tip = new Point3D(0, 0.88, 0);
            foreach (var blade in new[] { sword, woodenSword })
            {
                var raised = FirstPersonGrip(blade, 0, MeleeSwingDuration * 0.81).Transform(tip);
                var partway = FirstPersonGrip(blade, 0, MeleeSwingDuration * 0.60).Transform(tip);
                var low = FirstPersonGrip(blade, 0, MeleeSwingDuration * 0.36).Transform(tip);
                if (raised.Y <= partway.Y || partway.Y <= low.Y || raised.Y - low.Y < 0.47)
                    throw new InvalidOperationException("The sword did not sweep downward from wind-up to follow-through.");
            }
        }
        var centerX = OrderSpiralWalk.CenterX;
        var centerZ = OrderSpiralWalk.CenterZ;
        var crown = OrderSpiralWalk.GardenFloor;
        if (frame >= 65)
        {
            var (x, z) = OrderSpiralWalk.Point(OrderSpiralWalk.Start(true), 8.35);
            position = new Point3D(x, OrderSpiralWalk.Ground, z);
            yaw = Math.PI;
            pitch = 0.12;
            thirdPerson = false;
            DrawScene();
            var phase = (frame - 65) / 14.0;
            sparringWeapon.Content = sword;
            sparringWeapon.Transform = FirstPersonGrip(sword, 0, MeleeSwingDuration * (1 - phase), worldGrip);
        }
        else if (frame < 10)
        {
            var angle = OrderSpiralWalk.Start(true) - 0.52 + frame * 0.090;
            var (x, z) = OrderSpiralWalk.Point(angle, 4.50);
            position = new Point3D(x, OrderSpiralWalk.Ground, z);
            DrawScene();
            var eye = position + new Vector3D(0, 0.85, 0);
            var underside = new Point3D(centerX, OrderSpiralWalk.Ground + 5.0, centerZ);
            SetCamera(eye, underside - eye, 66);
        }
        else if (frame < 18)
        {
            var sign = orderSigns.Single(site => site.Name == "UPPER GARDEN");
            var ground = GroundAt(sign.X, sign.Z);
            position = new Point3D(sign.X, ground, sign.Z + 1.9);
            var angle = (frame - 10) * 0.33;
            var eye = new Point3D(sign.X + Math.Sin(angle) * 2.25, ground + 1.62, sign.Z + Math.Cos(angle) * 2.25);
            var focus = new Point3D(sign.X, ground + 1.44, sign.Z);
            DrawScene();
            SetCamera(eye, focus - eye, 62);
        }
        else if (frame < 45)
        {
            var dark = frame >= 32;
            var start = dark ? 32 : 18;
            var progress = 0.12 + (frame - start) / 13.0 * 0.85;
            var phase = Math.Tau * OrderSpiralWalk.Turns * progress;
            var angle = OrderSpiralWalk.Start(dark) + phase;
            var (x, z) = OrderSpiralWalk.Point(angle, OrderSpiralWalk.MiddleRadius);
            var tread = (int)(progress * OrderSpiralWalk.Segments);
            position = new Point3D(x, OrderSpiralWalk.Top(tread), z);
            yaw = -angle - 0.32;
            pitch = 0.09;
            DrawScene();
            if (frame is >= 22 and < 29 or >= 35 and < 42)
            {
                var (orbitX, orbitZ) = OrderSpiralWalk.Point(angle - 0.55, 5.45);
                var eye = new Point3D(orbitX, position.Y + 0.60, orbitZ);
                var focus = new Point3D(x, position.Y + 0.05, z);
                SetCamera(eye, focus - eye, 66);
            }
        }
        else
        {
            var angle = OrderSpiralWalk.EntryAngle + (frame - 45) * 0.137;
            var (x, z) = OrderSpiralWalk.Point(angle, OrderSpiralWalk.GardenPathRadius);
            position = new Point3D(x, crown, z);
            yaw = -angle - 0.14;
            pitch = -0.06;
            thirdPerson = frame >= 59;
            gait = 0.96;
            stridePhase += 2.1;
            DrawScene();
        }

        void DrawScene()
        {
            animationTime += 0.125;
            AnimateClouds(animationTime);
            ViewPlayer();
            hotbar.Visibility = aimMarker.Visibility = Visibility.Collapsed;
        }
    }
}
