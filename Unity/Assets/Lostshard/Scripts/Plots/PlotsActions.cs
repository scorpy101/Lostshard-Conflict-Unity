// Wire values from protocol. Keep their order in sync with that source.
namespace Lostshard.UnityGame
{
    public enum BuildAction : byte { Read, Place, Remove, Claim = 4, Release, TrustNearest, ClearTrust, Dig, ToggleDoor = 10, PlacePlan=11, ReadModules=40, PlaceModule, ToggleModule, UpgradeModule, RemoveModule, CraftBuildingPlan, StrikeModule, LevelTerrain }

    public enum BuildNotice : byte { None, Changed, NeedActivePlayer, OutOfReach, Protected, AlreadyOwnPlot,
    Overlap, Reserved, NeedOwnedPlot, NoBuilderNearby, LimitReached, SaveFailed, Invalid, NeedMaterial, PackFull, NeedPick, AimAtTerrain, DoorNeedsSpace, DoorwayOccupied, ChestNotEmpty, Breaking, NeedAxe, HitCooldown }
}
