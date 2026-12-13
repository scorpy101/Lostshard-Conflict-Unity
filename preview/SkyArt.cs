using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly ModelVisual3D skyClouds = new();
    private readonly ModelVisual3D moon = new();
    private readonly TranslateTransform3D moonMotion = new();
    private Model3D? moonDisc;
    private readonly AmbientLight worldFill = new(Color.FromRgb(111, 125, 151));
    private readonly DirectionalLight sunlight = new(Color.FromRgb(255, 216, 171), new Vector3D(-2, -2.6, -2));
    private bool underworldLighting;
    private byte skyPhase = Daylight.Noon;
    private double renderedDaylight = -1;
    private double renderedAshLight = -1;
    private readonly TranslateTransform3D cloudMotion = new();
    private readonly ModelVisual3D nearbyLamp = new();
    private readonly ModelVisual3D adventurerLamp = new();
    private readonly PointLight skullGlow = new(Colors.Black, new Point3D())
    {
        Range = 3.2, ConstantAttenuation = 0.88, QuadraticAttenuation = 0.42
    };
    private readonly CloudLayers clouds = new();
    private static readonly (double X, double Y, double Z)[] caveLanterns = MakeCaveLanterns();
    private readonly PointLight townGlow = new(Color.FromRgb(159, 91, 55), new Point3D())
    {
        Range = 8.5, ConstantAttenuation = 0.72, LinearAttenuation = 0.27
    };
    private readonly PointLight willowbankGlow = new(Color.FromRgb(218, 129, 62), WillowbankLantern)
    {
        Range = 6.2, ConstantAttenuation = 0.95, QuadraticAttenuation = 0.25
    };
    private long nextLightUpdate;
    private double nextCloudUpdate;

    private static LinearGradientBrush SkyBackground(double brightness = 1, double ash = 0)
    {
        var zenith = Blend(Color.FromRgb(122, 153, 207), Color.FromRgb(112, 127, 176), ash);
        var horizon = Blend(Color.FromRgb(241, 206, 179), Color.FromRgb(193, 173, 186), ash);
        var sky = new LinearGradientBrush(
            Blend(Color.FromRgb(12, 18, 44), zenith, brightness),
            Blend(Color.FromRgb(46, 53, 89), horizon, brightness),
            new Point(0, 0), new Point(0, 0.95));
        sky.Freeze();
        return sky;
    }

    private static Color Blend(Color a, Color b, double t) => Color.FromRgb(
        (byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));

    private void AddSky()
    {
        skyClouds.Content = clouds.Day;
        skyClouds.Transform = cloudMotion;
        moon.Transform = moonMotion;
        viewport.Children.Add(moon);
        viewport.Children.Add(skyClouds);
        viewport.Children.Add(nearbyLamp);
        viewport.Children.Add(adventurerLamp);
    }

    private void AnimateClouds(double time)
    {
        if (time < nextCloudUpdate && time > 0)
            return;
        nextCloudUpdate = time + 0.13;
        cloudMotion.OffsetX = 13 * Math.Sin(time / 38);
        cloudMotion.OffsetZ = 8 * Math.Sin(time / 69);
    }

    private static (double X, double Y, double Z)[] MakeCaveLanterns()
    {
        var smith = ChaosHall.Smith;
        var market = ChaosHall.MagicShop;
        return
        [
            (smith.X, smith.Y + 1.65, smith.Z + 0.82),
            (market.X, market.Y + 1.65, market.Z + 0.82)
        ];
    }

    private void SetUnderworldLighting(bool underground)
    {
        var brightness = Daylight.Brightness(playing ? skyPhase : Daylight.Noon);
        var ash = playing ? Math.Round(ChaosHighlands.AshCover(position.X, position.Z) * 12) / 12 : 0;
        if (underground == underworldLighting && (underground || renderedDaylight == brightness && renderedAshLight == ash))
            return;
        underworldLighting = underground;
        renderedDaylight = brightness;
        renderedAshLight = ash;
        worldFill.Color = underground ? Color.FromRgb(156, 129, 148) :
            Blend(Color.FromRgb(86, 95, 131), Blend(Color.FromRgb(111, 125, 151), Color.FromRgb(102, 113, 150), ash), brightness);
        sunlight.Color = underground ? Color.FromRgb(35, 24, 39) :
            Blend(Color.FromRgb(30, 36, 63), Blend(Color.FromRgb(255, 216, 171), Color.FromRgb(228, 197, 191), ash), brightness);
        townGlow.Range = underground ? 12.5 : 8.5;
        townGlow.LinearAttenuation = underground ? 0.19 : 0.27;
        root.Background = underground ? Brush("#191321") : SkyBackground(brightness, ash);
        skyClouds.Content = underground ? null : brightness < 0.32 ? clouds.Night : clouds.Day;
        moon.Content = !underground && brightness < 0.22 ? moonDisc ??= MakeMoon() : null;
    }

    private void UpdateTownLighting()
    {
        var now = Environment.TickCount64;
        if (now < nextLightUpdate)
            return;
        nextLightUpdate = now + 125;
        var fireVisible = playing && species == AdventurerSpecies.FlameSkull && !swimming;
        if (fireVisible)
        {
            var height = crouching ? PlayerPose.CrouchingAvatarScale : PlayerPose.AvatarScale;
            skullGlow.Position = position + new Vector3D(0, height * 1.8, 0);
            var flicker = Math.Sin(animationTime * 13) * 0.08 + Math.Sin(animationTime * 21) * 0.035;
            skullGlow.Color = Color.FromRgb((byte)(85 * (1 + flicker)), (byte)(45 * (1 + flicker)), 13);
        }
        adventurerLamp.Content = fireVisible ? skullGlow : null;
        var underground = NearChaosInterior;
        SetUnderworldLighting(underground);
        var nearest = default(Point3D);
        var limit = 11.0 * 11.0;
        if (position.Y < 0)
        {
            foreach (var (x, y, z) in caveLanterns)
                Pick(new Point3D(x, y, z));
            if (position.Y < ChaosCavern.Ceiling)
                foreach (var (x, z) in underworldLanterns)
                    Pick(new Point3D(x, ChaosCavern.Floor + 2.5, z));
        }
        else
        {
            Pick(WillowbankLantern);
            var x = ChaosRelics.SkullX;
            var z = ChaosRelics.SkullZ;
            Pick(new Point3D(x, GroundAt(x, z) + 1.3, z + 4.47));
            var bank = position.Z >= 0 ? TownBanks.Order : TownBanks.Chaos;
            if (bank.Covers(position.X, position.Z, 1.5))
                Pick(new Point3D(bank.X, bank.Floor + 2.9, bank.Z + 0.6));
        }

        foreach (var stair in new[] { ChaosStairs.Skull, ChaosStairs.Back })
            if (stair.Contains(position.X, position.Z, 0.65))
            {
                var along = Math.Clamp(stair.Along(position.X, position.Z), stair.Start, stair.Exit);
                var floor = stair.HeightAt(along);
                if (Math.Abs(position.Y - floor) < 1.5)
                {
                    var (x, z) = stair.Point(along + 1.5, stair.Left + 0.15);
                    Pick(new Point3D(x, floor + 1.85, z));
                }
            }

        foreach (var fire in campfireCenters)
            Pick(fire + new Vector3D(0, 0.50, 0));
        if (nearest == default)
        {
            nearbyLamp.Content = null;
            return;
        }
        if (nearest == WillowbankLantern)
        {
            var light = 1 - 0.52 * Daylight.Brightness(skyPhase);
            willowbankGlow.Color = Blend(Colors.Black, Color.FromRgb(218, 129, 62), light);
            nearbyLamp.Content = willowbankGlow;
            return;
        }
        if (townGlow.Position != nearest)
            townGlow.Position = nearest;
        nearbyLamp.Content = townGlow;

        void Pick(Point3D light)
        {
            var distance = (light - position).LengthSquared;
            if (distance < limit)
            {
                limit = distance;
                nearest = light;
            }
        }
    }
}
