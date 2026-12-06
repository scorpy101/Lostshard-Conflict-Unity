using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static Model3D DrawOrderSpiralWalk()
    {
        var stair = new Shapes();
        var joinery = new Blocks();
        var enamel = new Shapes();
        foreach (var dark in new[] { false, true })
        {
            var entry = OrderSpiralWalk.Start(dark);
            var riser = dark ? "#423749" : "#B69C70";
            var underside = dark ? "#51475D" : "#BAA581";
            for (var step = 0; step < OrderSpiralWalk.Segments; step++)
            {
                var first = entry + step * OrderSpiralWalk.SegmentAngle;
                var last = first + OrderSpiralWalk.SegmentAngle;
                var top = OrderSpiralWalk.Top(step);
                var nearIn = Point(first, OrderSpiralWalk.InnerRadius, top);
                var farIn = Point(last, OrderSpiralWalk.InnerRadius, top);
                var nearOut = Point(first, OrderSpiralWalk.OuterRadius, top);
                var farOut = Point(last, OrderSpiralWalk.OuterRadius, top);
                var below = new Vector3D(0, -OrderSpiralWalk.DeckDepth, 0);
                var riserBottom = new Vector3D(0, step == 0 ? below.Y : -OrderSpiralWalk.StepRise, 0);
                var rearTop = new Vector3D(0, step == OrderSpiralWalk.Segments - 1 ? 0 :
                    below.Y + OrderSpiralWalk.StepRise, 0);
                var tread = dark
                    ? (step % 8) switch { 0 => "#69517A", 5 => "#76505B", _ => "#3C344B" }
                    : (step % 8) switch { 0 => "#FAE9BD", 4 => "#E7BB77", _ => "#E8D1A0" };

                var surface = !dark && step % 8 == 1 ? enamel : stair;
                surface.Quad(nearIn, farIn, farOut, nearOut, tread);
                stair.Quad(nearIn, nearOut, nearOut + riserBottom, nearIn + riserBottom, riser);
                stair.Quad(nearOut, farOut, farOut + below, nearOut + below, tread);
                stair.Quad(farIn, nearIn, nearIn + below, farIn + below, tread);
                stair.Quad(nearIn + below, nearOut + below, farOut + below, farIn + below, underside);
                stair.Quad(farOut + rearTop, farIn + rearTop, farIn + below, farOut + below, underside);
            }

            var left = OrderSpiralWalk.CenterX - OrderSpiralWalk.BridgeWidth / 2;
            var hall = OrderSpiralWalk.CenterZ;
            var crown = OrderSpiralWalk.GardenFloor;
            var upper = dark ? OrderSpiralWalk.BridgeBeginning : -OrderSpiralWalk.BridgeLength;
            var lower = dark ? OrderSpiralWalk.BridgeBeginning : -OrderSpiralWalk.EntryLength;
            var landing = dark ? "#62516E" : "#D2B588";
            // Leave the adjoining garden and tread surfaces on separate render planes.
            joinery.Box(left, crown - OrderSpiralWalk.DeckDepth, hall + upper, OrderSpiralWalk.BridgeWidth,
                OrderSpiralWalk.DeckDepth - 0.022, OrderSpiralWalk.BridgeLength - OrderSpiralWalk.BridgeBeginning, landing);
            joinery.Box(left, OrderSpiralWalk.Ground - 0.07, hall + lower,
                OrderSpiralWalk.BridgeWidth, 0.105, OrderSpiralWalk.EntryLength - OrderSpiralWalk.BridgeBeginning, landing);
            for (var side = 0; side < 2; side++)
            {
                var edge = left + side * (OrderSpiralWalk.BridgeWidth - OrderSpiralWalk.RailWidth);
                var railFront = hall + (dark ? OrderSpiralWalk.RailStart : -OrderSpiralWalk.RailEnd);
                var length = OrderSpiralWalk.RailEnd - OrderSpiralWalk.RailStart;
                for (var i = 0; i < 7; i++)
                    joinery.Box(edge, crown, railFront + i * (length - 0.10) / 6, OrderSpiralWalk.RailWidth,
                        OrderSpiralWalk.RailHeight - 0.11, 0.10, riser);
                joinery.Box(edge, crown + 0.23, railFront, OrderSpiralWalk.RailWidth, 0.10, length, riser);
                joinery.Box(edge, crown + OrderSpiralWalk.RailHeight - 0.10, railFront, OrderSpiralWalk.RailWidth, 0.10, length, riser);
            }
        }

        var model = new Model3DGroup { Children = { stair.Build(), joinery.Build(), enamel.Build(emissive: true) } };
        model.Freeze();
        return model;

        static Point3D Point(double angle, double radius, double y)
        {
            var (x, z) = OrderSpiralWalk.Point(angle, radius);
            return new Point3D(x, y, z);
        }
    }

    private static Model3D DrawCrownTrees()
    {
        var trees = new Shapes(12);
        var floor = OrderSpiralWalk.GardenFloor;
        var index = 0;
        foreach (var (x, z) in TownLandmarks.CrownTrees)
        {
            var shift = (index++ % 5 - 2) * 0.083;
            trees.Form(x, floor - 0.08, z, 0.27, 2.58 + shift, 0.27, "#775646", 8);
            trees.Rounded(x - 0.43, floor + 1.83, z + shift, 0.91, 1.56,
                0.90, "#568452", 9);
            trees.Rounded(x + 0.43, floor + 1.99 + shift, z + 0.27, 0.93, 1.62,
                0.89, "#699553", 9);
            trees.Rounded(x + shift, floor + 2.60, z - 0.28, 1.12, 1.47 + shift,
                1.04, "#82A962", 10);
        }
        return trees.Build();
    }
}
