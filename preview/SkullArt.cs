namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static void DrawSkull(Shapes head, string bone)
    {
        head.Ellipsoid(0, 1.766, -0.023, 0.429, 0.337, 0.376, bone);
        head.Ellipsoid(0, 1.520, 0.177, 0.204, 0.106, 0.110, bone, 18);
        foreach (var side in new[] { -1, 1 })
        {
            var x = side * 0.141;
            const double y = 1.710;
            var z = HeadFront(x, y);
            head.Ellipsoid(x, y, z - 0.007, 0.080, 0.081, 0.030, "#C1A887", 16);
            head.Ellipsoid(x, y, z + 0.016, 0.060, 0.065, 0.019, "#514553", 16);
            head.Ellipsoid(x - 0.016, y + 0.020, z + 0.030, 0.013, 0.015, 0.010, "#AF9A99", 10);
            Cheek(head, side, "#E3B4A2", -0.002);
        }
        head.Ellipsoid(0, 1.614, 0.318, 0.027, 0.023, 0.016, "#8A726C", 12);
        Smile(head, 1.556, 0.282, "#8E7064");
        for (var tooth = -1; tooth <= 1; tooth++)
            head.Ellipsoid(tooth * 0.037, 1.549, 0.286, 0.014, 0.015, 0.015, bone, 8);
    }
}
