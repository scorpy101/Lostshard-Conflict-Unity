// Wire values from protocol. Keep their order in sync with that source.
namespace Lostshard.UnityGame
{
    public enum ChestAction : byte { Read, Store, Take, ToggleLock }

    public enum ChestItem : byte { Timber, Planks, Sticks, Stone, Copper, Iron, Coal, RuneDust, LightScroll, RawMeat, CookedMeat, ScreechScroll, Stew,
    Arrows, RawFish, CookedFish, GateScroll, StoneBlock, GlassBlock }

    public enum ChestNotice : byte { None, Changed, TooFar, Missing, Locked, CannotLock, NothingToMove, SaveFailed }
}
