using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static readonly Model3D fallingWater = DrawFountainThreads();
    private readonly ModelVisual3D orderWater = new();
    private readonly TranslateTransform3D fountainMotion = new();
    private double nextFountainFrame;

    private void PresentOrderFountain()
    {
        if (Math.Abs(position.X - OrderSpiralWalk.CenterX) > 29 ||
            Math.Abs(position.Z - OrderSpiralWalk.CenterZ) > 29 || renderingUnderworld)
        {
            orderWater.Content = null;
            return;
        }
        if (orderWater.Content is null)
        {
            orderWater.Content = fallingWater;
            orderWater.Transform = fountainMotion;
            nextFountainFrame = 0;
        }
        if (animationTime < nextFountainFrame)
            return;
        nextFountainFrame = animationTime + 0.073;
        fountainMotion.OffsetY = -(animationTime * 1.32 % 0.78);
    }

    private static Model3D DrawFountainThreads()
    {
        var current = new Shapes(8);
        foreach (var (x, z, start) in new[] { (0.61, 0.10, 0.10), (-0.61, -0.08, 0.49),
            (0.10, -0.61, 0.34), (-0.08, 0.61, 0.63) })
        for (var band = 0; band < 19; band++)
        {
            var y = OrderSpiralWalk.Ground + 1.66 + start + band * 0.78;
            var here = new Point3D(OrderSpiralWalk.CenterX + x, y, OrderSpiralWalk.CenterZ + z);
            var up = new Vector3D(0, 0.22 + (band % 3) * 0.041, 0);
            var side = Math.Abs(x) > Math.Abs(z) ? new Vector3D(0, 0, 0.08) : new Vector3D(0.08, 0, 0);
            current.Quad(here - side, here + side, here + side + up, here - side + up, "#558FE1E9");
            current.Quad(here + side, here - side, here - side + up, here + side + up, "#558FE1E9");
        }
        return current.Build();
    }
}
