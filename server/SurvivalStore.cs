using System.Numerics;
using Lostshard.Protocol;

internal sealed partial class ConstructionStore
{
    private const byte MaterialLimit = 100;
    private const int HarvestRecoveryMs = 45_000;
    private readonly long[] depletedUntil = new long[RockField.Capacity];
    private readonly (int Damage, long LastStrike)[] miningCuts = new (int, long)[RockField.Capacity];

    private static readonly SurvivalPack EmptyPack = new();

    public bool OwnsTool(Guid player, ToolsOwned tool)
    {
        lock (gate)
            return tool != ToolsOwned.None && ((Profile(player).Survival ?? EmptyPack).Tools & tool) != 0;
    }

    public ArmorState ReadArmor(Guid player)
    {
        lock (gate)
            return (Profile(player).Survival ?? EmptyPack).Armor;
    }

    public CombatNotice ToggleArmor(Guid player)
    {
        lock (gate)
        {
            var profile = Profile(player);
            var pack = profile.Survival ?? EmptyPack;
            if (pack.Armor == ArmorState.None)
                return CombatNotice.CraftMissing;
            var armor = pack.Armor == ArmorState.Worn ? ArmorState.Packed : ArmorState.Worn;
            return ReplaceProfile(profile with { Survival = pack with { Armor = armor } })
                ? armor == ArmorState.Worn ? CombatNotice.ArmorEquipped : CombatNotice.ArmorRemoved
                : CombatNotice.TravelSaveFailed;
        }
    }

    public SurvivalStatus ReadSurvival(Guid id, TravelPoint position, long now)
    {
        lock (gate)
        {
            var pack = Profile(id).Survival ?? EmptyPack;
            uint exhausted = 0;
            for (var i = 0; i < 32; i++)
                if (depletedUntil[i] > now || RockField.Find(i) is {} rock && RockSuppressed(rock))
                    exhausted |= 1u << i;
            return new SurvivalStatus(pack.Branches, pack.Stone, pack.Timber, pack.Copper, pack.Iron, pack.Clay,
                pack.Berries, pack.TimberBlocks, pack.StoneBlocks, pack.TerracottaBlocks, pack.Tools, pack.Mining,
                pack.Woodcutting, NearWorkbench(position), exhausted, pack.Doors, pack.Armor, pack.Coal, pack.Chests, pack.Campfires,
                pack.RawMeat, pack.CookedMeat, NearCampfire(position), pack.Stew, pack.Arrows, pack.RawFish, pack.CookedFish, pack.GlassBlocks);
        }
    }

