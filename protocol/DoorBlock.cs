namespace Lostshard.Protocol;

public static class DoorBlock
{
    public const int FirstMaterial = 3;
    private const int OpenFlag = 2;
    private const int TopFlag = 4;

    public static bool IsDoor(int material) => material is >= FirstMaterial and < FirstMaterial + 8 or >=40 and <=51;
    public static bool IsNewDoor(int material) => material is FirstMaterial or FirstMaterial + 1 or 40 or 41;
    private static int Base(int material)=>material>=40?40:FirstMaterial;
    public static int Height(int material)=>material>=40?3:2;
    public static int Section(int material)=>(material-Base(material))/4;
    public static bool IsUpper(int material) => IsDoor(material)&&Section(material)>0;
    public static bool IsOpen(int material) => IsDoor(material) && ((material - Base(material)) & OpenFlag) != 0;
    public static int Axis(int material) => (material - Base(material)) & 1;
    public static int Upper(int material) => material + TopFlag;
    public static int Lower(int material) => material-Section(material)*4;
    public static int Toggle(int material) => Base(material) + ((material - Base(material)) ^ OpenFlag);
    public static int Facing(double yaw) => FirstMaterial + (Math.Abs(Math.Sin(yaw)) > Math.Abs(Math.Cos(yaw)) ? 1 : 0);
}
