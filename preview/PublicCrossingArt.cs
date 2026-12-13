using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly ModelVisual3D publicCrossingVisual = new();
    private readonly Lazy<CrossingArt> orderCrossing = new(() => new CrossingArt(PublicCrossing.Order));
    private readonly Lazy<CrossingArt> chaosCrossing = new(() => new CrossingArt(PublicCrossing.Chaos));

    private void DrawPublicCrossing()
    {
        var crossing = NearChaosInterior ? PublicCrossing.Chaos : PublicCrossing.Order;
        if (!playing || !networked ||
            !WorldSites.Within((float)position.X, (float)position.Z, crossing.Arch.X, crossing.Arch.Z, 42))
        {
            publicCrossingVisual.Children.Clear();
            return;
        }
        var portal = (crossing.Underground ? chaosCrossing : orderCrossing).Value;
        if (!publicCrossingVisual.Children.Contains(portal.Visual))
        {
            publicCrossingVisual.Children.Clear();
            publicCrossingVisual.Children.Add(portal.Visual);
        }
        portal.Animate(animationTime);
    }

    private sealed class CrossingArt
    {
        private readonly ConflictPortalArt veil;
        internal ModelVisual3D Visual { get; }

        internal CrossingArt(CrossingEnd crossing)
        {
            var site = crossing.Arch;
            var center = new Point3D(site.X, site.Y + 1.46, site.Z);
            veil = new ConflictPortalArt(center, crossing.Underground ? Color.FromRgb(170, 110, 218) : Color.FromRgb(122, 176, 225));
            veil.Visual.Transform = new Transform3DGroup
            {
                Children =
                {
                    new ScaleTransform3D(0.72, 0.76, 1, center.X, center.Y, center.Z),
                    new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), 90), center)
                }
            };
            Visual = new ModelVisual3D { Content = Arch(crossing) };
            Visual.Children.Add(veil.Visual);
        }

        internal void Animate(double time) => veil.Animate(time);

        private static Model3D Arch(CrossingEnd crossing)
        {
            var site = crossing.Arch;
            const double depth = CrossingEnd.HalfDepth, spring = CrossingEnd.Spring;
            const double inner = CrossingEnd.InnerRadius, outer = CrossingEnd.OuterRadius;
            var colors = crossing.Underground
                ? new[] { "#675764", "#786272", "#8B7281" }
                : new[] { "#A89F8D", "#B5AA94", "#C3B69E" };
            var blocks = new Blocks();
            var ring = new Shapes(shareVertices: false);
            foreach (var side in new[] { -1, 1 })
            {
                var baseZ = site.Z + (side < 0 ? -outer : inner);
                for (var layer = 0; layer < 6; layer++)
                {
                    var pitch = (spring + 0.75) / 6;
                    blocks.Box(site.X - depth, site.Y - 0.75 + pitch * layer, baseZ,
                        depth * 2, pitch - 0.012, outer - inner, colors[(layer + side + colors.Length) % colors.Length]);
                }
            }
            const int segments = 14;
            for (var segment = 0; segment < segments; segment++)
            {
                var a = segment * Math.PI / segments + 0.006;
                var b = (segment + 1) * Math.PI / segments - 0.006;
                var tint = colors[(segment * 7) % colors.Length];
                ring.Quad(Point(a, outer, depth), Point(a, inner, depth), Point(b, inner, depth), Point(b, outer, depth), tint);
                ring.Quad(Point(b, outer, -depth), Point(b, inner, -depth), Point(a, inner, -depth), Point(a, outer, -depth), tint);
                ring.Quad(Point(b, inner, depth), Point(a, inner, depth), Point(a, inner, -depth), Point(b, inner, -depth), tint);
                ring.Quad(Point(a, outer, depth), Point(b, outer, depth), Point(b, outer, -depth), Point(a, outer, -depth), tint);
            }
            var model = new Model3DGroup
            {
                Children =
                {
                    blocks.Build(ArchitectureMaterials.Stone, tileBySize: true),
                    ring.Build(surfaceMaterial: ArchitectureMaterials.Stone,
                        project: point => new Point(point.Z + point.X * 0.6, -point.Y))
                }
            };
            model.Freeze();
            return model;

            Point3D Point(double a, double r, double offset) =>
                new(site.X + offset, site.Y + spring + Math.Sin(a) * r, site.Z + Math.Cos(a) * r);
        }
    }
}
