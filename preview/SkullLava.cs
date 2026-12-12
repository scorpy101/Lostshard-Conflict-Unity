using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly ModelVisual3D skullLavaVisual = new();
    private readonly TranslateTransform lavaScroll = new();
    private Model3DGroup? skullLava;
    private readonly PointLight eyeGlow = new(Color.FromRgb(125, 56, 23),
        new Point3D(ChaosRelics.SkullX, ChaosRelics.SkullBase + 4.67, ChaosRelics.SkullZ + 4.72))
    {
        Range = 5.2, ConstantAttenuation = 0.97, QuadraticAttenuation = 0.30
    };
    private static readonly Lazy<MeshGeometry3D> lavaSurface = new(MakeLavaSurface);

    private void PresentSkullLava(double time)
    {
        var dx = position.X - ChaosRelics.SkullX;
        var dz = position.Z - ChaosRelics.SkullZ;
        if (renderingUnderworld || dx * dx + dz * dz > 72 * 72)
        {
            skullLavaVisual.Content = null;
            return;
        }
        var lava = skullLava ??= MakeSkullLava();
        if (!ReferenceEquals(skullLavaVisual.Content, lava))
            skullLavaVisual.Content = lava;
        lavaScroll.Y = (time * 0.64) % 1;
        if (dx * dx + dz * dz < 24 * 24)
        {
            if (lava.Children.Count == 1)
                lava.Children.Add(eyeGlow);
            var pulse = 1 + Math.Sin(time * 11) * 0.075 + Math.Sin(time * 6.4) * 0.06;
            eyeGlow.Color = Color.FromRgb((byte)(125 * pulse), (byte)(56 * pulse), 23);
        }
        else if (lava.Children.Count == 2)
            lava.Children.Remove(eyeGlow);
    }

    private Model3DGroup MakeSkullLava()
    {
        var glow = LavaTexture.Value;
        var brush = new ImageBrush(glow)
        {
            TileMode = TileMode.Tile,
            ViewportUnits = BrushMappingMode.Absolute,
            Viewport = new Rect(0, 0, 1, 1),
            Transform = lavaScroll
        };
        var emissions = new ImageBrush(glow)
        {
            TileMode = TileMode.Tile,
            ViewportUnits = BrushMappingMode.Absolute,
            Viewport = brush.Viewport,
            Transform = lavaScroll,
            Opacity = 0.22
        };
        var material = new MaterialGroup
        {
            Children = { new DiffuseMaterial(brush), new EmissiveMaterial(emissions) }
        };
        return new Model3DGroup
        {
            Children = { new GeometryModel3D(lavaSurface.Value, material) { BackMaterial = material } }
        };
    }

    private static MeshGeometry3D MakeLavaSurface()
    {
        const int segments = 100;
        const int columns = 14;
        var mesh = new MeshGeometry3D();
        foreach (var side in new[] { -1, 1 })
        {
            var first = mesh.Positions.Count;
            for (var row = 0; row <= segments; row++)
            {
                var along = row / (double)segments;
                for (var col = 0; col <= columns; col++)
                {
                    var across = col / (double)columns;
                    mesh.Positions.Add(FlowPoint(side, along, across));
                    mesh.TextureCoordinates.Add(new Point(across, along * 2.8));
                    if (row == 0 || col == 0)
                        continue;
                    var d = first + row * (columns + 1) + col;
                    var c = d - 1;
                    var b = d - columns - 1;
                    var a = b - 1;
                    if (side < 0)
                        (b, c) = (c, b);
                    Triangle(a, b, d);
                    Triangle(a, d, c);
                }
            }
        }
        mesh.Freeze();
        return mesh;

        void Triangle(int a, int b, int c)
        {
            mesh.TriangleIndices.Add(a);
            mesh.TriangleIndices.Add(b);
            mesh.TriangleIndices.Add(c);
        }
    }

    private static Point3D FlowPoint(int side, double along, double across)
    {
        var fan = Ease((along - 0.50) / 0.50);
        var spread = 0.85 + 1.80 * fan;
        var localX = side * (2.30 + 1.53 * fan + (across - 0.5) * spread);
        var x = ChaosRelics.SkullX + localX;
        var height = 5.09 - 4.90 * Ease(along / 0.73);
        var front = 0.0;
        // Average nearby samples to remove the hard stair steps in the waterfall.
        for (var offset = -1; offset <= 1; offset++)
        {
            var row = (int)(height / ChaosRelics.SkullCell) + offset;
            var column = (int)Math.Round(localX / ChaosRelics.SkullCell);
            var face = ChaosRelics.SkullHalfDepth;
            while (face > 0 && ChaosRelics.SkullMaterial(column, row, face) == SkullStone.Air)
                face--;
            front += (face + 1.24) * ChaosRelics.SkullCell / 3;
        }
        var lowerLip = 3.72 + 1.76 * Ease((along - 0.015) / 0.21);
        var span = Math.Clamp((along - 0.65) / 0.35, 0, 1);
        var bulge = Math.Sin(Math.PI * across) * 0.11;
        var z = ChaosRelics.SkullZ + Math.Max(lowerLip, front) + 3.12 * span + bulge;
        var y = Math.Max(ChaosRelics.SkullBase + height, GroundAt(x, z) + 0.065);
        return new Point3D(x, y, z);

        static double Ease(double t)
        {
            t = Math.Clamp(t, 0, 1);
            return t * t * (3 - 2 * t);
        }
    }

    private static readonly Lazy<BitmapSource> LavaTexture = new(() =>
    {
        const int width = 96;
        const int height = 192;
        var bytes = new byte[width * height * 4];
        for (var row = 0; row < height; row++)
        for (var column = 0; column < width; column++)
        {
            var u = column / (width - 1.0);
            var v = row * Math.Tau / height;
            var wave = Math.Sin(u * 24 + Math.Sin(v * 2 + u * 7) * 1.16);
            var flecks = Math.Sin(u * 83 + v * 3) * Math.Sin(v * 5 - u * 21);
            var bank = Math.Clamp(Math.Min(u, 1 - u) * 8, 0, 1);
            var seam = Math.Pow(Math.Max(0, wave * 0.66 + flecks * 0.34), 2);
            var heat = bank * Math.Clamp(0.36 + seam * 0.47 + flecks * 0.08, 0, 1);
            var pixel = (row * width + column) * 4;
            bytes[pixel] = (byte)(19 + heat * 58);
            bytes[pixel + 1] = (byte)(36 + heat * 192);
            bytes[pixel + 2] = (byte)(154 + heat * 101);
            bytes[pixel + 3] = 255;
        }
        var texture = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, bytes, width * 4);
        texture.Freeze();
        return texture;
    });
}
