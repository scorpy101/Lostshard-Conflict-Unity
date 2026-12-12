using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Lostshard.Preview;

internal sealed class ConflictSky : FrameworkElement
{
    private BitmapSource? panorama;
    private double bearing;
    private double pitch;

    internal void SetWorld(ConflictWorld world, bool night)
    {
        const int width = 1024;
        const int height = 288;
        var rgb = new byte[width * height * 3];
        var upper = night ? Color.FromRgb(16, 28, 65) : world.Highland ? Color.FromRgb(42, 61, 111) : Color.FromRgb(93, 129, 179);
        var horizon = night ? Color.FromRgb(72, 106, 132) : world.Highland ? Color.FromRgb(163, 177, 199) : Color.FromRgb(250, 205, 146);
        var cloudShadow = night ? Color.FromRgb(39, 59, 93) : world.Highland ? Color.FromRgb(97, 117, 148) : Color.FromRgb(170, 132, 138);
        var cloudRim = night ? Color.FromRgb(91, 115, 154) : world.Highland ? Color.FromRgb(183, 200, 223) : Color.FromRgb(250, 209, 166);
        var light = night || world.Highland ? Color.FromRgb(201, 220, 242) : Color.FromRgb(255, 231, 167);
        var lightX = 0.63 + world.Sample(13, 292) * 0.16;
        var farRidge = night ? Color.FromRgb(55, 76, 111) : world.Highland ? Color.FromRgb(137, 154, 182) : Color.FromRgb(189, 166, 152);
        var nearRidge = night ? Color.FromRgb(48, 71, 98) : world.Highland ? Color.FromRgb(113, 137, 166) : Color.FromRgb(157, 151, 141);
        var skyline = new (double Far, double Near)[width];
        for (var column = 0; column < width; column++)
        {
            var x = (double)column / width;
            var massif = Peaks(x, 13, 974) * 0.68 + Peaks(x, 39, 975) * 0.23 + Peaks(x, 101, 976) * 0.09;
            var foothills = Peaks(x, 17, 981) * 0.68 + Peaks(x, 47, 982) * 0.32;
            skyline[column] = (0.60 - massif * (world.Highland ? 0.25 : 0.15), 0.65 - foothills * 0.16);
        }
        for (var row = 0; row < height; row++)
        {
            var y = (double)row / (height - 1);
            for (var column = 0; column < width; column++)
            {
                var x = (double)column / width;
                var sky = Blend(upper, horizon, Smooth((y - 0.21) / 0.60));
                var distance = Math.Abs(x - lightX);
                distance = Math.Min(distance, 1 - distance) * 3;
                var lightHeight = night || world.Highland ? 0.37 : 0.56;
                var radial = Math.Sqrt(distance * distance + (y - lightHeight) * (y - lightHeight));
                var haze = Math.Pow(1 - Smooth(radial / (world.Highland ? 0.19 : 0.36)), 2);
                sky = Blend(sky, light, haze * (world.Highland ? 0.18 : 0.59));

                var broad = Sample(x, y, 15, 8, 924) * 0.66 + Sample(x, y, 29, 20, 917) * 0.24 +
                    Sample(x, y, 67, 34, 911) * 0.10;
                var band = Math.Sin(Smooth((y - 0.27) / 0.40) * Math.PI);
                var density = Smooth((broad - 0.42) / 0.30) * band;
                var cloud = Blend(cloudShadow, cloudRim, Math.Clamp((broad - 0.25) * 1.22 + haze * 0.5, 0, 1));
                var disc = 1 - Smooth((radial - (world.Highland ? 0.026 : 0.037)) / 0.007);
                var silver = Blend(sky, light, disc * 0.98);
                var scene = Blend(silver, cloud, density * 0.91);
                if (night && y < 0.56 && density < 0.22 && world.Sample(column + 1292, row + 812) > 0.9987)
                    scene = Blend(scene, light, 0.32);
                var ridge = skyline[column];
                scene = Blend(scene, farRidge, Smooth((y - ridge.Far) * 165) * 0.85);
                scene = Blend(scene, nearRidge, Smooth((y - ridge.Near) * 145) * 0.85);
                var pixel = (row * width + column) * 3;
                rgb[pixel] = scene.R;
                rgb[pixel + 1] = scene.G;
                rgb[pixel + 2] = scene.B;
            }
        }
        panorama = BitmapSource.Create(width, height, 96, 96, PixelFormats.Rgb24, null, rgb, width * 3);
        panorama.Freeze();
        InvalidateVisual();

        double Peaks(double x, int count, int salt)
        {
            var side = (int)(x * count);
            return Mix(world.Sample(side + salt, 221), world.Sample((side + 1) % count + salt, 221), x * count - side);
        }

        double Sample(double x, double y, int longitude, int latitude, int salt)
        {
            var a = (int)(x * longitude);
            var b = (int)(y * latitude);
            var u = Smooth(x * longitude - a);
            var v = Smooth(y * latitude - b);
            var next = (a + 1) % longitude;
            var one = Mix(world.Sample(a + salt, b), world.Sample(next + salt, b), u);
            var two = Mix(world.Sample(a + salt, b + 1), world.Sample(next + salt, b + 1), u);
            return Mix(one, two, v);
        }
    }

    internal void Look(double yaw, double tilt)
    {
        if (Math.Abs(yaw - bearing) < 0.0005 && Math.Abs(tilt - pitch) < 0.0005)
            return;
        bearing = yaw;
        pitch = tilt;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawing)
    {
        if (panorama is null || ActualWidth <= 0 || ActualHeight <= 0)
            return;
        var period = ActualWidth * 360 / 76;
        var start = Math.IEEERemainder(bearing / Math.Tau + 0.27, 1) * period;
        if (start > 0)
            start -= period;
        var top = ActualHeight * (-0.45 + Math.Clamp(pitch, -0.28, 0.42) * 0.60);
        var height = ActualHeight * 1.64;
        drawing.PushClip(new RectangleGeometry(new Rect(RenderSize)));
        drawing.DrawImage(panorama, new Rect(start, top, period, height));
        drawing.DrawImage(panorama, new Rect(start + period, top, period, height));
        drawing.Pop();
    }

    private static Color Blend(Color a, Color b, double t) => Color.FromRgb(
        (byte)Mix(a.R, b.R, t), (byte)Mix(a.G, b.G, t), (byte)Mix(a.B, b.B, t));

    private static double Mix(double a, double b, double t) => a + (b - a) * t;

    private static double Smooth(double value)
    {
        var t = Math.Clamp(value, 0, 1);
        return t * t * (3 - 2 * t);
    }
}
