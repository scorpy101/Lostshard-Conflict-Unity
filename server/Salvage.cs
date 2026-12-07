using Lostshard.Protocol;

internal sealed partial class ConstructionStore
{
    public string Salvage(Guid player, TravelPoint position, string selected)
    {
        lock (gate)
        {
            var profile = Profile(player);
            var points = profile.TradeSkills.Blacksmithy;
            if (!SkillTiers.CanSalvage(points))
                return "Salvage unlocks at Blacksmithy level 25.";
            if (!NearWorkbench(position))
                return "Stand beside a town workbench to salvage gear.";

            var pack = profile.Survival ?? EmptyPack;
            if (selected == "armor")
            {
                if (pack.Armor != ArmorState.Packed)
                    return "Put your iron armor in your pack before salvaging it.";
                var iron = SkillTiers.SalvageYield(SurvivalRules.BrigandineIron, points);
                if (pack.Iron + iron > MaterialLimit)
                    return "Make room for the recovered iron first.";
                return Save(pack with { Armor = ArmorState.None, Iron = (byte)(pack.Iron + iron) }, $"{iron} iron");
            }

            var tool = SurvivalRules.ReadTool(selected);
            if (tool == ToolsOwned.None || (pack.Tools & tool) == 0)
                return "Equip a tool or weapon to salvage.";
            foreach (var recipe in SurvivalRules.ToolRecipes)
            {
                if (recipe.Tool != tool)
                    continue;
                var material = recipe.Copper > 0 ? "copper" : recipe.Stone > 0 ? "stone"
                    : recipe.Planks > 0 ? "planks" : "sticks";
                var cost = material switch { "copper" => recipe.Copper, "stone" => recipe.Stone, "planks" => recipe.Planks, _ => recipe.Sticks };
                var recovered = SkillTiers.SalvageYield(cost, points);
                if (!ChangeCarriedItem(profile, material, recovered, out var changed, out var added) || added != recovered)
                    return $"Make room for the recovered {material} first.";
                return Save(changed.Survival! with { Tools = pack.Tools & ~tool }, $"{recovered} {material}");
            }
            return "That tool cannot be salvaged.";

            string Save(SurvivalPack updated, string receipt) => ReplaceProfile(profile with
            {
                Survival = updated,
                TradeSkills = profile.TradeSkills with { Blacksmithy = TradeSkills.Gain(points) }
            }) ? $"Gear salvaged. Recovered {receipt}." : "The salvage could not be saved.";
        }
    }
}
