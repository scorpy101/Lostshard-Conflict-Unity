using System.Globalization;
using Lostshard.Protocol;

internal sealed partial class PresenceRoster
{
    private bool IsOperator(Fighter fighter) =>
        soloOperator == fighter.PublicId || ownerPublicIds.Contains(fighter.PublicId) || operators?.Contains(fighter.Pose.Id) == true;
    private readonly HashSet<Guid> ownerPublicIds = [];
    public void ConfigureOwners(IEnumerable<Guid> ids) { lock(gate) foreach(var id in ids) ownerPublicIds.Add(id); }

    private string ExecuteOperator(Fighter actor, string command, long now)
    {
        if (!IsOperator(actor))
            return "Operator permission required.";
        var parts = command.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
            return "Use /gamemode, /give, /tp, or /players.";
        var active = players.Values.Where(player => now - player.Received <= 2500).ToArray();
        if (parts[0] == "/players")
            return string.Join(", ", active.Select(player => $"{player.Alias} ({player.PublicId.ToString("N")[..8]})"));

        Fighter? Find(string target)
        {
            if (target.Equals("self", StringComparison.OrdinalIgnoreCase))
                return actor;
            var matches = active.Where(player => target.Equals(player.Alias, StringComparison.OrdinalIgnoreCase) ||
                target.Length >= 8 && player.PublicId.ToString("N").StartsWith(target, StringComparison.OrdinalIgnoreCase)).ToArray();
            return matches.Length == 1 ? matches[0] : null;
        }

        switch (parts[0])
        {
            case "/buildmode" when parts.Length==2 && parts[1] is "on" or "off":
                if(parts[1]=="on"&&!construction.GrantBuildingTestKit(actor.PublicId))return "Make room for the Building Plan, stone axe and copper pickaxe.";
                actor.Creative=parts[1]=="on";
                return actor.Creative?"Unlimited building ON. Plan, stone axe and copper pickaxe ready; placement/upgrades cost nothing. Free pieces drop no materials. /buildmode off restores survival.":"Unlimited building OFF. Normal resource costs and tool damage restored.";
            case "/testmurders" when parts.Length == 2:
                if(parts[1]=="clear") { actor.ReputationPreview=null;return "Reputation preview cleared. Actual reputation restored."; }
                if(!byte.TryParse(parts[1],out var count))return "Preview count must be 0–255, or clear.";
                actor.ReputationPreview=count;
                return $"TEST: previewing {count} murders. Not saved; Clear restores actual reputation.";
            case "/gamemode" when parts.Length == 2 && parts[1] is "creative" or "survival":
                actor.Creative = parts[1] == "creative";
                return $"Mode set to {parts[1]}.";
            case "/give" when parts.Length is 3 or 4:
                var target = Find(parts[1]);
                if (target is null)
                    return "Choose a unique online player from /players.";
                var amount = 1;
                if (parts.Length == 4 && (!int.TryParse(parts[3], out amount) || amount is < 1 or > 100))
                    return "Amount must be from 1 to 100.";
                return construction.GrantItem(target.PublicId, parts[2], amount);
            case "/tp" when parts.Length == 2 && parts[1] is "order" or "chaos":
                return MoveOperatorTraveler(actor, parts[1] == "chaos" ? ChaosCavern.Spawn : WorldSites.BlueSpawn);
            case "/tp" when parts.Length == 5:
                var traveler = Find(parts[1]);
                if (traveler is null || traveler.Health <= 0)
                    return "Choose a living online player from /players.";
                if (!Coordinate(parts[2], out var x) || !Coordinate(parts[3], out var y) || !Coordinate(parts[4], out var z))
                    return "Enter numeric X Y Z coordinates.";
                var destination = new TravelPoint(x, y, z);
                return MoveOperatorTraveler(traveler, destination);
            default:
                return "Use /buildmode <on|off>, /gamemode <creative|survival>, /give <player> <item> [amount], or /tp <player> <x> <y> <z>.";
        }
    }

    private string MoveOperatorTraveler(Fighter traveler, TravelPoint destination)
    {
        if (traveler.Health <= 0 || !construction.ValidOperatorDestination(destination))
            return "Destination needs clear standing space and solid footing.";
        traveler.Recall = null;
        traveler.Rally = null;
        traveler.CastAt = 0;
        traveler.Relocation = destination;
        traveler.Pose = traveler.Pose with { X = destination.X, Y = destination.Y, Z = destination.Z };
        return "Player teleported.";
    }

    private static bool Coordinate(string value, out float number) =>
        float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number) && float.IsFinite(number);
}

internal sealed partial class ConstructionStore
{
    public bool ValidOperatorDestination(TravelPoint destination)
    {
        lock (gate)
            return CanLand(destination);
    }

    public string GrantItem(Guid player, string name, int quantity)
    {
        lock (gate)
        {
            if (!ChangeCarriedItem(Profile(player), name, quantity, out var changed, out var granted))
                return "Unknown item. Try feather, arrows, cooked_fish, planks, or wooden_pickaxe.";
            if (granted == 0)
                return "The player already owns that tool or has a full stack.";
            return ReplaceProfile(changed) ? $"Granted {granted} × {name}." : "The grant could not be saved.";
        }
    }

