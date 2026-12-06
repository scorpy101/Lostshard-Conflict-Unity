using Lostshard.Protocol;

internal sealed partial class ConstructionStore
{
    public string? CharacterName(Guid player)
    {
        lock (gate)
            return Profile(player).CharacterName;
    }

    public CombatNotice RegisterCharacterName(Guid player, string name)
    {
        if (!ClanRules.ValidName(name))
            return CombatNotice.NameRejected;
        lock (gate)
        {
            var profile = Profile(player);
            if (profile.CharacterName == name)
                return CombatNotice.NameRegistered;
            var now = DateTimeOffset.UtcNow;
            if (profile.CharacterName is not null && now < profile.CharacterNamedAt.AddDays(30))
                return CombatNotice.NameRejected;
            return ReplaceProfile(profile with { CharacterName = name, CharacterNamedAt = now })
                ? CombatNotice.NameRegistered : CombatNotice.TravelSaveFailed;
        }
    }
}
