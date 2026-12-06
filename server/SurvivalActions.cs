using Lostshard.Protocol;

internal sealed partial class PresenceRoster
{
    private void ProcessSurvival(Fighter fighter, CombatIntent intent, long now, string text)
    {
        if (intent == CombatIntent.LootTree)
        {
            fighter.Notice = construction.LootTree(fighter.PublicId, fighter.Pose, now);
            return;
        }
        if (intent is CombatIntent.Harvest or CombatIntent.ChopTree)
        {
            if (fighter.NextHarvest > now)
                return;
            fighter.NextHarvest = now + 450;
            fighter.Notice = intent == CombatIntent.ChopTree
                ? construction.ChopTree(fighter.PublicId, fighter.Pose, now, SurvivalRules.ReadTool(text))
                : construction.Harvest(fighter.PublicId, fighter.Pose, now, SurvivalRules.ReadTool(text));
            return;
        }
        if (intent == CombatIntent.ToggleArmor)
        {
            fighter.Notice = construction.ToggleArmor(fighter.PublicId);
            return;
        }
        if (intent is CombatIntent.EatBerries or CombatIntent.EatCookedMeat or CombatIntent.EatStew or CombatIntent.EatFish)
        {
            if (fighter.Health >= 100 && fighter.Stamina >= 100)
            {
                fighter.Notice = CombatNotice.FoodNotNeeded;
                return;
            }
            fighter.Notice = construction.Eat(fighter.PublicId, intent);
            var (health, stamina) = fighter.Notice switch
            {
                CombatNotice.AteBerries => (9, 30),
                CombatNotice.MeatEaten => (CampfireBlock.CookedHealth, CampfireBlock.CookedStamina),
                CombatNotice.AteStew => (SurvivalRules.StewHealth, SurvivalRules.StewStamina),
                CombatNotice.FishEaten => (13, 23),
                _ => (0, 0)
            };
            fighter.Health = Math.Min(100, fighter.Health + health);
            fighter.Stamina = Math.Min(100, fighter.Stamina + stamina);
            return;
        }
        fighter.Notice = construction.Craft(fighter.PublicId, Location(fighter.Pose), intent);
    }
}
