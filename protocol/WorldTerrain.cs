namespace Lostshard.Protocol;

public static class WorldTerrain
{
    public const double WaterLevel = -0.40;
    public const double RiverHalfWidth = 1.73;

    public static bool InRiver(double x, double z) =>
        Math.Abs(z - River(x)) <= RiverHalfWidth && GroundAt(x, z) < WaterLevel;

    public static bool IsWaterAt(double x, double y, double z) =>
        y <= WaterLevel && Math.Abs(z - River(x)) <= RiverHalfWidth && y > GroundAt(x, z);

    public static double River(double x) => 13.0 + 1.8 * Math.Sin(x * 0.16);

    public static double Height(double x, double z)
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
        grade = TownLayout.FlattenTown(x, z, grade);
        return -0.87 + (grade + 0.87) * bank * bank * (3 - 2 * bank) - 1.20 * channel;
    }

    public static double GroundAt(double x, double z)
    {
        var height = Height(x, z);
        if (height < 0 && x is >= 1.65 and < 4.4 && z is >= 12.2 and < 16.7)
            return 0;
        return height;
    }
}
