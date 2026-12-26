using System;

namespace Lostshard.UnityGame
{

    public static class WorldTerrain
    {
        public const double CellSize = 0.75;
        public const int ChunkSize = 24;
        public const int WorldEdge = 144;
        public const double WaterLevel = -0.40;
        public const double RiverHalfWidth = 1.73;
        public const double BridgeLeft = 1.55, BridgeRight = 4.45, BridgeStart = 12.2, BridgeEnd = 16.8;
        public const double BridgeTop = 0, BridgeBottom = -0.13;

        public static bool InRiver(double x, double z) =>
            Math.Abs(z - River(x)) <= RiverHalfWidth && Height(x, z) < WaterLevel;

        public static bool IsWaterAt(double x, double y, double z) =>
            y <= WaterLevel && Math.Abs(z - River(x)) <= RiverHalfWidth && y > Height(x, z);

        public static double River(double x) => 13.0 + 1.8 * Math.Sin(x * 0.16);

        public static TerrainGrade[] Grades=Array.Empty<TerrainGrade>();
        public static double Height(double x,double z)=>TerrainGrading.Height(x,z,Grades,BaseHeight);
        private static double BaseHeight(double x, double z)
        {
            const double spacing = CellSize;
            var column = (int)Math.Floor(x / CellSize);
            var row = (int)Math.Floor(z / CellSize);
            var u = (x - column * spacing) / spacing;
            var v = (z - row * spacing) / spacing;
            var a = VertexHeight(column, row);
            if (u == 0 && v == 0)
                return a;
            var c = VertexHeight(column + 1, row + 1);
            // Match the diagonal used by the rendered cell and its excavation cuts.
            if (u >= v)
            {
                var b = VertexHeight(column + 1, row);
                return a * (1 - u) + b * (u - v) + c * v;
            }
            var d = VertexHeight(column, row + 1);
            return a * (1 - v) + d * (v - u) + c * u;
        }

        private const int VertexRadius = 192, VertexStride = VertexRadius * 2 + 1;

        private static double VertexHeight(int x, int z) =>
            x is >= -VertexRadius and <= VertexRadius && z is >= -VertexRadius and <= VertexRadius
                ? TerrainSamples.Heights[(x + VertexRadius) * VertexStride + z + VertexRadius]
                : CalculateVertex(x * CellSize, z * CellSize);

        private static class TerrainSamples
        {
            internal static readonly double[] Heights = Build();

            private static double[] Build()
            {
                var samples = new double[VertexStride * VertexStride];
                for (var x = -VertexRadius; x <= VertexRadius; x++)
                for (var z = -VertexRadius; z <= VertexRadius; z++)
                    samples[(x + VertexRadius) * VertexStride + z + VertexRadius] =
                        CalculateVertex(x * CellSize, z * CellSize);
                return samples;
            }
        }

        private static double CalculateVertex(double x, double z)
        {
            var westHill = 6.1 * Math.Exp(-((x + 10) * (x + 10) + (z + 8) * (z + 8)) / 103);
            var eastHill = 4.8 * Math.Exp(-((x - 18) * (x - 18) + (z + 6) * (z + 6)) / 92);
            var meadow = Math.Clamp(Math.Max(Math.Abs(x - 5) / 8, Math.Abs(z - 3) / 9) - 0.42, 0, 1);
            var grade = 0.5 + meadow * (westHill + eastHill + 0.31 * Math.Sin(x * 0.53 + z * 0.47));
            var riverDistance = Math.Abs(z - River(x));
            var bank = Math.Clamp((riverDistance - 0.75) / 1.72, 0, 1);
            var channel = Math.Clamp(1 - riverDistance / RiverHalfWidth, 0, 1);
            var distant = Math.Clamp((Math.Max(Math.Abs(x), Math.Abs(z)) - 23) / 21, 0, 1);
            var ridges = 2.8 + 2.4 * Math.Sin(x * 0.064 + z * 0.03)
                + 3.5 * Math.Cos(z * 0.079) * Math.Cos(x * 0.042);
            grade += distant * Math.Max(0, ridges);
            grade = TownTerrain.Flatten(x, z, grade);
            grade += ChaosHighlands.Uplift(x, z);
            grade = ChaosHighlands.FortressGrade(x, z, grade);
            return OrderArea.Flatten(x, z, -0.87 + (grade + 0.87) * bank * bank * (3 - 2 * bank) - 1.20 * channel);
        }

        public static double GroundAt(double x, double z)
        {
            var height = Height(x, z);
            if (height < BridgeTop && OnBridge(x, z))
                return BridgeTop;
            return height;
        }

        public static bool OnBridge(double x, double z) =>
            x >= BridgeLeft && x <= BridgeRight && z >= BridgeStart && z <= BridgeEnd;
    }
}
