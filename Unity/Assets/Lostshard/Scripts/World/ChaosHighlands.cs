using System;

namespace Lostshard.UnityGame
{

    public static class ChaosHighlands
    {
        // Keep the authored slopes inside Chaos's reserved land and away from the skull stair.
        internal static double Uplift(double x, double z)
        {
            var west = Ridge(x, z, 14.8, -46.5, 6.8, 9.1, 12.0);
            var east = Ridge(x, z, 39.7, -47.0, 11.4, 8.9, 16.2);
            var southeast = Ridge(x, z, 46.7, -37.7, 6.7, 7.5, 8.5);
            var profile = Math.Max(west, Math.Max(east, southeast));
            if (profile == 0)
                return 0;
            var strata = 0.97 + 0.10 * Math.Sin(x * 1.17 + z * 0.46) +
                0.077 * Math.Sin(x * 2.28 - z * 0.82);
            return profile * strata * OutsideFortress(x, z);
        }

        private static double OutsideFortress(double x, double z)
        {
            var distance = Math.Max(Math.Max(9 - x, x - 53), Math.Max(-58 - z, z + 31));
            return Smooth(Math.Clamp(distance / 5, 0, 1));
        }

        internal static double FortressGrade(double x, double z, double grade) =>
            grade + (2.6 - grade) * (1 - OutsideFortress(x, z));

        public static double AshCover(double x, double z)
        {
            var dx = (x - 30.8) / 27.0;
            var dz = (z + 42.4) / 25.0;
            return Smooth(Math.Clamp((1.24 - dx * dx - dz * dz) / 0.90, 0, 1));
        }

        private static double Ridge(double x, double z, double cx, double cz, double width, double depth, double height)
        {
            var dx = (x - cx) / width;
            var dz = (z - cz) / depth;
            var crest = 1 - dx * dx - dz * dz;
            return crest <= 0 ? 0 : height * crest * crest;
        }

        private static double Smooth(double t) => t * t * (3 - 2 * t);
    }
}
