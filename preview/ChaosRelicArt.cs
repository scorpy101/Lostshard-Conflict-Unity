using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static Model3D DrawChaosRelics()
    {
        var shapes = new Shapes();
        var x = ChaosRelics.CakeTreeX;
        var z = ChaosRelics.CakeTreeZ;
        var ground = ChaosCavern.Floor;
        shapes.Form(x, ground - 0.15, z, 0.49, 4.74, 0.50, "#785147", 9);
        for (var branch = 0; branch < 5; branch++)
        {
            var angle = branch * Math.Tau / 5;
            var dx = Math.Cos(angle);
            var dz = Math.Sin(angle);
            shapes.Form(x + dx * 0.84, ground + 2.79, z + dz * 0.84, 0.65, 1.25, 0.49, "#99654A", 8);
            var tierHeight = ground + 3.58 + 0.32 * (branch % 2);
            var bx = x + dx * 1.38;
            var bz = z + dz * 1.38;
            shapes.Rounded(bx, tierHeight, bz, 1.24, 0.89, 1.13, "#BD8764", 12);
            shapes.Rounded(bx, tierHeight + 0.52, bz, 1.27, 0.51, 1.16, "#F4DDD0", 12);
            for (var berry = 0; berry < 4; berry++)
            {
                var offset = berry * Math.Tau / 4 + angle;
                shapes.Rounded(bx + Math.Sin(offset) * 0.65, tierHeight + 0.87, bz + Math.Cos(offset) * 0.60,
                    0.13, 0.17, 0.13, "#BC4F5A", 9);
            }
        }
        shapes.Rounded(x, ground + 4.49, z, 1.18, 0.79, 1.05, "#E9B597", 12);
        shapes.Rounded(x, ground + 4.93, z, 1.19, 0.55, 1.08, "#F8E3D2", 12);
        shapes.Rounded(x + 0.24, ground + 5.33, z + 0.10, 0.19, 0.24, 0.18, "#BC4F5A", 10);
        var result = new Model3DGroup
        {
            Children = { shapes.Build() }
        };
        result.Freeze();
        return result;
    }
}
