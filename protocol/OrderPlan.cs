namespace Lostshard.Protocol;

public static class OrderPlan
{
    public const double WidthScale = 1.32, DepthScale = 1.22;
    public const double CenterX = OrderSpiralWalk.CenterX, CenterZ = OrderSpiralWalk.CenterZ;

    public static double X(double x) => CenterX + (x - CenterX) * WidthScale;
    public static double Z(double z) => CenterZ + (z - CenterZ) * DepthScale;
    public static float X(float x) => (float)X((double)x);
    public static float Z(float z) => (float)Z((double)z);
    internal static double PreviousX(double x) => CenterX + (x - CenterX) / WidthScale;
    internal static double PreviousZ(double z) => CenterZ + (z - CenterZ) / DepthScale;

    internal static bool Contains(double x, double z, double margin = 0) =>
        x >= X(-23.0) - margin && x <= X(30.0) + margin &&
        z >= Z(21.0) - margin && z <= Z(68.0) + margin;
}
