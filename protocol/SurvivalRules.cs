namespace Lostshard.Protocol;

[Flags]
public enum ToolsOwned : ushort
{
    None = 0, StoneAxe = 1, StonePick = 2, CopperPick = 4, WoodenAxe = 8, WoodenPick = 16,
    WoodenSword = 32, StoneSword = 64, Bow = 128, FishingRod = 256
}

public enum ArmorState : byte { None, Packed, Worn }

public readonly record struct ToolRecipe(CombatIntent Intent, ToolsOwned Tool, string Name, byte Sticks,
    byte Planks = 0, byte Stone = 0, byte Copper = 0, ToolsOwned Prerequisite = ToolsOwned.None);
public enum ResourceKind : byte { Branches, LooseStone, Timber, Stone, Copper, Iron, Clay, Berries, Coal }

public readonly record struct HarvestNode(int Index, ResourceKind Kind, float X, float Z)
{
    public float Y => (float)WorldTerrain.GroundAt(X, Z);
    public float AimHeight => Kind == ResourceKind.Timber ? 0.9f : 0.42f;
    public float HitRadius => Kind == ResourceKind.Timber ? 0.92f : 0.72f;
}

public readonly record struct SurvivalStatus(byte Branches, byte Stone, byte Timber, byte Copper, byte Iron,
    byte Clay, byte Berries, byte TimberBlocks, byte StoneBlocks, byte TerracottaBlocks,
    ToolsOwned Tools, byte Mining, byte Woodcutting, bool NearWorkbench, uint Exhausted, byte Doors = 0, ArmorState Armor = ArmorState.None, byte Coal = 0, byte Chests = 0,
    byte Campfires = 0, byte RawMeat = 0, byte CookedMeat = 0, bool NearCampfire = false, byte Stew = 0,
    byte Arrows = 0, byte RawFish = 0, byte CookedFish = 0, byte GlassBlocks = 0)
{
    public int MaterialCount(int material) => material switch
    {
        0 => TimberBlocks, 1 => StoneBlocks, 2 => TerracottaBlocks, DoorBlock.FirstMaterial => Doors,
        ChestBlock.Material => Chests, CampfireBlock.Material => Campfires, WorldBlock.GlassMaterial => GlassBlocks, _ => 0
    };
}

public static class SurvivalRules
{
    public const int BrigandineIron = 4, BrigandinePlanks = 2;
    public const int StewHealth = 16, StewStamina = 26;
    public static int MitigatePhysicalDamage(int damage) => Math.Max(1, (damage * 4 + 2) / 5);

    public const float WorkbenchX = 0.75f, WorkbenchZ = 17.85f;
    public const float GatherReach = 4.5f;

    public static int MiningHardness(ResourceKind kind) => kind switch
    {
        ResourceKind.LooseStone or ResourceKind.Stone or ResourceKind.Coal => 6,
        ResourceKind.Copper => 8,
        ResourceKind.Iron => 10,
        ResourceKind.Clay => 5,
        _ => 0
    };
    public static int MiningPower(ToolsOwned tool) => tool switch
    {
        ToolsOwned.WoodenPick => 2,
        ToolsOwned.StonePick => 3,
        ToolsOwned.CopperPick => 4,
        _ => 1
    };
    public const ToolsOwned Picks = ToolsOwned.WoodenPick | ToolsOwned.StonePick | ToolsOwned.CopperPick;
    public static ReadOnlySpan<ToolRecipe> ToolRecipes => toolRecipes;
    private static readonly ToolRecipe[] toolRecipes =
    [
        new(CombatIntent.CraftWoodenAxe, ToolsOwned.WoodenAxe, "Wooden axe", 2, Planks: 3),
        new(CombatIntent.CraftWoodenPick, ToolsOwned.WoodenPick, "Wooden pickaxe", 2, Planks: 3),
        new(CombatIntent.CraftWoodenSword, ToolsOwned.WoodenSword, "Wooden sword", 1, Planks: 2),
        new(CombatIntent.CraftBow, ToolsOwned.Bow, "Bow", 3, Planks: 2),
        new(CombatIntent.CraftFishingRod, ToolsOwned.FishingRod, "Fishing rod", 2, Planks: 1),
        new(CombatIntent.CraftStoneAxe, ToolsOwned.StoneAxe, "Stone axe", 2, Stone: 3),
        new(CombatIntent.CraftStonePick, ToolsOwned.StonePick, "Stone pickaxe", 2, Stone: 3),
        new(CombatIntent.CraftStoneSword, ToolsOwned.StoneSword, "Stone sword", 1, Stone: 2),
        new(CombatIntent.CraftCopperPick, ToolsOwned.CopperPick, "Copper pickaxe", 1, Copper: 2,
            Prerequisite: ToolsOwned.StonePick)
    ];

