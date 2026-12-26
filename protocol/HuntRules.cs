namespace Lostshard.Protocol;

public enum CreatureKind : byte { Briarback, Emberwisp, MeadowHare, Fieldhen, Cragwolf }
public enum CreatureMode : byte { Idle, Moving, Windup, Strike, Recover, Dropped, Hidden, Companion, Following }
public enum HuntContractStage : byte { Available, Hunting, ReadyToTurnIn }

public readonly record struct CreaturePose(byte Id, CreatureKind Kind, CreatureMode Mode, byte Health,
    float X, float Y, float Z, float Yaw);

public readonly record struct HuntStatus(byte MendScrolls, byte Petals, bool KnowsMend, bool LootInReach,
    byte Feathers, byte LightScrolls = 0, bool KnowsLight = false, byte ScreechScrolls = 0, bool KnowsScreech = false,
    byte GateScrolls = 0, bool KnowsGate = false, HuntContractStage Contract = HuntContractStage.Available,
    byte RecoveredRelics = 0, byte ClearedRuins = 0);

public static class HuntRules
{
    public const int MaxCreatures = 24;
    public const int LootRadius = 2;
    public const float CreatureScale = 0.88f;
    public const float MeadowBriarX = -16.4f, MeadowBriarZ = -5.4f;
    public const float AshWispX = 64.5f, AshWispZ = -30.3f;
    public const int BriarbackContractGold = 6;
    public const int BuilderBundleGold = 4, BuilderBundlePieces = 12;

    public static bool IsPassive(CreatureKind kind) => kind is CreatureKind.MeadowHare or CreatureKind.Fieldhen;

    public static float BodyRadius(CreatureKind kind) => kind switch
    {
        CreatureKind.Briarback => .38f, CreatureKind.Emberwisp => .42f,
        CreatureKind.Cragwolf => .43f, CreatureKind.Fieldhen => .31f, _ => .30f
    };
    public static float BodyHeight(CreatureKind kind) => kind switch
    {
        CreatureKind.Briarback => 1.35f, CreatureKind.Emberwisp => 1.65f,
        CreatureKind.Cragwolf => 1.1f, CreatureKind.Fieldhen => .64f, _ => .60f
    };

    public static float AimHeight(CreatureKind kind) => CreatureScale * (kind switch
    {
        CreatureKind.Briarback => 0.68f, CreatureKind.Emberwisp => 1.15f,
        CreatureKind.Fieldhen => 0.35f, CreatureKind.Cragwolf => 0.57f, _ => 0.32f
    });

    public static string Name(CreatureKind kind) => kind switch
    {
        CreatureKind.Briarback => "Goblin",
        CreatureKind.Emberwisp => "Zombie",
        CreatureKind.Fieldhen => "Chicken",
        CreatureKind.Cragwolf => "Wolf",
        _ => "Rabbit"
    };

    public static byte MaxHealth(CreatureKind kind) => kind switch
    {
        CreatureKind.Briarback => 62, CreatureKind.Emberwisp => 48, CreatureKind.Cragwolf => 46,
        CreatureKind.Fieldhen => 14, _ => 18
    };
}
