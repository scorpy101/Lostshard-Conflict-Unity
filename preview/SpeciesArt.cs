using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static Wardrobe NpcWardrobe(string name)
    {
        var hash = 2166136261u;
        foreach (var letter in name)
            hash = unchecked((hash ^ letter) * 16777619u);
        var outfit = new Wardrobe();
        outfit.Species.Selected = (int)(((hash ^ (hash >> 6)) >> 1) & 3);
        outfit.Skin.Selected = (int)((hash >> 19) % 5);
        outfit.HairTint.Selected = (int)((hash >> 6) % 5);
        if (outfit.Species.Selected == 3)
            outfit.Hair.Selected = (int)(hash % 4);
        return outfit;
    }

    private static void DrawRagdoll(Shapes head, Shapes body, string shell)
    {
        head.Ellipsoid(0, 1.765, -0.023, 0.431, 0.342, 0.375, shell);
        foreach (var side in new[] { -1, 1 })
        {
            head.Ellipsoid(side * 0.395, 1.686, -0.010, 0.063, 0.059, 0.067, shell, 14);
            FriendlyEye(head, side * 0.147, 1.716, "#695242", "#B57F52");
            Cheek(head, side, "#DA936D");
        }
        Smile(head, 1.608, 0.323, "#754E43");
        for (var stitch = 0; stitch < 4; stitch++)
        {
            var x = -0.24 + stitch * 0.041;
            var y = 1.911 + stitch * 0.010;
            var z = HeadFront(x, y, 0.008);
            head.Ellipsoid(x, y, z, 0.019, 0.005, 0.008, "#AC7D61", 8);
        }
        for (var clasp = 0; clasp < 3; clasp++)
        {
            var y = 0.60 + clasp * 0.14;
            body.Ellipsoid(-0.041 + clasp * 0.042, y, 0.310, 0.030, 0.043, 0.025, "#D4AF79", 9);
        }
    }

    private static void DrawMasked(Shapes head, Shapes body, string shell, string jacket)
    {
        head.Ellipsoid(0, 1.766, -0.055, 0.440, 0.346, 0.356, "#606078");
        head.Ellipsoid(0, 1.733, 0.049, 0.391, 0.304, 0.329, shell);
        foreach (var side in new[] { -1, 1 })
        {
            head.Ellipsoid(side * 0.302, 1.996, -0.010, 0.075, 0.094, 0.086, "#898092", 14);
            head.Ellipsoid(side * 0.300, 2.011, 0.048, 0.054, 0.058, 0.043, shell, 12);
            FriendlyEye(head, side * 0.141, 1.711, "#426E79", "#7AB8AE", forward: 0.027);
            Cheek(head, side, "#CEAD8E", forward: 0.016);
            body.Ellipsoid(side * 0.125, 0.76, 0.237, 0.159, 0.315, 0.105, jacket, 13);
        }
        head.Ellipsoid(0, 1.925, 0.280, 0.033, 0.033, 0.024, "#C19974", 12);
        Smile(head, 1.607, 0.349, "#78646D");
        body.Ellipsoid(0, 1.055, 0.319, 0.045, 0.055, 0.033, "#DBB984", 10);
    }

    private static void DrawVampire(Shapes head, Shapes body, string shell)
    {
        head.Ellipsoid(0, 1.765, -0.023, 0.431, 0.342, 0.375, shell);
        foreach (var side in new[] { -1, 1 })
        {
            head.Ellipsoid(side * 0.404, 1.746, -0.011, 0.085, 0.084, 0.074, shell, 12);
            head.Ellipsoid(side * 0.449, 1.767, 0.038, 0.041, 0.048, 0.026, "#B47897", 10);
            FriendlyEye(head, side * 0.142, 1.718, "#733C66", "#BF78A0");
            Cheek(head, side, "#DC9BB2");
            head.Ellipsoid(side * 0.052, 1.592, 0.329, 0.015, 0.018, 0.014, "#F2E7CE", 10);
            body.Ellipsoid(side * 0.244, 1.10, -0.036, 0.11, 0.131, 0.146, "#613851", 12);
        }
        Smile(head, 1.610, 0.323, "#815269");
    }

    private static void FriendlyEye(Shapes head, double x, double y, string pupil, string iris, double forward = 0)
    {
        var z = HeadFront(x, y, forward);
        head.Ellipsoid(x, y, z, 0.069, 0.073, 0.027, "#F7EADB", 16);
        head.Ellipsoid(x, y - 0.001, z + 0.020, 0.044, 0.055, 0.021, iris, 14);
        head.Ellipsoid(x, y + 0.002, z + 0.034, 0.026, 0.043, 0.014, pupil, 12);
        head.Ellipsoid(x - 0.016, y + 0.027, z + 0.045, 0.014, 0.015, 0.009, "#FFF6E3", 9);
    }

    private static double HeadFront(double x, double y, double depth = 0) =>
        -0.023 + 0.375 * Math.Sqrt(Math.Max(0, 1 - Math.Pow(x / 0.431, 2) - Math.Pow((y - 1.765) / 0.342, 2))) + depth;

    private static void Cheek(Shapes head, int side, string color, double forward = 0)
    {
        var x = side * 0.225;
        const double y = 1.646;
        head.Ellipsoid(x, y, HeadFront(x, y, forward), 0.040, 0.017, 0.012, color, 13);
    }

    private static void Smile(Shapes head, double y, double depth, string color)
    {
        for (var part = -3; part <= 3; part++)
            head.Ellipsoid(part * 0.015, y + part * part * 0.0016, depth, 0.015, 0.0065, 0.009, color, 8);
    }
}