    public CombatNotice Harvest(Guid id, PlayerPose pose, long now, ToolsOwned held)
    {
        lock (gate)
        {
            var point = CombatAim.Eye(pose);
            var forward = CombatAim.Forward(pose);
            HarvestNode? target = null;
            var distance = SurvivalRules.GatherReach;
            foreach (var node in SurvivalRules.Nodes)
            {
                if (node.Kind == ResourceKind.Timber)
                    continue;
                float along;
                if (RockField.Find(node.Index) is { } rock)
                {
                    if(RockSuppressed(rock))continue;
                    along=rock.RayDistance(point.X,point.Y,point.Z,forward.X,forward.Y,forward.Z,distance);
                }
                else
                {
                    var delta = new Vector3(node.X, node.Y + node.AimHeight, node.Z) - point;
                    along=Vector3.Dot(delta,forward);
                    if(along<=.2f || (delta-along*forward).Length()>node.HitRadius)continue;
                }
                if(along>=distance || BlocksSight(point,forward,Math.Max(0,along-.08f)))continue;
                if (modules.Values.Any(m=>ModularBuilding.RayDistance(m,new BuildPoint(point.X,point.Y,point.Z),new BuildPoint(forward.X,forward.Y,forward.Z),along-.04f)<along-.04f))continue;
                target = node;
                distance = along;
            }
            if (target is not { } item)
                return CombatNotice.HarvestMissing;
            if (depletedUntil[item.Index] > now)
                return CombatNotice.HarvestDepleted;

            var profile = Profile(id);
            var pack = profile.Survival ?? EmptyPack;
            var pick = (pack.Tools & held & SurvivalRules.Picks) != 0;
            if (item.Kind is ResourceKind.Stone or ResourceKind.LooseStone or ResourceKind.Coal && !pick)
                return CombatNotice.HarvestNeedPick;
            if (item.Kind == ResourceKind.Copper && (!pick || held == ToolsOwned.WoodenPick))
                return CombatNotice.HarvestNeedStonePick;
            if (item.Kind == ResourceKind.Iron && (!pick || held != ToolsOwned.CopperPick))
                return CombatNotice.HarvestNeedCopperPick;

            const byte cap = MaterialLimit;
            var updated = item.Kind switch
            {
                ResourceKind.Branches when pack.Branches <= cap - 2 => pack with { Branches = (byte)(pack.Branches + 2) },
                ResourceKind.LooseStone when pack.Stone <= cap - 2 => pack with
                {
                    Stone = (byte)(pack.Stone + 2), Mining = (byte)Math.Min(20, pack.Mining + 1)
                },
                ResourceKind.Stone when pack.Stone <= cap - 3 => pack with
                {
                    Stone = (byte)(pack.Stone + 3), Mining = (byte)Math.Min(20, pack.Mining + 1)
                },
                ResourceKind.Coal when pack.Coal <= cap - 2 => pack with
                {
                    Coal = (byte)(pack.Coal + 2), Mining = (byte)Math.Min(20, pack.Mining + 1)
                },
                ResourceKind.Copper when pack.Copper <= cap - 2 => pack with
                {
                    Copper = (byte)(pack.Copper + 2), Mining = (byte)Math.Min(20, pack.Mining + 1)
                },
                ResourceKind.Iron when pack.Iron <= cap - 2 => pack with
                {
                    Iron = (byte)(pack.Iron + 2), Mining = (byte)Math.Min(20, pack.Mining + 1)
                },
                ResourceKind.Clay when pack.Clay <= cap - 2 => pack with { Clay = (byte)(pack.Clay + 2) },
                ResourceKind.Berries when pack.Berries <= cap - 2 => pack with { Berries = (byte)(pack.Berries + 2) },
                _ => null
            };
            if (updated is null)
                return CombatNotice.PackFull;
            var hardness = SurvivalRules.MiningHardness(item.Kind);
            if (hardness > 0)
            {
                var (damage, lastStrike) = miningCuts[item.Index];
                var strength = SurvivalRules.MiningPower(pick ? held : ToolsOwned.None);
                var progress = (now - lastStrike <= 15_000 ? damage : 0) + strength;
                if (progress < hardness)
                {
                    miningCuts[item.Index] = (progress, now);
                    return CombatNotice.MiningChipped;
                }
            }
            if (pick && Random.Shared.NextDouble() < SkillTiers.BonusOreChance(pack.Mining))
                updated = AddMiningBonus(updated, item.Kind);
            if (item.Kind == ResourceKind.Stone)
            {
                var dressed = SkillTiers.BuildingStoneYield(pack.Mining);
                updated = updated with { StoneBlocks = (byte)Math.Min(MaterialLimit, updated.StoneBlocks + dressed) };
            }
            if (!ReplaceProfile(profile with { Survival = updated }))
                return CombatNotice.TravelSaveFailed;

            miningCuts[item.Index] = default;
            depletedUntil[item.Index] = now + HarvestRecoveryMs;
            return CombatNotice.Gathered;
        }
    }