    public static ToolsOwned ReadTool(string tool) =>
        Enum.TryParse<ToolsOwned>(tool, out var held) && Enum.IsDefined(held) ? held : ToolsOwned.None;

    public static ToolRecipe CraftingTool(CombatIntent intent)
    {
        foreach (var recipe in ToolRecipes)
            if (recipe.Intent == intent)
                return recipe;
        return default;
    }
    public static ReadOnlySpan<HarvestNode> Nodes => allNodes;
    private static HarvestNode[] MakeNodes()
    {
        // Legacy 0-31 identifiers stay fixed for existing resources and old depletion bits.
        var result=new List<HarvestNode>();
        foreach(var node in nodes)
            if(MiningHardness(node.Kind)==0||RockField.Find(node.Index)!=null)result.Add(node);
        foreach(var rock in RockField.Deposits)
            if(rock.Index>=32)result.Add(new HarvestNode(rock.Index,(ResourceKind)rock.Kind,rock.X,rock.Z));
        return result.ToArray();
    }
    private static readonly HarvestNode[] nodes =
    [
        new(0, ResourceKind.Branches, 47, -7), new(1, ResourceKind.LooseStone, 49, -6),
        new(2, ResourceKind.Berries, 47, -10), new(3, ResourceKind.Timber, -5.7f, 15.2f),
        new(4, ResourceKind.Stone, 52, -7), new(5, ResourceKind.Copper, 57, -10),
        new(6, ResourceKind.Iron, 63, -13), new(7, ResourceKind.Clay, 52, -12),
        new(8, ResourceKind.Branches, -49, 7), new(9, ResourceKind.LooseStone, -50, 10),
        new(10, ResourceKind.Timber, -9.4f, 8.5f), new(11, ResourceKind.Stone, -54, 8),
        new(12, ResourceKind.Copper, -59, 11), new(13, ResourceKind.Berries, -51, 5),
        new(14, ResourceKind.Branches, 29, -17), new(15, ResourceKind.LooseStone, 31.4f, -18),
        new(16, ResourceKind.Timber, 33, -20), new(17, ResourceKind.Stone, 36, -22),
        new(18, ResourceKind.Copper, 39, -22), new(19, ResourceKind.Iron, 43, -25),
        new(20, ResourceKind.Berries, 32, -19), new(21, ResourceKind.Clay, -48, -8),
        new(22, ResourceKind.Stone, -56, 42), new(23, ResourceKind.Copper, -60, 46),
        new(24, ResourceKind.Iron, -64, 49), new(25, ResourceKind.Timber, -30, 22),
        new(26, ResourceKind.Berries, -50, 38), new(27, ResourceKind.Branches, 49, 16),
        new(28, ResourceKind.LooseStone, 51, 18),
        new(29, ResourceKind.Coal, 55, -5), new(30, ResourceKind.Coal, -55, 4),
        new(31, ResourceKind.Coal, 36.0f, -17.1f)
    ];

    private static readonly HarvestNode[] allNodes = MakeNodes();

    public static string ResourceName(ResourceKind kind) => kind switch
    {
        ResourceKind.LooseStone => "Loose stone",
        ResourceKind.Coal => "Coal seam",
        ResourceKind.Copper => "Copper vein",
        ResourceKind.Iron => "Iron vein",
        ResourceKind.Timber => "Fallen ash",
        _ => kind.ToString()
    };
}
