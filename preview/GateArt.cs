using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static readonly Lazy<Model3DGroup> gateArt = new(BuildGateArt);
    private readonly ModelVisual3D gateVisual = new();
    private readonly AxisAngleRotation3D gateFacing = new(new Vector3D(0, 1, 0), 0);
    private readonly TranslateTransform3D gateOffset = new();
    private readonly TextBlock gateHint = new()
    {
        Text = "E  ·  Enter Gate",
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(0, 72, 0, 0),
        Padding = new Thickness(10, 4, 10, 4),
        Background = Brush("#E02B2045"), Foreground = Brush("#F5E5FF"),
        Visibility = Visibility.Collapsed, IsHitTestVisible = false, FontSize = 14
    };

    private bool GateWithinReach => travelStatus.Gate is { } gate &&
        (position - new Point3D(gate.X, gate.Y, gate.Z)).LengthSquared < GateRules.UseRadius * GateRules.UseRadius;

    private void DrawTravelGate()
    {
        var crossing = PublicCrossing.At(HallPosition());
        gateHint.Text = GateWithinReach ? "E  ·  Enter Gate" :
            crossing is { } publicGate
                ? $"E  ·  Cross to {publicGate.Destination}" + (publicGate.Underground ? "   •   Guard calls possible on arrival" : "")
                : "";
        gateHint.Visibility = playing && networked && !inventoryOpen && !paused && !commandOpen && !settingsOpen &&
            (GateWithinReach || crossing.HasValue)
            ? Visibility.Visible : Visibility.Collapsed;
        if (!playing || travelStatus.Gate is not { } gate)
        {
            gateVisual.Content = null;
            return;
        }
        if (gateVisual.Content is null)
        {
            gateVisual.Content = gateArt.Value;
            gateVisual.Transform = new Transform3DGroup
            {
                Children = { new RotateTransform3D(gateFacing), gateOffset }
            };
        }
        gateOffset.OffsetX = gate.X;
        gateOffset.OffsetY = gate.Y;
        gateOffset.OffsetZ = gate.Z;
        var dx = position.X - gate.X;
        var dz = position.Z - gate.Z;
        gateFacing.Angle = dx * dx + dz * dz > 0.1
            ? Math.Atan2(dx, dz) * 180 / Math.PI : yaw * 180 / Math.PI;
    }

    private static Model3DGroup BuildGateArt()
    {
        var shapes = new Shapes();
        var veil = new Shapes();
        const int segments = 38;
        for (var i = 0; i < segments; i++)
        {
            var angle = i * Math.Tau / segments;
            var next = (i + 1) * Math.Tau / segments;
            var ink = (i % 7) switch { 0 or 1 => "#E9B4FF", 2 or 3 => "#AC85FF", _ => "#5FC9E5" };
            Ribbon(veil, 0, 0.86, i % 2 == 0 ? "#292057" : "#362668");
            Ribbon(shapes, 0.86, 1.01, "#51358A");
            Ribbon(shapes, 0.95, 0.98, ink);
            if (i % 4 == 0)
            {
                var sparkle = Rim(angle, 1.08);
                shapes.Ellipsoid(sparkle.X, sparkle.Y, 0.01, 0.034, 0.051, 0.027, ink, 6);
            }

            void Ribbon(Shapes target, double inner, double outer, string color)
            {
                var a = Rim(angle, inner);
                var b = Rim(next, inner);
                var c = Rim(next, outer);
                var d = Rim(angle, outer);
                target.Quad(a, b, c, d, color);
                target.Quad(d, c, b, a, color);
            }
        }
        var art = new Model3DGroup { Children = { veil.Build(emissive: true), shapes.Build(emissive: true) } };
        art.Freeze();
        return art;

        static Point3D Rim(double angle, double radius) =>
            new(Math.Cos(angle) * radius * 0.77, 1.18 + Math.Sin(angle) * radius * 1.08, 0);
    }
}
