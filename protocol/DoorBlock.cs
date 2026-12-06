namespace Lostshard.Protocol;

public static class DoorBlock
{
    public const int FirstMaterial = 3;
    private const int OpenFlag = 2;
    private const int TopFlag = 4;

    public static bool IsDoor(int material) => material is >= FirstMaterial and < FirstMaterial + 8;
    public static bool IsNewDoor(int material) => material is FirstMaterial or FirstMaterial + 1;
    public static bool IsUpper(int material) => IsDoor(material) && ((material - FirstMaterial) & TopFlag) != 0;
    public static bool IsOpen(int material) => IsDoor(material) && ((material - FirstMaterial) & OpenFlag) != 0;
    public static int Axis(int material) => (material - FirstMaterial) & 1;
    public static int Upper(int material) => material + TopFlag;
    public static int Lower(int material) => IsUpper(material) ? material - TopFlag : material;
    public static int Toggle(int material) => FirstMaterial + ((material - FirstMaterial) ^ OpenFlag);
    public static int Facing(double yaw) => FirstMaterial + (Math.Abs(Math.Sin(yaw)) > Math.Abs(Math.Cos(yaw)) ? 1 : 0);
}
