using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static void DrawClothingDetails(Shapes outfit, Wardrobe wardrobe, string jacket, string trousers, bool skeleton, bool ghost)
    {
        var thread = ClothShade(jacket, 1.25);
        var seam = ClothShade(jacket, 0.71);
        const double front = 0.330;
        if (!skeleton)
        {
            switch (wardrobe.Shirt.Selected)
            {
                case 1:
                    Seam(outfit, -0.20, 1.03, 0.13, 0.52, front, seam);
                    Seam(outfit, -0.18, 1.04, 0.15, 0.53, front + 0.003, thread);
                    for (var clasp = 0; clasp < 3; clasp++)
                        outfit.Ellipsoid(0.15 - clasp * 0.06, 0.57 + clasp * 0.13, front + 0.009,
                            0.030, 0.031, 0.017, "#CEAD78", 8);
                    break;
                case 2:
                    Seam(outfit, -0.16, 1.08, -0.069, 0.58, front, thread);
                    Seam(outfit, 0.16, 1.08, 0.069, 0.58, front, thread);
                    for (var button = 0; button < 3; button++)
                        outfit.Ellipsoid(0, 0.56 + button * 0.13, front + 0.011,
                            0.026, 0.032, 0.018, "#E0BB88", 8);
                    break;
                case 3:
                    for (var row = 0; row < 3; row++)
                    for (var side = -1; side <= 1; side += 2)
                        outfit.Ellipsoid(side * 0.108, 0.602 + row * 0.15, front,
                            0.062, 0.041, 0.014, thread, 8);
                    break;
                case 4:
                    outfit.Ellipsoid(0, 1.168, 0.018, 0.285, 0.14, 0.226, seam, 14);
                    outfit.Ellipsoid(0, 1.117, 0.239, 0.062, 0.083, 0.047, thread, 10);
                    break;
                default:
                    outfit.Ellipsoid(0, 0.823, front, 0.101, 0.052, 0.015, thread, 10);
                    break;
            }
        }

        if (ghost)
            return;
        var hem = ClothShade(trousers, wardrobe.Pants.Selected == 0 ? 0.85 : 1.27);
        var y = wardrobe.Pants.Selected == 1 ? 0.41 : 0.34;
        foreach (var side in new[] { -1, 1 })
        {
            var x = side * (wardrobe.Pants.Selected == 2 ? 0.218 : 0.165);
            outfit.Ellipsoid(x, y, 0.284, wardrobe.Pants.Selected == 1 ? 0.138 : 0.103,
                wardrobe.Pants.Selected == 4 ? 0.08 : 0.04, 0.044, hem, 10);
            if (wardrobe.Pants.Selected == 3)
                Seam(outfit, side * 0.221, 0.45, side * 0.221, 0.29, 0.318, hem);
        }
    }

    private static void Seam(Shapes mesh, double x, double y, double endX, double endY, double z, string color)
    {
        for (var stitch = 0; stitch < 7; stitch++)
        {
            var t = stitch / 7.0;
            mesh.Ellipsoid(x + (endX - x) * t, y + (endY - y) * t, z, 0.016, 0.025, 0.009, color, 7);
        }
    }

    private static string ClothShade(string paint, double change)
    {
        var rgb = Convert.ToInt32(paint[1..], 16);
        var r = Math.Min(255, (int)((rgb >> 16) * change));
        var g = Math.Min(255, (int)(((rgb >> 8) & 255) * change));
        var b = Math.Min(255, (int)((rgb & 255) * change));
        return $"#{r:X2}{g:X2}{b:X2}";
    }
}