    public ushort[] ReadExhaustedRocks(long now)
    {
        lock(gate)return RockField.Deposits.Where(r=>r.Index>=32 && (depletedUntil[r.Index]>now || RockSuppressed(r))).Select(r=>(ushort)r.Index).ToArray();
    }
    private bool RockActive(int id)=>depletedUntil[id]<=Environment.TickCount64 && RockField.Find(id) is {} rock && !RockSuppressed(rock);
    private bool RockSuppressed(RockDeposit rock)
    {
        // A saved building pad or building keeps already-cleared deposits from respawning inside it.
        if(grades.Any(g=>Math.Abs(rock.X-g.X*.75)<TerrainGrading.Extent+1.8 && Math.Abs(rock.Z-g.Z*.75)<TerrainGrading.Extent+1.8))return true;
        var nearby=modules.Values.Where(m=>Math.Abs(m.X-rock.X)<6&&Math.Abs(m.Z-rock.Z)<6).ToArray();
        var cells=blocks.Values.Where(b=>Math.Abs((b.X+.5)*.75-rock.X)<3&&Math.Abs((b.Z+.5)*.75-rock.Z)<3).ToArray();
        if(nearby.Length==0&&cells.Length==0)return false;
        var hull=RockHull(rock);
        return nearby.Any(m=>ModularBuilding.Hulls(m).Any(h=>hull.Intersects(h.Transform(m)))) || cells.Any(b=>hull.Intersects(ModularBuilding.Box((b.X+.5f)*.75f,(b.Y+.5f)*.75f,(b.Z+.5f)*.75f,.75f,.75f,.75f)));
    }
    private static BuildingHull RockHull(RockDeposit rock)
    {
        var offset=BuildPoint.Rotate(new BuildPoint((rock.MinX+rock.MaxX)*.5f*rock.Scale,0,(rock.MinZ+rock.MaxZ)*.5f*rock.Scale),rock.Yaw);
        return ModularBuilding.Box(rock.X+offset.X,rock.Y+(rock.MinY+rock.MaxY)*.5f*rock.Scale,rock.Z+offset.Z,(rock.MaxX-rock.MinX)*rock.Scale,(rock.MaxY-rock.MinY)*rock.Scale,(rock.MaxZ-rock.MinZ)*rock.Scale,0,rock.Yaw);
    }
    private bool RockBlocks(Vector3 source,Vector3 direction,float distance)=>RockField.Deposits.Any(r=>RockActive(r.Index)&&r.RayDistance(source.X,source.Y,source.Z,direction.X,direction.Y,direction.Z,distance)<distance);

    private static SurvivalPack AddMiningBonus(SurvivalPack pack, ResourceKind kind) => kind switch
    {
        ResourceKind.Stone or ResourceKind.LooseStone when pack.Stone < MaterialLimit =>
            pack with { Stone = (byte)(pack.Stone + 1) },
        ResourceKind.Coal when pack.Coal < MaterialLimit => pack with { Coal = (byte)(pack.Coal + 1) },
        ResourceKind.Copper when pack.Copper < MaterialLimit => pack with { Copper = (byte)(pack.Copper + 1) },
        ResourceKind.Iron when pack.Iron < MaterialLimit => pack with { Iron = (byte)(pack.Iron + 1) },
        _ => pack
    };

