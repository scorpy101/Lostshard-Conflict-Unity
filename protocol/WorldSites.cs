namespace Lostshard.Protocol;

public enum Alignment : byte { Lawful, Criminal, Outlaw }
public enum RespawnSite : byte { None, Blue, Outlaw }

public static class WorldSites
{
    public static float BlueX => OrderWelcomeHall.X;
    public static float BlueZ => OrderWelcomeHall.SpawnZ;
    public static TravelPoint BlueSpawn => OrderWelcomeHall.Spawn;
    public const float GuardRange = 5.0f;
    public const float OutlawX = 25f, OutlawZ = -17f;

    public static bool Within(float x, float z, float centerX, float centerZ, float radius) =>
        (x - centerX) * (x - centerX) + (z - centerZ) * (z - centerZ) <= radius * radius;

    public static bool HasPublicClaim(double x, double z) =>
        TownLayout.Reserved(x, z) || TownLayout.WillowbankCabin.Contains(x, z, 0.1) ||
        Within((float)x, (float)z, ClanRules.HillX, ClanRules.HillZ, 3.25f);

    public static bool InWillowbankShelter(double x, double y, double z) =>
        TownLayout.WillowbankCabin.Solid(x, y, z, 0.10);
}