    private static bool ChangeCarriedItem(TravelProfile profile, string name, int quantity,
        out TravelProfile changed, out int actual)
    {
        var pack = profile.Survival ?? EmptyPack;
        var delta = 0;
        byte Add(byte current, int maximum = MaterialLimit)
        {
            var next = (byte)(quantity > 0 ? Math.Max(current, Math.Min(maximum, current + quantity))
                : Math.Max(0, current + quantity));
            delta = next - current;
            return next;
        }

        var key = name.Replace("_", "").ToLowerInvariant() switch
        {
            "woodenpickaxe" => "woodenpick", "stonepickaxe" or "pick" => "stonepick",
            "copperpickaxe" => "copperpick", "axe" => "stoneaxe", "sword" => "stonesword",
            "woodenplank" or "woodenplanks" or "plank" or "timberblock" => "planks",
            "woodendoor" or "woodendoors" or "door" => "doors",
            "stick" or "branch" or "branches" => "sticks", "stoneblock" => "stoneblocks",
            "feather" => "feathers", "petal" or "mendpetal" => "petals", "ember" => "embers",
            "arrow" => "arrows", "mushroomstew" => "stew", "storagechest" => "chest",
            "lightscrolls" => "lightscroll", "screechscrolls" => "screechscroll",
            "gatetravelscroll" or "gatescrolls" => "gatescroll",
            "ironarmor" or "ironbrigandine" => "armor",
            var exact => exact
        };
        var tool = key.Length > 0 && char.IsAsciiLetter(key[0]) && Enum.TryParse<ToolsOwned>(key, true, out var known) &&
            Enum.IsDefined(known) ? known : ToolsOwned.None;
        if (tool != ToolsOwned.None)
        {
            var owned = (pack.Tools & tool) != 0;
            delta = quantity > 0 ? (owned ? 0 : 1) : (owned ? -1 : 0);
            pack = pack with { Tools = quantity > 0 ? pack.Tools | tool : pack.Tools & ~tool };
        }
        else
        {
            switch (key)
            {
                case "buildingplan":
                    delta=quantity>0?(profile.HasBuildingPlan?0:1):(profile.HasBuildingPlan?-1:0);
                    profile=profile with{HasBuildingPlan=quantity>0};break;
                case "sticks": pack = pack with { Branches = Add(pack.Branches) }; break;
                case "planks": pack = pack with { TimberBlocks = Add(pack.TimberBlocks) }; break;
                case "stoneblocks": pack = pack with { StoneBlocks = Add(pack.StoneBlocks) }; break;
                case "terracotta": pack = pack with { TerracottaBlocks = Add(pack.TerracottaBlocks) }; break;
                case "glassblock": case "glassblocks": case "glass": pack = pack with { GlassBlocks = Add(pack.GlassBlocks) }; break;
                case "campfire": pack = pack with { Campfires = Add(pack.Campfires) }; break;
                case "rawmeat": pack = pack with { RawMeat = Add(pack.RawMeat) }; break;
                case "cookedmeat": pack = pack with { CookedMeat = Add(pack.CookedMeat) }; break;
                case "rawfish": pack = pack with { RawFish = Add(pack.RawFish) }; break;
                case "cookedfish": pack = pack with { CookedFish = Add(pack.CookedFish) }; break;
                case "stew": pack = pack with { Stew = Add(pack.Stew) }; break;
                case "arrows": pack = pack with { Arrows = Add(pack.Arrows) }; break;
                case "chest" or "chests": pack = pack with { Chests = Add(pack.Chests) }; break;
                case "doors": pack = pack with { Doors = Add(pack.Doors) }; break;
                case "timber": pack = pack with { Timber = Add(pack.Timber) }; break;
                case "stone": pack = pack with { Stone = Add(pack.Stone) }; break;
                case "copper": pack = pack with { Copper = Add(pack.Copper) }; break;
                case "coal": pack = pack with { Coal = Add(pack.Coal) }; break;
                case "screechscroll": profile = profile with { ScreechScrolls = Add(profile.ScreechScrolls, byte.MaxValue) }; break;
                case "gatescroll": profile = profile with { GateScrolls = Add(profile.GateScrolls, byte.MaxValue) }; break;
                case "lightscroll": profile = profile with { LightScrolls = Add(profile.LightScrolls, byte.MaxValue) }; break;
                case "iron": pack = pack with { Iron = Add(pack.Iron) }; break;
                case "clay": pack = pack with { Clay = Add(pack.Clay) }; break;
                case "berries": pack = pack with { Berries = Add(pack.Berries) }; break;
                case "feathers": profile = profile with { Feathers = Add(profile.Feathers, 40) }; break;
                case "petals": profile = profile with { Petals = Add(profile.Petals, 40) }; break;
                case "mendscroll" or "mendscrolls": profile = profile with { MendScrolls = Add(profile.MendScrolls, byte.MaxValue) }; break;
                case "embers": profile = profile with { Embers = Add(profile.Embers, EmberLimit) }; break;
                case "runedust": profile = profile with { RuneDust = Add(profile.RuneDust, MaxOwnedDust - profile.VendorStock) }; break;
                case "armor" when quantity > 0:
                    if (pack.Armor == ArmorState.None)
                    {
                        pack = pack with { Armor = ArmorState.Packed };
                        delta = 1;
                    }
                    break;
                case "armor" when quantity < 0:
                    if (pack.Armor != ArmorState.None)
                    {
                        pack = pack with { Armor = ArmorState.None };
                        delta = -1;
                    }
                    break;
                default:
                    changed = profile;
                    actual = 0;
                    return false;
            }
        }
        changed = profile with { Survival = pack };
        actual = delta;
        return true;
    }
}
