using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static Model3D DrawTownGate(TownGate gate)
    {
        var blocks = new Blocks();
        var dark = gate.Chaos;
        var stone = dark ? "#60525B" : "#999FAA";
        var trim = dark ? "#99746D" : "#CECED2";
        var inset = dark ? "#443944" : "#6D7D90";
        var floor = gate.Ground;
        const double width = TownGate.HalfOpening;
        const double depth = TownGate.HalfDepth;
        const double lintel = TownGate.Clearance;
        foreach (var side in new[] { -1, 1 })
        {
            var edge = side < 0 ? -width - TownGate.Pillar : width;
            Box(-depth, edge, -0.08, 2 * depth, lintel + 0.14, TownGate.Pillar, stone);
            foreach (var course in new[] { 0.12, 1.19, 2.34, 3.39 })
                Box(-depth - 0.07, edge - 0.06, course, 2 * depth + 0.14, 0.15, TownGate.Pillar + 0.12, trim);
            Box(-depth - 0.16, edge + 0.25, 2.08, 0.30, 0.40, 0.24, inset);
            Box(depth - 0.14, edge + 0.25, 2.08, 0.30, 0.40, 0.24, inset);
            Box(-depth - 0.2, edge + 0.29, 2.18, 0.24, 0.23, 0.16, "#D3A473");
            Box(depth - 0.04, edge + 0.29, 2.18, 0.24, 0.23, 0.16, "#D3A473");
        }
        var full = 2 * (width + TownGate.Pillar);
        Box(-depth, -full / 2, lintel, 2 * depth, 0.57, full, stone);
        Box(-depth - 0.07, -full / 2 - 0.06, lintel + 0.54, 2 * depth + 0.14, 0.16, full + 0.12, trim);
        for (var i = 0; i < 7; i++)
            Box(-depth, -full / 2 + 0.13 + i * 0.80, lintel + 0.70, 2 * depth, 0.35, 0.48, inset);
        var gateModel = blocks.Build();
        gateModel.Freeze();
        return gateModel;

        void Box(double along, double across, double height, double length, double tall, double wide, string color)
        {
            var start = gate.At(along, across);
            blocks.Box(start.X, floor + height, start.Z,
                gate.CrossesX ? length : wide, tall, gate.CrossesX ? wide : length, color);
        }
    }
}