    public CombatNotice Craft(Guid id, TravelPoint location, CombatIntent intent)
    {
        lock (gate)
        {
            var profile = Profile(id);
            var pack = profile.Survival ?? EmptyPack;
            var recipe = SurvivalRules.CraftingTool(intent);
            if (recipe.Tool != ToolsOwned.None && (pack.Tools & recipe.Tool) != 0)
                return CombatNotice.CraftAlreadyOwned;
            if (intent == CombatIntent.CraftBrigandine && pack.Armor != ArmorState.None)
                return CombatNotice.CraftAlreadyOwned;
            if ((intent == CombatIntent.CraftCopperPick || intent == CombatIntent.CraftBrigandine) &&
                !NearWorkbench(location))
                return CombatNotice.CraftNeedWorkbench;

            if (intent is CombatIntent.CookMeat or CombatIntent.CookFish && !NearCampfire(location))
                return CombatNotice.CampfireRequired;
            var canMakeTool = recipe.Tool != ToolsOwned.None && pack.Branches >= recipe.Sticks &&
                pack.TimberBlocks >= recipe.Planks && pack.Stone >= recipe.Stone && pack.Copper >= recipe.Copper &&
                (pack.Tools & recipe.Prerequisite) == recipe.Prerequisite;
            SurvivalPack? updated = intent switch
            {
                _ when canMakeTool => pack with
                {
                    Branches = (byte)(pack.Branches - recipe.Sticks), TimberBlocks = (byte)(pack.TimberBlocks - recipe.Planks),
                    Stone = (byte)(pack.Stone - recipe.Stone), Copper = (byte)(pack.Copper - recipe.Copper),
                    Tools = pack.Tools | recipe.Tool
                },
                CombatIntent.CraftBrigandine when pack.Iron >= SurvivalRules.BrigandineIron &&
                    pack.TimberBlocks >= SurvivalRules.BrigandinePlanks => pack with
                    {
                        Iron = (byte)(pack.Iron - SurvivalRules.BrigandineIron),
                        TimberBlocks = (byte)(pack.TimberBlocks - SurvivalRules.BrigandinePlanks),
                        Armor = ArmorState.Packed
                    },
                CombatIntent.CraftSticks when pack.TimberBlocks >= 2 && pack.Branches <= MaterialLimit - 4 =>
                    pack with { TimberBlocks = (byte)(pack.TimberBlocks - 2), Branches = (byte)(pack.Branches + 4) },
                CombatIntent.CraftTimberBlocks when pack.Timber > 0 && pack.TimberBlocks <= MaterialLimit - 4 =>
                    pack with { Timber = (byte)(pack.Timber - 1), TimberBlocks = (byte)(pack.TimberBlocks + 4) },
                CombatIntent.CraftStoneBlocks when pack.Stone > 0 && pack.StoneBlocks <= MaterialLimit - 2 =>
                    pack with { Stone = (byte)(pack.Stone - 1), StoneBlocks = (byte)(pack.StoneBlocks + 2) },
                CombatIntent.CraftCampfire when pack.TimberBlocks >= CampfireBlock.Planks &&
                    pack.Stone >= CampfireBlock.Stones && pack.Campfires < MaterialLimit => pack with
                    {
                        TimberBlocks = (byte)(pack.TimberBlocks - CampfireBlock.Planks),
                        Stone = (byte)(pack.Stone - CampfireBlock.Stones), Campfires = (byte)(pack.Campfires + 1)
                    },
                CombatIntent.CookMeat when pack.RawMeat > 0 && pack.CookedMeat < MaterialLimit =>
                    pack with { RawMeat = (byte)(pack.RawMeat - 1), CookedMeat = (byte)(pack.CookedMeat + 1) },
                CombatIntent.CookFish when pack.RawFish > 0 && pack.CookedFish < MaterialLimit =>
                    pack with { RawFish = (byte)(pack.RawFish - 1), CookedFish = (byte)(pack.CookedFish + 1) },
                CombatIntent.CraftArrows when pack.Branches > 0 && pack.Stone > 0 && profile.Feathers > 0 && pack.Arrows <= MaterialLimit - 4 =>
                    pack with { Branches = (byte)(pack.Branches - 1), Stone = (byte)(pack.Stone - 1), Arrows = (byte)(pack.Arrows + 4) },
                CombatIntent.CraftChest when pack.TimberBlocks >= ChestBlock.PlankCost && pack.Chests < MaterialLimit =>
                    pack with { TimberBlocks = (byte)(pack.TimberBlocks - ChestBlock.PlankCost), Chests = (byte)(pack.Chests + 1) },
                CombatIntent.CraftDoor when pack.TimberBlocks >= 6 && pack.Doors <= MaterialLimit - 3 =>
                    pack with { TimberBlocks = (byte)(pack.TimberBlocks - 6), Doors = (byte)(pack.Doors + 3) },
                CombatIntent.CraftTerracotta when pack.Clay >= 2 && pack.TerracottaBlocks <= MaterialLimit - 3 =>
                    pack with { Clay = (byte)(pack.Clay - 2), TerracottaBlocks = (byte)(pack.TerracottaBlocks + 3) },
                _ => null
            };
            if (updated is null)
                return CombatNotice.CraftMissing;
            var skill = profile.TradeSkills;
            if ((recipe.Tool & (ToolsOwned.StoneAxe | ToolsOwned.StonePick | ToolsOwned.CopperPick | ToolsOwned.StoneSword)) != 0 ||
                intent == CombatIntent.CraftBrigandine)
                skill = skill with { Blacksmithy = TradeSkills.Gain(skill.Blacksmithy) };
            if (intent is CombatIntent.CraftCampfire or CombatIntent.CookMeat or CombatIntent.CookFish)
                skill = skill with { Survivalism = TradeSkills.Gain(skill.Survivalism) };
            if (intent == CombatIntent.CraftArrows)
                profile = profile with { Feathers = (byte)(profile.Feathers - 1) };
            if (!ReplaceProfile(profile with { Survival = updated, TradeSkills = skill }))
                return CombatNotice.TravelSaveFailed;
            return intent switch
            {
                CombatIntent.CookMeat => CombatNotice.MeatCooked,
                CombatIntent.CookFish => CombatNotice.FishCooked,
                _ => CombatNotice.Crafted
            };
        }
    }

