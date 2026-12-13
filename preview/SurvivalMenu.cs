using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly ModelVisual3D resourceVisual = new();
    private readonly TextBlock survivalHud = new()
    {
        HorizontalAlignment = HorizontalAlignment.Right,
        VerticalAlignment = VerticalAlignment.Bottom,
        Margin = new Thickness(17, 0, 17, 56),
        Padding = new Thickness(8, 5, 8, 5),
        Background = Brush("#D017262B"),
        Foreground = Brush("#E8F3EF"),
        TextAlignment = TextAlignment.Right,
        Visibility = Visibility.Collapsed,
        IsHitTestVisible = false
    };

    private SurvivalStatus survivalStatus;
    private readonly Model3D stonePick = ToolModel(axe: false, "#98A8AD");
    private readonly Model3D copperPick = ToolModel(axe: false, "#CA8055");
    private readonly Model3D stoneAxe = ToolModel(axe: true, "#9DAAAF");
    private double harvestSwing;
    private Model3D? harvestTool;
    private uint? drawnResources;
    private bool craftingMenu;
    private string craftNotice = "";
    private string recipeSearch = "";
    private int recipeCategory;
    private int recipePage;
    private TextBox? recipeSearchInput;
    private TextBlock? recipeStatusText;

    private void ClearSurvival()
    {
        survivalStatus = default;
        survivalReady = false;
        drawnResources = null;
        craftingMenu = false;
        craftNotice = "";
        survivalHud.Visibility = Visibility.Collapsed;
        resourceVisual.Content = null;
        harvestSwing = 0;
        harvestTool = null;
    }

    private void ToggleCrafting()
    {
        if (inventoryOpen && craftingMenu)
        {
            ToggleInventory();
            return;
        }
        if (!inventoryOpen)
            ToggleInventory();
        OpenCraftingFromInventory();
    }

    private void OpenCraftingFromInventory()
    {
        clanMenu = clanSocialOpen = false;
        skillsOpen = plotManagement = false;
        inventoryPanel.Width = 440;
        travelMenu = marketMenu = bankMenu = false;
        craftingMenu = true;
        DrawCrafting();
    }

    private void DrawCrafting()
    {
        inventoryPanel.Child = CreateRecipeList(compact: false);
    }

    private StackPanel CreateRecipeList(bool compact)
    {
        var controls = new StackPanel();
        controls.Children.Add(Label("Crafting", compact ? 16 : 23, "#F2E2B4"));
        var pack = survivalStatus;
        if (!compact)
        {
            controls.Children.Add(Label($"Sticks {pack.Branches}  •  Stone {pack.Stone}  •  Timber {pack.Timber}", 13, "#E8F3EF"));
            controls.Children.Add(Label($"Copper {pack.Copper}  •  Iron {pack.Iron}  •  Clay {pack.Clay}", 13, "#E8F3EF"));
        }
        var recipes = new StackPanel();
        var choices = new List<Button>();
        var noRecipes = Label("No recipes match this search.", 12, "#BCCAD1");
        var search = new TextBox
        {
            Text = recipeSearch, Margin = new Thickness(0, 4, 0, 4), ToolTip = "Search recipes",
            Padding = new Thickness(6), Foreground = Brush("#F3EBDD"), Background = Brush("#252831"),
            BorderBrush = Brush("#6D6257"), CaretBrush = Brush("#F3EBDD")
        };
        recipeSearchInput = search;
        var pager = new MenuPager("recipe", recipePage);
        System.Windows.Automation.AutomationProperties.SetName(search, "Search recipes");
        var filters = new WrapPanel { Margin = new Thickness(0, 0, 0, 5) };
        var categories = new[] { "All", "Tools", "Weapons", "Materials", "Building", "Armor", "Food" };
        for (var i = 0; i < categories.Length; i++)
        {
            var index = i;
            var tab = GameButton(categories[i]);
            tab.FontSize = 11;
            tab.MinHeight = 23;
            tab.Click += (_, _) =>
            {
                recipeCategory = index;
                Filter(true);
            };
            filters.Children.Add(tab);
        }
        controls.Children.Add(Label("Search recipes", 11, "#CDE4D9"));
        controls.Children.Add(search);
        controls.Children.Add(filters);
        AddRecipe("4 wooden planks", "1 timber", CombatIntent.CraftTimberBlocks,
            pack.Timber > 0 && pack.TimberBlocks <= 96);
        AddRecipe("4 sticks", "2 planks", CombatIntent.CraftSticks,
            pack.TimberBlocks >= 2 && pack.Branches <= 96);
        foreach (var recipe in SurvivalRules.ToolRecipes)
        {
            var costs = new List<string> { recipe.Sticks == 1 ? "1 stick" : $"{recipe.Sticks} sticks" };
            if (recipe.Planks > 0)
                costs.Add($"{recipe.Planks} planks");
            if (recipe.Stone > 0)
                costs.Add($"{recipe.Stone} stone");
            if (recipe.Copper > 0)
                costs.Add($"{recipe.Copper} copper");
            var ready = pack.Branches >= recipe.Sticks && pack.TimberBlocks >= recipe.Planks &&
                pack.Stone >= recipe.Stone && pack.Copper >= recipe.Copper &&
                (pack.Tools & recipe.Prerequisite) == recipe.Prerequisite;
            if (recipe.Tool == ToolsOwned.CopperPick && !pack.NearWorkbench)
                costs = ["at a town workbench"];
            AddRecipe(recipe.Name, string.Join(", ", costs), recipe.Intent,
                ready && (recipe.Tool != ToolsOwned.CopperPick || pack.NearWorkbench), recipe.Tool);
        }
        AddRecipe("4 arrows", "1 stick, 1 stone, 1 feather", CombatIntent.CraftArrows,
            pack.Branches > 0 && pack.Stone > 0 && huntStatus.Feathers > 0 && pack.Arrows <= 96);
        AddRecipe("Iron brigandine", $"{SurvivalRules.BrigandineIron} iron, {SurvivalRules.BrigandinePlanks} planks, workbench",
            CombatIntent.CraftBrigandine, pack.NearWorkbench && pack.Iron >= SurvivalRules.BrigandineIron &&
                pack.TimberBlocks >= SurvivalRules.BrigandinePlanks);
        AddRecipe("Campfire", $"{CampfireBlock.Planks} planks, {CampfireBlock.Stones} stone", CombatIntent.CraftCampfire,
            pack.TimberBlocks >= CampfireBlock.Planks && pack.Stone >= CampfireBlock.Stones);
        AddRecipe("Cook meat", pack.NearCampfire ? "1 raw meat" : "at a campfire", CombatIntent.CookMeat,
            pack.NearCampfire && pack.RawMeat > 0);
        AddRecipe("Cook fish", pack.NearCampfire ? "1 raw fish" : "at a campfire", CombatIntent.CookFish,
            pack.NearCampfire && pack.RawFish > 0);
        AddRecipe("Storage chest", $"{ChestBlock.PlankCost} planks", CombatIntent.CraftChest,
            pack.TimberBlocks >= ChestBlock.PlankCost && pack.Chests < ChestBlock.CapacityPerItem);
        AddRecipe("3 wooden doors", "6 planks", CombatIntent.CraftDoor, pack.TimberBlocks >= 6 && pack.Doors <= 97);
        AddRecipe("2 stone blocks", "1 stone", CombatIntent.CraftStoneBlocks, pack.Stone > 0);
        AddRecipe("3 terracotta blocks", "2 clay", CombatIntent.CraftTerracotta, pack.Clay >= 2);
        controls.Children.Add(recipes);
        controls.Children.Add(noRecipes);
        pager.Margin = new Thickness(0, 7, 0, 0);
        controls.Children.Add(pager);
        pager.PageChanged += () => Filter(false);
        search.TextChanged += (_, _) => { recipeSearch = search.Text; Filter(true); };
        Filter(false);

        void Filter(bool reset)
        {
            foreach (Button tab in filters.Children)
                tab.BorderBrush = Brush(filters.Children.IndexOf(tab) == recipeCategory ? "#E3C184" : "#565451");
            var matching = choices.Where(recipe => (recipeCategory == 0 || recipe.Tag is int group && group == recipeCategory) &&
                    ((string)recipe.Content).Contains(recipeSearch.Trim(), StringComparison.OrdinalIgnoreCase))
                .ToArray();
            var size = compact ? 4 : 5;
            var start = pager.Start(matching.Length, size, reset);
            recipePage = pager.Page;
            recipes.Children.Clear();
            foreach (var recipe in matching.Skip(start).Take(size))
                recipes.Children.Add(recipe);
            noRecipes.Visibility = matching.Length > 0 ? Visibility.Collapsed : Visibility.Visible;
        }

        var status = Label(craftNotice, 13, "#FFD597");
        recipeStatusText = status;
        status.TextWrapping = TextWrapping.Wrap;
        controls.Children.Add(status);
        if (!compact)
            AddInventoryAction(controls, "Back to inventory", () =>
            {
                craftingMenu = false;
                UpdateInventory();
            });
        return controls;

        void AddRecipe(string name, string requirements, CombatIntent intent, bool ready, ToolsOwned tool = ToolsOwned.None)
        {
            var armor = intent == CombatIntent.CraftBrigandine;
            var owned = armor ? pack.Armor != ArmorState.None : tool != ToolsOwned.None && (pack.Tools & tool) != 0;
            var button = new Button
            {
                Template = gameButtonTemplate, ContentTemplate = (DataTemplate)FindResource("WrappedButtonText"),
                Foreground = Brush("#F0E9D8"),
                Background = Brush("#2C3237"), BorderBrush = Brush("#62594C"),
                Tag = intent is CombatIntent.CookMeat or CombatIntent.CookFish ? 6 : armor ? 5 :
                    intent == CombatIntent.CraftArrows ? 2 : tool == ToolsOwned.None
                    ? intent is CombatIntent.CraftTimberBlocks or CombatIntent.CraftSticks ? 3 : 4
                    : tool is ToolsOwned.StoneSword or ToolsOwned.WoodenSword or ToolsOwned.Bow ? 2 : 1,
                Content = owned ? $"{name}  •  Owned" : $"{name}  •  {requirements}",
                IsEnabled = ready && !owned,
                Padding = new Thickness(4),
                Margin = new Thickness(0, 4, 0, 0), MaxHeight = 44
            };
            button.Click += (_, _) => QueueCombat(intent);
            button.ToolTip = $"{name}: {requirements}";
            choices.Add(button);
        }
    }

    private bool repeatingMining;
    private long nextMiningSwing;

    private void RepeatMining()
    {
        if (!repeatingMining)
            return;
        if (System.Windows.Input.Mouse.LeftButton != System.Windows.Input.MouseButtonState.Pressed)
        {
            repeatingMining = false;
            return;
        }
        if (AimResource() is { } node && SurvivalRules.MiningHardness(node.Kind) > 0 &&
            (survivalStatus.Exhausted & (1u << node.Index)) == 0)
            QueueHarvest();
    }

    private void QueueHarvest()
    {
        if (!networked || pendingCombatIntent != CombatIntent.None || AimResource() is not { } target)
            return;

        if (NeedsPick(target.Kind) && (SelectedTool & SurvivalRules.Picks) == 0)
        {
            ShowCommandNotice("Equip a wooden pickaxe or better to mine stone.");
            return;
        }

        if (SurvivalRules.MiningHardness(target.Kind) > 0)
        {
            var now = Environment.TickCount64;
            if (now < nextMiningSwing)
                return;
            nextMiningSwing = now + 500;
        }
        BeginHarvestAnimation();
        QueueCombat(CombatIntent.Harvest, SelectedTool.ToString());
    }

    private static bool NeedsPick(ResourceKind kind) =>
        kind is ResourceKind.LooseStone or ResourceKind.Stone or ResourceKind.Copper or ResourceKind.Iron or ResourceKind.Coal;

    private void BeginHarvestAnimation()
    {
        harvestTool = SelectedTool switch
        {
            ToolsOwned.CopperPick => copperPick,
            ToolsOwned.StonePick => stonePick,
            ToolsOwned.WoodenPick => woodenPick,
            _ => bareHand
        };
        harvestSwing = 0.48;
    }

    private static Model3D ToolModel(bool axe, string metal)
    {
        var blocks = new Blocks();
        var details = new Shapes();
        blocks.Box(-0.045, -0.40, -0.045, 0.09, 0.85, 0.09, "#805C42");
        blocks.Box(-0.074, 0.26, -0.068, 0.15, 0.14, 0.14, "#AE8861");
        if (axe)
        {
            blocks.Box(-0.060, 0.29, -0.12, 0.12, 0.15, 0.23, "#858F92");
            var neckLow = new Point3D(0.057, 0.29, 0.03);
            var neckHigh = new Point3D(0.057, 0.44, 0.03);
            var edgeLow = new Point3D(0, 0.17, 0.31);
            var edgeMid = new Point3D(0, 0.33, 0.37);
            var edgeHigh = new Point3D(0, 0.52, 0.31);
            for (var side = -1; side <= 1; side += 2)
            {
                var low = new Point3D(side * neckLow.X, neckLow.Y, neckLow.Z);
                var high = new Point3D(side * neckHigh.X, neckHigh.Y, neckHigh.Z);
                var cheek = new Point3D(side * 0.055, 0.35, 0.233);
                details.Triangle(low, cheek, high, metal);
                details.Triangle(high, cheek, edgeHigh, metal);
                details.Triangle(cheek, edgeMid, edgeHigh, "#CFD7D3");
                details.Triangle(cheek, edgeLow, edgeMid, "#BBCBC9");
                details.Triangle(cheek, low, edgeLow, metal);
            }
        }
        else
        {
            blocks.Box(-0.30, 0.33, -0.052, 0.60, 0.085, 0.104, metal);
            details.Form(-0.33, 0.20, 0, 0.11, 0.24, 0.052, metal, 5);
            details.Form(0.33, 0.20, 0, 0.11, 0.24, 0.052, metal, 5);
        }
        var group = new Model3DGroup { Children = { blocks.Build(), details.Build() } };
        group.Freeze();
        return group;
    }

    private void PresentSurvival(SurvivalStatus status, CombatNotice notice)
    {
        var countsChanged = survivalStatus != status;
        var buildingStone = status.StoneBlocks - survivalStatus.StoneBlocks;
        survivalStatus = status;
        survivalReady = true;
        if (countsChanged)
        {
            RefreshHotbar();
            if (travelMenu && spellbookPage)
                DrawSpellbook();
        }
        if (drawnResources != status.Exhausted)
        {
            drawnResources = status.Exhausted;
            resourceVisual.Content = DrawResources(status.Exhausted);
        }

        var message = notice switch
        {
            CombatNotice.Gathered when buildingStone > 0 => $"Recovered {buildingStone} building stone from the outcrop.",
            CombatNotice.Gathered => "Materials added to pack.",
            CombatNotice.Crafted => "Crafted.",
            CombatNotice.MeatCooked => "Cooked meat added to your pack.",
            CombatNotice.FishCooked => "Cooked fish added to your pack.",
            CombatNotice.CampfireRequired => "Stand beside an accessible campfire.",
            CombatNotice.CraftMissing => "Missing materials or pack space.",
            CombatNotice.CraftNeedWorkbench => "Move closer to a town workbench.",
            CombatNotice.CraftAlreadyOwned => "You already own that item.",
            CombatNotice.TravelSaveFailed => "The server could not save.",
            _ => ""
        };
        if (message.Length > 0)
        {
            craftNotice = message;
            if (recipeStatusText is { } label && label.IsVisible)
                label.Text = message;
        }
        if (craftingMenu && (countsChanged || message.Length > 0))
            DrawCrafting();
        if (countsChanged)
            RefreshOpenPack();
    }

    private HarvestNode? AimResource()
    {
        var eye = CombatEye();
        var look = LookDirection();
        var reach = (double)SurvivalRules.GatherReach;
        HarvestNode? nearest = null;
        foreach (var node in SurvivalRules.Nodes)
        {
            if (node.Kind == ResourceKind.Timber)
                continue;
            var delta = new Point3D(node.X, node.Y + node.AimHeight, node.Z) - eye;
            var along = Vector3D.DotProduct(delta, look);
            if (along <= 0.2 || along >= reach || (delta - along * look).Length > node.HitRadius ||
                !GatheringSightClear(eye, look, along))
                continue;
            nearest = node;
            reach = along;
        }
        return nearest;
    }

    private void UpdateSurvivalHud()
    {
        if (!networked)
            return;
        var target = AimResource();
        var label = target is { } node
            ? (survivalStatus.Exhausted & (1u << node.Index)) != 0 ? $"{SurvivalRules.ResourceName(node.Kind)} recovering"
                : node.Kind switch
                {
                    ResourceKind.Stone when SkillTiers.BuildingStoneYield(survivalStatus.Mining) > 0 =>
                        "Left click with pickaxe  •  Building stone outcrop",
                    ResourceKind.Stone or ResourceKind.LooseStone or ResourceKind.Coal => $"Left click with pickaxe  •  {SurvivalRules.ResourceName(node.Kind)}",
                    ResourceKind.Copper => "Left click with stone pickaxe  •  Copper vein",
                    ResourceKind.Iron => "Left click with copper pickaxe  •  Iron vein",
                    _ => $"G Gather  •  {SurvivalRules.ResourceName(node.Kind)}"
                }
            : "G Gather  •  C Craft  •  H Eat";
        var aimedTree = AimTree();
        if (aimedTree is { } tree)
        {
            var state = treeStates.GetValueOrDefault(tree.Tree.Id);
            var amount = tree.Upper ? state.Upper : state.Lower;
            var section = tree.Upper ? "upper trunk" : "trunk base";
            var action = SelectedTool is ToolsOwned.WoodenAxe or ToolsOwned.StoneAxe ? "Chop" : "Punch";
            label = $"{action}  •  {section}  {amount}/{ForestRules.ChopStrength}";
        }
        if (TimberInReach)
            label += "\nE Collect timber";
        var aimedDoor = AimDoor();
        if (aimedDoor is { } door)
            label += DoorBlock.IsOpen(placed[door]) ? "\nE Close door" : "\nE Open door";
        if (bankStatus.Purse is { } bag &&
            (new Point3D(bag.X, bag.Y, bag.Z) - position).Length <= 2.4)
            label += "\nE Recover belongings";
        var chest = AimChest();
        if (chest.HasValue)
            label += "\nE Open storage chest";
        var cooking = survivalStatus.NearCampfire && AimCampfire();
        if (cooking)
            label += "\nE Cook at campfire";
        survivalHud.Text = buildMode && IsBuildingBlockSelected
            ? $"{label}\n{ItemName(quickSlots[activeSlot].Item)} × {survivalStatus.MaterialCount(equippedMaterial)}"
            : label;
        survivalHud.Visibility = target.HasValue || aimedTree.HasValue || TimberInReach || aimedDoor.HasValue ||
            chest.HasValue || cooking || bankStatus.Purse.HasValue ? Visibility.Visible : Visibility.Collapsed;
    }

    private static Model3D DrawResources(uint depleted)
    {
        var nodes = new Shapes();
        foreach (var item in SurvivalRules.Nodes)
        {
            if (item.Kind == ResourceKind.Timber)
                continue;
            var x = item.X;
            var y = item.Y;
            var z = item.Z;
            var used = (depleted & (1u << item.Index)) != 0;
            if (used)
            {
                nodes.Form(x, y - 0.03, z, 0.37, 0.08, 0.36, "#977A5E", 6);
                continue;
            }

            if (item.Kind == ResourceKind.Branches)
            {
                nodes.Form(x, y - 0.06, z, 0.36, 0.34, 0.38, "#855D46", 7);
                nodes.Form(x, y + 0.18, z + 0.09, 0.26, 0.27, 0.25, "#C39967", 7);
                continue;
            }

            if (item.Kind == ResourceKind.Berries)
            {
                nodes.Form(x, y - 0.03, z, 0.59, 0.67, 0.48, "#609557", 7);
                for (var berry = -1; berry <= 1; berry++)
                    nodes.Form(x + 0.24 * berry, y + 0.31 + 0.03 * berry, z + 0.35, 0.073, 0.14, 0.075, "#BF4F66", 6);
                continue;
            }

            var loose = item.Kind is ResourceKind.LooseStone or ResourceKind.Clay;
            var shade = item.Kind == ResourceKind.Clay ? "#A26758" : "#84959A";
            nodes.Form(x, y - 0.05, z, loose ? 0.45 : 0.76, loose ? 0.48 : 0.92, 0.49, shade, 8);
            var detail = item.Kind == ResourceKind.Copper ? "#C7784C" :
                item.Kind == ResourceKind.Iron ? "#D9C0AA" : item.Kind == ResourceKind.Coal ? "#423C4B" : "#9FACAB";
            for (var chip = -1; chip <= 1; chip++)
                nodes.Form(x + chip * 0.22, y + (loose ? 0.18 : 0.46), z + (chip % 2 == 0 ? 0.29 : -0.3),
                    0.16, 0.28, 0.16, detail, 5);
        }
        return nodes.Build();
    }

    private void SetGatherCamera(int node, int frame, int start, int finish, double x, double z)
    {
        var left = finish - frame + 1;
        var tx = position.X + (x - position.X) / left;
        var tz = position.Z + (z - position.Z) / left;
        position = new Point3D(tx, GroundAt(tx, tz), tz);
        LookAtResource(node);
    }

    private void LookAtResource(int node)
    {
        var item = SurvivalRules.Nodes[node];
        var delta = new Point3D(item.X, item.Y + item.AimHeight, item.Z) - CombatEye();
        yaw = Math.Atan2(delta.X, delta.Z);
        pitch = Math.Atan2(delta.Y, Math.Sqrt(delta.X * delta.X + delta.Z * delta.Z));
    }
}
