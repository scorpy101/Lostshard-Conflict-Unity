using System;

namespace Lostshard.UnityGame
{
    public static class OrderArea
    {
        public const double CenterX = 2.5, CenterZ = 44.3, Ground = .72;
        public static bool Contains(double x, double z) => Math.Abs(x - CenterX) <= 47 && Math.Abs(z - CenterZ) <= 47;
        public static bool ReplacesLegacy(double x, double z) => Math.Abs(x - CenterX) <= 90 && z >= -2.7 && z <= 116;
        public static double Flatten(double x, double z, double height)
        {
            var edge = Math.Max(Math.Abs(x - CenterX), Math.Abs(z - CenterZ)) - 44;
            return height + (Ground - height) * (1 - Math.Clamp(edge / 4, 0, 1));
        }
    }
}