    public CombatNotice Eat(Guid id, CombatIntent food)
    {
        lock (gate)
        {
            var profile = Profile(id);
            var pack = profile.Survival ?? EmptyPack;
            var (remaining, notice) = food switch
            {
                CombatIntent.EatCookedMeat when pack.CookedMeat > 0 =>
                    (pack with { CookedMeat = (byte)(pack.CookedMeat - 1) }, CombatNotice.MeatEaten),
                CombatIntent.EatStew when pack.Stew > 0 =>
                    (pack with { Stew = (byte)(pack.Stew - 1) }, CombatNotice.AteStew),
                CombatIntent.EatBerries when pack.Berries > 0 =>
                    (pack with { Berries = (byte)(pack.Berries - 1) }, CombatNotice.AteBerries),
                CombatIntent.EatFish when pack.CookedFish > 0 =>
                    (pack with { CookedFish = (byte)(pack.CookedFish - 1) }, CombatNotice.FishEaten),
                _ => (null, CombatNotice.CraftMissing)
            };
            return remaining is null || ReplaceProfile(profile with { Survival = remaining })
                ? notice : CombatNotice.TravelSaveFailed;
        }
    }

    private static bool NearWorkbench(TravelPoint point) =>
        TownLayout.Near(point.X, point.Y, point.Z, SurvivalRules.WorkbenchX, SurvivalRules.WorkbenchZ, 2.8) ||
        TownLayout.Near(point.X, point.Y, point.Z, OrderOuterWard.ForgeX, OrderOuterWard.ForgeZ, 2.1) ||
        TownLayout.Near(point.X, point.Y, point.Z, TownLayout.AshBenchX, TownLayout.AshBenchZ, 2.8) ||
        ChaosHall.Near(point, ChaosHall.Smith, 1.6f);

    private static byte BlockQuantity(SurvivalPack pack, int material) => material switch
    {
        0 or >=20 and <=27 => pack.TimberBlocks, 1 => pack.StoneBlocks, ChestBlock.Material => pack.Chests,
        CampfireBlock.Material => pack.Campfires, >=13 and <=17 => pack.GlassBlocks, _ => pack.TerracottaBlocks
    };

    private static SurvivalPack WithBlockQuantity(SurvivalPack pack, int material, byte quantity) => material switch
    {
        0 or >=20 and <=27 => pack with { TimberBlocks = quantity }, 1 => pack with { StoneBlocks = quantity },
        ChestBlock.Material => pack with { Chests = quantity },
        CampfireBlock.Material => pack with { Campfires = quantity },
        >=13 and <=17 => pack with { GlassBlocks = quantity },
        _ => pack with { TerracottaBlocks = quantity }
    };

    private sealed record SurvivalPack(byte Branches = 0, byte Stone = 0, byte Timber = 0, byte Copper = 0,
        byte Iron = 0, byte Clay = 0, byte Berries = 0, byte TimberBlocks = 0, byte StoneBlocks = 0,
        byte TerracottaBlocks = 0, ToolsOwned Tools = ToolsOwned.None, byte Mining = 0, byte Woodcutting = 0, byte Doors = 0,
        ArmorState Armor = ArmorState.None, byte Coal = 0, byte Chests = 0,
        byte Campfires = 0, byte RawMeat = 0, byte CookedMeat = 0, byte Stew = 0,
        byte Arrows = 0, byte RawFish = 0, byte CookedFish = 0, byte GlassBlocks = 0);
}
