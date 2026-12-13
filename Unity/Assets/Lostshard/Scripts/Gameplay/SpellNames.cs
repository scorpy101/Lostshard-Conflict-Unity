namespace Lostshard.UnityGame
{
    // Command names carried from preview/SpellCommands.cs. Effects and costs stay on the server.
    internal static class SpellNames
    {
        internal static string Resolve(string input)
        {
            var value = (input ?? string.Empty).Trim().ToLowerInvariant();
            return value switch
            {
                "firebolt" or "fireball" or "charmanderous ballicus" => "Firebolt",
                "mend" or "heal" or "heal self" or "self heal" or "selfishius healicus" => "Mend",
                "light" or "lightus emiticus" => "Light",
                "screech" or "fearius mobicus" => "Screech",
                "teleport" or "tp" or "nearius porticus" => "Teleport",
                "moon jump" or "moonjump" or "jump" or "leapius soarius" => "MoonJump",
                "gate travel" or "gate" or "gt" or "gatius teleportus" or "gate 1" or "gate travel 1" or "gt 1" or "gatius teleportus 1" => "Gate1",
                "gate 2" or "gate travel 2" or "gt 2" or "gatius teleportus 2" => "Gate2",
                "gate 3" or "gate travel 3" or "gt 3" or "gatius teleportus 3" => "Gate3",
                "mark" or "runus markius" or "mark 1" or "runus markius 1" => "Mark1",
                "mark 2" or "runus markius 2" => "Mark2",
                "mark 3" or "runus markius 3" => "Mark3",
                "recall" or "runus teleporticus" or "recall 1" or "runus teleporticus 1" => "Recall1",
                "recall 2" or "runus teleporticus 2" => "Recall2",
                "recall 3" or "runus teleporticus 3" => "Recall3",
                _ => null
            };
        }
    }
}
