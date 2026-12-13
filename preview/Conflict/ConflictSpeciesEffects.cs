using System.Runtime.CompilerServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed class ConflictSpeciesEffects
{
    private static readonly ConditionalWeakTable<BitmapSource, BitmapSource> ghostTextures = new();
    private static readonly ConditionalWeakTable<BitmapSource, BitmapSource> ghostGlowTextures = new();
    private static readonly ConditionalWeakTable<BitmapSource, BitmapSource> flameTextures = new();
    private static readonly ConditionalWeakTable<BitmapSource, BitmapSource> softFireTextures = new();
    private readonly AdventurerSpecies species;
    private readonly bool compact;
    private readonly List<(ScaleTransform3D Scale, TranslateTransform3D Offset)> particles = [];
    internal Model3DGroup Model { get; } = new();

    internal ConflictSpeciesEffects(AdventurerSpecies species, bool compact = false)
    {
        this.species = species;
        this.compact = compact;
        var flame = species == AdventurerSpecies.FlameSkull;
        var count = flame ? (compact ? 8 : 15) : species == AdventurerSpecies.Ghost ? (compact ? 3 : 5) : 0;
        for (var i = 0; i < count; i++)
        {
            var scale = new ScaleTransform3D();
            var offset = new TranslateTransform3D();
            var points = new Shapes(9);
            var color = flame
                ? i % 3 == 0 ? "#ECCB6E" : i % 3 == 1 ? "#BD4818" : "#EB8B3D"
                : i % 2 == 0 ? "#A563C0E8" : "#7B86D0E9";
            points.Ellipsoid(0, 0, 0, 0.70, 1.15, 0.65, color, 8);
            Model.Children.Add(new Model3DGroup
            {
                Transform = new Transform3DGroup { Children = { scale, offset } },
                Children = { points.Build(emissive: true) }
            });
            particles.Add((scale, offset));
        }
    }

    internal void Update(double time, double gait)
    {
        for (var i = 0; i < particles.Count; i++)
        {
            var (scale, move) = particles[i];
            if (species == AdventurerSpecies.FlameSkull)
            {
                var age = time * (0.76 + i % 5 * 0.055) + i * 0.618;
                age -= Math.Floor(age);
                var phase = i * 2.40 + time * 1.9;
                var radius = compact ? 0.13 + 0.20 * age : 0.21 + 0.35 * age;
                move.OffsetX = Math.Sin(phase) * radius + Math.Sin(time * 4.2 + age) * age * 0.12;
                move.OffsetY = compact ? 1.72 + age * (0.51 + i % 3 * 0.08) : 1.88 + age * (0.83 + i % 4 * 0.12);
                move.OffsetZ = Math.Cos(phase) * radius - age * (0.17 + gait * 0.53);
                var size = ((compact ? 0.017 : 0.033) + i % 4 * 0.009) * Math.Sin(age * Math.PI);
                scale.ScaleX = scale.ScaleZ = Math.Max(0.001, size * (1 - age * 0.45));
                scale.ScaleY = Math.Max(0.001, size * (1.35 + age * 1.55));
            }
            else
            {
                var phase = time * 1.81 + i * 2.40;
                var radius = 0.59 + Math.Sin(time * 2.7 + i) * 0.11;
                move.OffsetX = Math.Cos(phase) * radius;
                move.OffsetY = 0.7 + (i % 3) * 0.42 + Math.Sin(time * 2 + i) * 0.16;
                move.OffsetZ = Math.Sin(phase) * radius * 0.64;
                scale.ScaleX = scale.ScaleZ = 0.043 + Math.Sin(phase) * 0.015;
                scale.ScaleY = scale.ScaleX * 1.65;
            }
        }
    }

    internal static Model3DGroup FinishModel(Model3DGroup source, AdventurerSpecies species)
    {
        var ghost = new Model3DGroup { Transform = source.Transform };
        foreach (var part in source.Children)
        {
            if (part is GeometryModel3D mesh && mesh.Material is MaterialGroup group &&
                group.Children.OfType<DiffuseMaterial>().FirstOrDefault()?.Brush is ImageBrush brush &&
                brush.ImageSource is BitmapSource image)
            {
                Material material = species switch
                {
                    AdventurerSpecies.Ghost => new MaterialGroup
                    {
                        Children =
                        {
                            new DiffuseMaterial(new ImageBrush(ghostTextures.GetValue(image, MakeTranslucent))),
                            new EmissiveMaterial(new ImageBrush(ghostGlowTextures.GetValue(image, MakeGhostGlow))),
                            new SpecularMaterial(new SolidColorBrush(Color.FromArgb(50, 179, 234, 255)), 26)
                        }
                    },
                    AdventurerSpecies.FlameSkull => new MaterialGroup
                    {
                        Children =
                        {
                            new DiffuseMaterial(new ImageBrush(softFireTextures.GetValue(image, MakeFireTranslucent))),
                            new EmissiveMaterial(new ImageBrush(flameTextures.GetValue(image, MakeEmissive)))
                        }
                    },
                    _ => mesh.Material
                };
                ghost.Children.Add(new GeometryModel3D(mesh.Geometry, material));
            }
            else
                ghost.Children.Add(part);
        }
        ghost.Freeze();
        return ghost;
    }

    private static BitmapSource MakeEmissive(BitmapSource image)
    {
        var converted = new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
        var stride = image.PixelWidth * 4;
        var pixels = new byte[stride * image.PixelHeight];
        converted.CopyPixels(pixels, stride, 0);
        for (var i = 0; i < pixels.Length; i += 4)
        {
            var warmth = Math.Clamp((pixels[i + 2] - pixels[i] - 76) / 75.0, 0, 1);
            var intensity = Math.Clamp((pixels[i + 2] - 142) / 88.0, 0, 1);
            pixels[i + 3] = (byte)(pixels[i + 3] * warmth * intensity * 0.40);
        }
        var glowing = BitmapSource.Create(image.PixelWidth, image.PixelHeight, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
        glowing.Freeze();
        return glowing;
    }

    private static BitmapSource MakeFireTranslucent(BitmapSource image)
    {
        var converted = new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
        var stride = image.PixelWidth * 4;
        var pixels = new byte[stride * image.PixelHeight];
        converted.CopyPixels(pixels, stride, 0);
        for (var i = 0; i < pixels.Length; i += 4)
        {
            var blue = pixels[i];
            var green = pixels[i + 1];
            var red = pixels[i + 2];
            var warmFire = red > 135 && green > 42 && red > blue * 1.42 && green > blue * 1.12 && green < red * 1.16;
            if (warmFire)
            {
                var core = Math.Clamp((green - 100) / 150.0, 0, 1);
                pixels[i + 3] = (byte)(pixels[i + 3] * (0.42 - core * 0.17));
            }
        }
        var fire = BitmapSource.Create(image.PixelWidth, image.PixelHeight, 96, 96,
            PixelFormats.Bgra32, null, pixels, stride);
        fire.Freeze();
        return fire;
    }

    private static BitmapSource MakeTranslucent(BitmapSource image)
    {
        var converted = new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
        var stride = image.PixelWidth * 4;
        var pixels = new byte[stride * image.PixelHeight];
        converted.CopyPixels(pixels, stride, 0);
        for (var i = 0; i < pixels.Length; i += 4)
        {
            var darkMark = GhostFaceMask(pixels, i);
            pixels[i + 3] = (byte)(pixels[i + 3] * (0.34 + darkMark * 0.60));
            var glow = 1 - darkMark;
            pixels[i] = (byte)Math.Min(255, pixels[i] + 32 * glow);
            pixels[i + 1] = (byte)Math.Min(255, pixels[i + 1] + 36 * glow);
            pixels[i + 2] = (byte)Math.Min(255, pixels[i + 2] + 27 * glow);
        }
        var tint = BitmapSource.Create(image.PixelWidth, image.PixelHeight, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
        tint.Freeze();
        return tint;
    }

    private static BitmapSource MakeGhostGlow(BitmapSource image)
    {
        var converted = new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
        var stride = image.PixelWidth * 4;
        var pixels = new byte[stride * image.PixelHeight];
        converted.CopyPixels(pixels, stride, 0);
        for (var i = 0; i < pixels.Length; i += 4)
        {
            var glow = 1 - GhostFaceMask(pixels, i);
            var highlights = Math.Clamp((pixels[i + 1] - 85) / 140.0, 0, 1);
            pixels[i] = 249;
            pixels[i + 1] = 208;
            pixels[i + 2] = 150;
            pixels[i + 3] = (byte)(pixels[i + 3] * glow * (0.035 + highlights * 0.10));
        }
        var halo = BitmapSource.Create(image.PixelWidth, image.PixelHeight, 96, 96,
            PixelFormats.Bgra32, null, pixels, stride);
        halo.Freeze();
        return halo;
    }

    private static double GhostFaceMask(byte[] pixels, int offset) =>
        Math.Clamp((142 - (pixels[offset] + pixels[offset + 1] + pixels[offset + 2]) / 3.0) / 87, 0, 1);
}
