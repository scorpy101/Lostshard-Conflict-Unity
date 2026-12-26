// Wire values from protocol. Keep their order in sync with that source.
namespace Lostshard.UnityGame
{
    public enum ClanSocialAction : byte { Read, Speak, Rally, ToggleRally, ReadPublic, SpeakPublic, ReadNames }

    public enum ClanSocialResult : byte { Ready, NoSession, NoClan, Sent, InvalidText, TooFast, Unavailable,
    
    Busy, NoMana, NoDust, Blocked, Casting, RallyEnabled, RallyDisabled }
}
