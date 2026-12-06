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
        if (outfit.Species.Selected == 0 && (hash & 1) == 1)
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
        for (var stitch = 0; stitch < 8; stitch++)
        {
            var y = 1.56 + stitch * 0.057;
            var x = -0.276 + Math.Abs(stitch - 3) * 0.007;
            var z = HeadFront(x, y, 0.010);
            head.Ellipsoid(x, y, z, 0.028, 0.008, 0.009, "#E4BF96", 9);
            head.Ellipsoid(x - 0.024, y, z - 0.007, 0.007, 0.007, 0.008, "#976650", 8);
            head.Ellipsoid(x + 0.024, y, z - 0.002, 0.007, 0.007, 0.008, "#976650", 8);
        }
        for (var clasp = 0; clasp < 3; clasp++)
        {
            var y = 0.60 + clasp * 0.14;
            body.Ellipsoid(-0.041 + clasp * 0.042, y, 0.310, 0.030, 0.043, 0.025, "#D4AF79", 9);
        }
    }

    private static void DrawLizard(Shapes head, Shapes body, string skin)
    {
        head.Ellipsoid(0, 1.765, -0.049, 0.431, 0.342, 0.373, skin);
        var muzzle = ClothShade(skin, 1.22);
        var scale = ClothShade(skin, 0.77);
        head.Ellipsoid(0, 1.614, 0.271, 0.253, 0.123, 0.193, muzzle, 22);
        foreach (var side in new[] { -1, 1 })
        {
            head.Ellipsoid(side * 0.151, 1.766, 0.306, 0.101, 0.084, 0.054, muzzle, 16);
            head.Ellipsoid(side * 0.151, 1.762, 0.350, 0.071, 0.068, 0.027, "#EDCA78", 16);
            head.Ellipsoid(side * 0.151, 1.764, 0.373, 0.022, 0.054, 0.015, "#414139", 12);
            head.Ellipsoid(side * 0.151 - 0.011, 1.790, 0.385, 0.013, 0.015, 0.008, "#FFF1C9", 10);
            head.Ellipsoid(side * 0.079, 1.658, 0.439, 0.025, 0.012, 0.012, scale, 10);
            for (var spot = 0; spot < 3; spot++)
                head.Ellipsoid(side * (0.255 + spot * 0.028), 1.718 + (spot % 2) * 0.037,
                    0.260 - spot * 0.032, 0.018, 0.015, 0.008, scale, 8);
        }
        Smile(head, 1.590, 0.456, "#53654D");
        for (var n = 0; n < 4; n++)
            head.Ellipsoid(0, 1.988 - n * 0.075, -0.299 - n * 0.017, 0.056, 0.053, 0.048, scale, 10);

        // A short curl marks the lizard silhouette without changing the player bounds.
        for (var segment = 0; segment < 6; segment++)
        {
            var t = segment / 6.0;
            var radius = 0.107 - t * 0.058;
            body.Ellipsoid(0.14 + 0.26 * t, 0.49 + 0.11 * t, -0.29 - Math.Sin(t * 1.5) * 0.31,
                radius * 1.07, radius, radius * 1.34, segment == 5 ? scale : skin, 12);
        }
    }

    private static void DrawGhost(Shapes head, Shapes body, string skin, string pants)
    {
        head.Ellipsoid(0, 1.762, -0.023, 0.423, 0.343, 0.369, "#D9" + skin[1..]);
        foreach (var side in new[] { -1, 1 })
        {
            FriendlyEye(head, side * 0.143, 1.718, "#40566D", "#87B5CB");
            Cheek(head, side, "#BCD7D8");
        }
        Smile(head, 1.608, 0.323, "#69808D");

        var sides = Math.Clamp(body.RoundedLimit, 8, 20);
        var tail = new Point3D[7, sides];
        for (var row = 0; row < tail.GetLength(0); row++)
        {
            var t = (row + 1) / 8.0;
            var center = GhostTail(t);
            var radius = 0.31 * Math.Pow(t, 0.83);
            for (var side = 0; side < sides; side++)
            {
                var angle = side * Math.Tau / sides;
                tail[row, side] = center + new Vector3D(radius * Math.Cos(angle), 0, radius * 0.78 * Math.Sin(angle));
            }
        }
        body.SmoothRings(tail, "#D8" + pants[1..], GhostTail(0), GhostTail(1));

        static Point3D GhostTail(double t) =>
            new(0.51 * (1 - t) * (1 - t), -0.32 + t * 0.92, -0.055 + 0.19 * (1 - t));
    }

    private static Model3D DrawSkullFire(int detail)
    {
        var embers = new Shapes(detail);
        var tongues = new Shapes(detail);
        var flickers = new[]
        {
            (-0.30, 1.98, -0.10, 0.115, 0.29, -0.13),
            (-0.17, 2.04, -0.15, 0.150, 0.36, -0.055),
            (0.00, 2.08, -0.20, 0.160, 0.43, 0.080),
            (0.17, 2.025, -0.17, 0.143, 0.34, 0.120),
            (0.30, 1.973, -0.092, 0.115, 0.235, 0.124)
        };
        foreach (var (x, y, z, width, height, drift) in flickers)
        {
            Flame(tongues, x, y, z, width, height, drift, "#E36530");
            Flame(embers, x - 0.014, y + 0.018, z + 0.050, width * 0.62, height * 0.66, drift, "#EB9D42");
        }
        var result = new Model3DGroup { Children = { tongues.Build(), embers.Build(emissive: true) } };
        result.Freeze();
        return result;

        static void Flame(Shapes mesh, double x, double y, double z, double width, double height, double drift, string color)
        {
            var count = Math.Min(10, mesh.RoundedLimit);
            var rings = new Point3D[4, count];
            for (var row = 0; row < 4; row++)
            {
                var t = row / 4.0;
                var radius = width * (0.87 + 0.31 * Math.Sin(t * Math.PI) - t * 0.84);
                for (var segment = 0; segment < count; segment++)
                {
                    var angle = segment * Math.Tau / count;
                    rings[row, segment] = new Point3D(x + drift * t * t + Math.Cos(angle) * radius,
                        y + height * t, z + Math.Sin(angle) * radius * 0.86 - t * 0.050);
                }
            }
            mesh.SmoothRings(rings, color, new Point3D(x, y, z), new Point3D(x + drift, y + height, z - 0.085));
        }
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
