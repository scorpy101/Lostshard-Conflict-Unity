using System;

namespace Lostshard.UnityGame
{
    // Terrain portions of protocol/OrderPlan.cs, OrderOuterWard.cs and TownLayout.cs.
    internal static class TownTerrain
    {
        private const double CenterX = 2.5, CenterZ = 44.3;
        private const double WidthScale = 1.32, DepthScale = 1.22;

        private static readonly (double X, double Z, double HalfWidth, double HalfDepth)[] Wards =
        {
            (-33, 33, 14, 15), (37, 50, 15, 16), (2.5, 79, 24, 13)
        };

        internal static double Flatten(double x, double z, double grade)
        {
            foreach (var ward in Wards)
            {
                var worldX = CenterX + (ward.X - CenterX) * WidthScale;
                var worldZ = CenterZ + (ward.Z - CenterZ) * DepthScale;
                var edge = Math.Max(Math.Abs(x - worldX) - ward.HalfWidth * WidthScale,
                    Math.Abs(z - worldZ) - ward.HalfDepth * DepthScale);
                grade += (0.72 - grade) * (1 - Math.Clamp(edge / 5.5, 0, 1));
            }

            var previousX = CenterX + (x - CenterX) / WidthScale;
            var previousZ = CenterZ + (z - CenterZ) / DepthScale;
            var blueEdge = Math.Max(Math.Abs(previousX - 3.5) - 26.5, Math.Abs(previousZ - 43) - 24);
            var skullEdge = Math.Max(Math.Abs(x - 25.5) - 4.5, Math.Abs(z - (-38.1)) - 4.1);
            grade += (0.72 - grade) * (1 - Math.Clamp(blueEdge / 6, 0, 1));
            return grade + (2.6 - grade) * (1 - Math.Clamp(skullEdge / 4.5, 0, 1));
        }
    }
}
