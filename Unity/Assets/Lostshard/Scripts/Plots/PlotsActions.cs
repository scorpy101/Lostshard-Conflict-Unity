// Wire values from protocol. Keep their order in sync with that source.
namespace Lostshard.UnityGame
{
    public enum BuildAction : byte { Read, Place, Remove, Claim = 4, Release, TrustNearest, ClearTrust, Dig, ToggleDoor = 10 }

    public enum BuildNotice : byte { None, Changed, NeedActivePlayer, OutOfReach, Protected, AlreadyOwnPlot,
    Overlap, Reserved, NeedOwnedPlot, NoBuilderNearby, LimitReached, SaveFailed, Invalid, NeedMaterial, PackFull, NeedPick, AimAtTerrain, DoorNeedsSpace, DoorwayOccupied, ChestNotEmpty, Breaking }
}
