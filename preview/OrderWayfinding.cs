using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static readonly (double X, double Z, double Turn, string Name, string Direction)[] orderSigns =
    [
        (0.14, 25.92, 180, "ORDER", "North gate"),
        (5.10, 21.72, 0, "WILDERNESS", "Guard patrol ends"),
        (-9.25, 40.60, 180, "ORDER BANK", "West"),
        (2.48, 53.5, 180, "ORDER MARKET", "South"),
        (17.70, 35.4, 90, "WELCOME HALL", "Public map room"),
        (0.24, 38.23, 180, "UPPER GARDEN", "Take the spiral")
    ];

    private static void AddOrderWayfinding(Model3DGroup district, int chunkX, int chunkZ)
    {
        foreach (var anchor in orderSigns)
        {
            var sign = anchor.Name == "UPPER GARDEN" ? anchor : anchor with { X = OrderPlan.X(anchor.X), Z = OrderPlan.Z(anchor.Z) };
            if (!WithinChunk(sign.X, sign.Z, chunkX, chunkZ))
                continue;

            var floor = GroundAt(sign.X, sign.Z);
            var support = new Blocks();
            support.Box(-0.14, -0.04, -0.14, 0.28, 0.28, 0.28, "#777871");
            support.Box(-0.064, 0.11, -0.071, 0.128, 1.54, 0.14, "#806653");
            support.Box(-0.80, 1.092, -0.105, 1.60, 0.79, 0.175, "#72513B");
            support.Box(-0.75, 1.14, -0.122, 1.50, 0.69, 0.020, "#936D4C");
            support.Box(-0.72, 1.46, -0.130, 1.44, 0.024, 0.011, "#77563E");
            for (var side = -1; side <= 1; side += 2)
                support.Box(side * 0.65 - 0.022, 1.63, -0.143, 0.044, 0.044, 0.023, "#C4A26D");
            district.Children.Add(AtTownPoint(support.Build(), sign.X, sign.Z, sign.Turn));

            var radians = sign.Turn * Math.PI / 180;
            var x = sign.X + Math.Sin(radians) * 0.083;
            var z = sign.Z + Math.Cos(radians) * 0.083;
            var height = floor - GroundAt(x, z);
            district.Children.Add(TownServiceSign(sign.Name, x, z, height + 1.50, sign.Turn, depth: 0.24));
            district.Children.Add(TownServiceSign(sign.Direction, x, z, height + 1.12, sign.Turn, depth: 0.24));
        }
    }
}
