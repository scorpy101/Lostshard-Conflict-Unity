using System.IO;
using Lostshard.Protocol;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private const double BlockSize = WorldBlock.CellSize;
    private const double BlockReach = 5;
    private const int MaxLocalBlocks = 8000;
    private static readonly (string Name, string Color)[] materials =
        [("Wooden planks", "#B28A63"), ("Willow stone", "#98A3B4"), ("Terracotta", "#BC6959"), ("Wooden door", "#B28A63")];
    private static readonly string SavePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "LostshardStandalone", "willowbank-construction.json");

    private readonly Dictionary<Cell, int> placed = [];
    private readonly ModelVisual3D construction = new();
    private readonly TextBlock aimMarker = new()
    {
        Text = "+",
        FontSize = 25,
        Foreground = Brush("#FFFFFF"),
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        IsHitTestVisible = false,
        Visibility = Visibility.Collapsed
    };
    private readonly Border inventoryPanel = new()
    {
        Width = 308,
        Padding = new Thickness(16),
        Background = Brush("#FF20252D"),
        BorderBrush = Brush("#82735D"), BorderThickness = new Thickness(2),
        CornerRadius = new CornerRadius(4),
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        Visibility = Visibility.Collapsed
    };
    private bool inventoryOpen;
    private bool saveConstruction;
    private bool plotManagement;
    private int equippedMaterial;

    private void ToggleInventory()
    {
        inventoryOpen = !inventoryOpen;
        pickedItem = Item.Empty;
        inventoryPanel.Visibility = inventoryOpen ? Visibility.Visible : Visibility.Collapsed;
        Cursor = inventoryOpen ? Cursors.Arrow : Cursors.None;
        mouseCentered = false;
        if (inventoryOpen)
            UpdateInventory();
        else
        {
            travelMenu = spellbookPage = false;
            marketMenu = false;
            craftingMenu = false;
            bankMenu = false;
            clanMenu = false;
            clanSocialOpen = false;
            openChest = null;
            mapOpen = false;
            skillsOpen = operatorMenuOpen = false;
            inventoryPanel.Width = 308;
        }
        ViewPlayer();
    }

    private void UpdateInventory()
    {
        if (openChest.HasValue || mapOpen)
            return;
        if (inventoryDrag)
        {
            refreshAfterDrop = true;
            return;
        }
        plotManagement = false;
        skillsOpen = operatorMenuOpen = false;
        inventoryPanel.Width = 744;
        var controls = new StackPanel();
        var navigation = new System.Windows.Controls.Primitives.UniformGrid { Columns = networked ? 5 : 1 };

        if (networked)
        {
            AddInventoryAction(navigation, "Skills", OpenSkills);
            AddInventoryAction(navigation, "Spellbook", OpenSpellbook);
            AddInventoryAction(navigation, "Marks", OpenTravelFromInventory);
            AddInventoryAction(navigation, "Vendor", OpenMarketFromInventory);
            AddInventoryAction(navigation, "Bank", OpenBankFromInventory);
        }
        else
        {
            AddInventoryAction(navigation, "Settings", OpenSettings);
        }
        controls.Children.Add(navigation);
        controls.Children.Add(Label("Inventory", 23, "#F2E2B4"));
        if (survivalStatus.Armor != ArmorState.None)
        {
            var action = survivalStatus.Armor == ArmorState.Worn ? "Remove iron brigandine" : "Equip iron brigandine";
            AddInventoryAction(controls, action, () => QueueCombat(CombatIntent.ToggleArmor));
            controls.Children.Add(Label("Iron brigandine absorbs some physical damage.", 11, "#CDE4D9"));
        }
        var shelves = new Grid();
        shelves.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(networked ? 2 : 1, GridUnitType.Star) });
        if (networked)
            shelves.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.25, GridUnitType.Star) });
        var pack = new StackPanel();
        pack.Children.Add(BuildItemGrid());
        pack.Children.Add(Label("Hotbar", 14, "#E4D5BD"));
        pack.Children.Add(BuildHotbarEditor());
        shelves.Children.Add(pack);
        if (networked)
        {
            var recipes = new Border
            {
                Padding = new Thickness(12, 0, 0, 0),
                Child = CreateRecipeList(compact: true),
                BorderBrush = Brush("#48625D"),
                BorderThickness = new Thickness(1, 0, 0, 0),
                Margin = new Thickness(8, 0, 0, 0)
            };
            Grid.SetColumn(recipes, 1);
            shelves.Children.Add(recipes);
        }
        controls.Children.Add(shelves);

        if (networked)
        {
            var utilities = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2 };
            AddInventoryAction(utilities, "Land claim", OpenPlotManagement);
            AddInventoryAction(utilities, "Clan", OpenClanFromInventory);
            if (isOperator)
                AddInventoryAction(utilities, "Operator", OpenOperatorMenu);
            controls.Children.Add(utilities);
            if (huntStatus.LightScrolls > 0 && !huntStatus.KnowsLight)
                AddInventoryAction(controls, "Learn Light scroll", () => QueueCombat(CombatIntent.LearnLight));
            if (huntStatus.ScreechScrolls > 0 && !huntStatus.KnowsScreech)
                AddInventoryAction(controls, "Learn Screech scroll", () => QueueCombat(CombatIntent.LearnScreech));
            if (huntStatus.MendScrolls > 0)
                AddInventoryAction(controls, "Learn Mend scroll", () => QueueCombat(CombatIntent.LearnMend));
        }
        if (CombatEnabled)
        {
            controls.Children.Add(Label($"Gold {gold}   Bank {bankedGold}   Skill points {swordsmanship + magery}/{SkillCap}",
                13, "#CDE4D9"));
            if (mendScrolls > 0 && !mendLearned)
                AddInventoryAction(controls, "Learn Mend scroll", LearnMend);
            if (NearCamp)
                AddInventoryAction(controls, "Bank carried gold", BankGold);
            if (swordsmanship > 0)
                AddInventoryAction(controls, "Lower Swordsmanship", () => LowerSkill(spell: false));
            if (magery > 0)
                AddInventoryAction(controls, "Lower Magery", () => LowerSkill(spell: true));
        }
        controls.Children.Add(Label("I or Esc to return", 13, "#CDE4D9"));
        inventoryPanel.Child = new ScrollViewer
        {
            Content = controls, MaxHeight = 458, VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        RefreshHotbar();
    }

    private void OpenPlotManagement()
    {
        plotManagement = true;
        skillsOpen = false;
        inventoryPanel.Width = 308;
        var body = new StackPanel();
        AddPlotInventory(body);
        body.Children.Add(Label("Build freely on unclaimed land. Claims protect edits.", 11, "#CDE4D9"));
        AddInventoryAction(body, "Show my plot boundary for 10 seconds", () =>
        {
            ShowPlotBoundaries(ownOnly: true);
            ToggleInventory();
        });
        AddInventoryAction(body, "Back to inventory", UpdateInventory);
        inventoryPanel.Child = body;
    }

    private void SelectMaterial(int material)
    {
        equippedMaterial = material;
        if (inventoryOpen)
            UpdateInventory();
    }

    private void PlayMouse(object sender, MouseButtonEventArgs e)
    {
        if (!playing || inventoryOpen || commandOpen || settingsOpen || paused ||
            e.ChangedButton is not (MouseButton.Left or MouseButton.Right))
            return;

        var heldTool = SelectedTool;
        var gatheringTool = (heldTool & (SurvivalRules.Picks | ToolsOwned.WoodenAxe | ToolsOwned.StoneAxe)) != 0;
        if (networked && e.ChangedButton == MouseButton.Left && gatheringTool && ToolAimsAtCreature())
        {
            QueueCombat(CombatIntent.ToolStrike, heldTool.ToString());
            e.Handled = true;
            return;
        }
        if (TryUseHeldItem(e.ChangedButton))
        {
            e.Handled = true;
            return;
        }
        if (networked && !buildMode)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                if (heldTool is ToolsOwned.WoodenSword or ToolsOwned.StoneSword)
                    QueueCombat(CombatIntent.Sword, heldTool.ToString());
                else if (gatheringTool)
                    QueueCombat(CombatIntent.ToolStrike, heldTool.ToString());
                else
                    QueueCombat(CombatIntent.Punch);
            }
            else
                ShowCommandNotice("Type /cast <spell> or equip a bound stick.");
        }
        else if (CombatEnabled && !buildMode)
        {
            if (e.ChangedButton == MouseButton.Left)
                Swing();
            else
                BeginCast();
        }
        else if (e.ChangedButton != MouseButton.Right || IsBuildingBlockSelected)
        {
            var edited = EditBlock(e.ChangedButton == MouseButton.Right);
            if (!edited && networked && e.ChangedButton == MouseButton.Left && heldTool != ToolsOwned.None)
                QueueCombat(CombatIntent.ToolStrike, heldTool.ToString());
        }
        else
        {
            ShowCommandNotice("Select a building block in the hotbar to place it.");
        }
        e.Handled = true;
    }

    private bool IsBuildingBlockSelected =>
        BuildingMaterial(quickSlots[activeSlot].Item) >= 0;

    private readonly record struct BuildTarget(Cell Placement, Cell Hit, bool HitsBlock);

    private BuildTarget? FindBuildTarget()
    {
        var eye = CombatEye();
        var look = LookDirection();
        var previous = CellAt(eye);
        for (var distance = 0.05; distance <= BlockReach; distance += 0.05)
        {
            var point = eye + look * distance;
            var cell = CellAt(point);
            var blockHit = placed.ContainsKey(cell);
            var terrainHit = NaturalSolid(point.X, point.Y, point.Z);
            if (WorldSites.InWillowbankShelter(point.X, point.Y, point.Z) ||
                TownLayout.SolidStructure(point.X, point.Y, point.Z))
                return null;
            if (!blockHit && !terrainHit)
            {
                previous = cell;
                continue;
            }

            return new BuildTarget(previous, cell, blockHit);
        }

        return null;
    }

    private bool CanTargetPlacement(BuildTarget target) => (target.Placement != target.Hit || !target.HitsBlock) &&
        placed.Count < MaxLocalBlocks && ValidCell(target.Placement) &&
        !CellIntersectsPlayer(target.Placement) && !placed.ContainsKey(target.Placement) &&
        (equippedMaterial != DoorBlock.FirstMaterial || DoorFitsAbove(target.Placement));

    private bool EditBlock(bool place)
    {
        if (FindBuildTarget() is not { } target || (place && !CanTargetPlacement(target)))
            return false;
        if (!place && !target.HitsBlock && !networked)
            return false;

        var cell = place ? target.Placement : target.Hit;
        if (networked)
        {
            var material = place && equippedMaterial == DoorBlock.FirstMaterial ? DoorBlock.Facing(yaw) : equippedMaterial;
            var block = new WorldBlock(cell.X, cell.Y, cell.Z, material);
            var action = place ? BuildAction.Place : target.HitsBlock ? BuildAction.Remove : BuildAction.Dig;
            if (captureServer)
            {
                var response = ReadFromCapture(action, block);
                AcceptSnapshot(response);
                ShowBuildNotice(action, response.Notice);
                return response.Accepted;
            }

            if (action == BuildAction.Dig &&
                (SelectedTool & SurvivalRules.Picks) == 0)
            {
                ShowCommandNotice("Equip a pickaxe to dig.");
                return false;
            }

            if (!SubmitConstruction(action, block))
                return false;
            if (action == BuildAction.Dig)
                BeginDigSwing();
            PlayCue(AudioCue.Block);
            return true;
        }

        if (place)
            placed.Add(cell, equippedMaterial);
        else
            placed.Remove(cell);

        SaveConstruction();
        DrawConstruction();
        return true;
    }

    private Vector3D LookDirection() => new(Math.Sin(yaw) * Math.Cos(pitch), Math.Sin(pitch),
        Math.Cos(yaw) * Math.Cos(pitch));

    private static Cell CellAt(Point3D point) => new(
        (int)Math.Floor(point.X / BlockSize), (int)Math.Floor(point.Y / BlockSize),
        (int)Math.Floor(point.Z / BlockSize));

    private bool ValidCell(Cell cell)
    {
        var x = (cell.X + 0.5) * BlockSize;
        var z = (cell.Z + 0.5) * BlockSize;
        return Math.Abs(x) < WorldEdge && Math.Abs(z) < WorldEdge &&
               cell.Y is >= TerrainCell.MinimumY and <= TerrainCell.MaximumY && !InShelter(x, z) &&
               ((cell.Y + 1) * BlockSize > TerrainHeight(x, z) || dugCells.Contains(new TerrainCell(cell.X, cell.Y, cell.Z)));
    }

    private bool CellIntersectsPlayer(Cell cell)
    {
        const double radius = 0.23;
        var corner = cell.Corner;
        return position.X + radius > corner.X && position.X - radius < corner.X + BlockSize &&
               position.Z + radius > corner.Z && position.Z - radius < corner.Z + BlockSize &&
               position.Y + 1.5 > corner.Y && position.Y < corner.Y + BlockSize;
    }

    private bool BlockIntersectsPlayer(double x, double y, double z, bool standing = false)
    {
        const double radius = 0.23;
        var min = CellAt(new Point3D(x - radius, y + 0.07, z - radius));
        var max = CellAt(new Point3D(x + radius, y + (crouching && !standing ? 1.14 : 1.45), z + radius));
        for (var ix = min.X; ix <= max.X; ix++)
        for (var iy = min.Y; iy <= max.Y; iy++)
        for (var iz = min.Z; iz <= max.Z; iz++)
        {
            if (SolidPlacedBlock(new Cell(ix, iy, iz)))
                return true;
        }
        return false;
    }

    private double WalkingSurface(double x, double z, double ceiling)
    {
        var height = Math.Max(NaturalFloor(x, z, ceiling), TownLandmarks.Support(x, z, ceiling));
        height = Math.Max(height, TownLayout.BuildingSupport(x, z, ceiling));
        if (IsExcavatedColumn(x, z))
        {
            const double footRadius = 0.21;
            for (var sx = -1; sx <= 1; sx++)
            for (var sz = -1; sz <= 1; sz++)
            {
                var nearby = NaturalFloor(x + sx * footRadius, z + sz * footRadius, ceiling);
                if (nearby <= ceiling)
                    height = Math.Max(height, nearby);
            }
        }
        // Sample the footprint so the edge of a remaining block supports overlapping feet.
        for (var ix = CellAt(new Point3D(x - 0.21, 0, z)).X; ix <= CellAt(new Point3D(x + 0.21, 0, z)).X; ix++)
        for (var iz = CellAt(new Point3D(x, 0, z - 0.21)).Z; iz <= CellAt(new Point3D(x, 0, z + 0.21)).Z; iz++)
        for (var y = (int)Math.Floor(ceiling / BlockSize) - 1;
             y >= TerrainCell.MinimumY && (y + 1) * BlockSize > height; y--)
        {
            if (SolidPlacedBlock(new Cell(ix, y, iz)))
                height = (y + 1) * BlockSize;
        }
        return height;
    }

    private void LoadConstruction()
    {
        placed.Clear();
        if (saveConstruction && File.Exists(SavePath))
        {
            try
            {
                var entries = JsonSerializer.Deserialize<SavedBlock[]>(File.ReadAllText(SavePath)) ?? [];
                foreach (var entry in entries.Take(MaxLocalBlocks))
                {
                    if (entry.Material is >= 0 and <= 2 && ValidCell(entry.Cell))
                        placed.TryAdd(entry.Cell, entry.Material);
                }
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
            {
                saveConstruction = false;
                Title = "Lostshard (local construction save unavailable)";
            }
        }
        DrawConstruction();
    }

    private void SaveConstruction()
    {
        if (!saveConstruction)
            return;

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);
            var pending = SavePath + ".tmp";
            var entries = placed.Select(pair => new SavedBlock(pair.Key, pair.Value)).ToArray();
            File.WriteAllText(pending, JsonSerializer.Serialize(entries));
            File.Move(pending, SavePath, overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            saveConstruction = false;
            Title = "Lostshard (local construction save unavailable)";
        }
    }

    private void DrawConstruction()
    {
        var blocks = new Blocks();
        hasPlacedDoors = hasPlacedChests = false;
        campfireCenters.Clear();
        var fires = new Model3DGroup();
        foreach (var (cell, material) in placed)
        {
            if (DoorBlock.IsDoor(material))
            {
                hasPlacedDoors = true;
                if (!DoorBlock.IsUpper(material))
                    DrawDoor(blocks, cell, material);
                continue;
            }
            if (material == CampfireBlock.Material)
            {
                var center = cell.Corner + new Vector3D(BlockSize / 2, 0, BlockSize / 2);
                campfireCenters.Add(center);
                fires.Children.Add(new Model3DGroup
                {
                    Children = { placedCampfire },
                    Transform = Located(center, 0)
                });
                continue;
            }
            if (material == ChestBlock.Material)
            {
                hasPlacedChests = true;
                DrawChestModel(blocks, cell.Corner, BlockSize);
                continue;
            }
            var corner = cell.Corner;
            blocks.Box(corner.X, corner.Y, corner.Z, BlockSize, BlockSize, BlockSize, materials[material].Color);
        }
        fires.Children.Add(blocks.Build());
        fires.Freeze();
        construction.Content = fires;
    }

    private readonly record struct Cell(int X, int Y, int Z)
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public Point3D Corner => new(X * BlockSize, Y * BlockSize, Z * BlockSize);
    }

    private sealed record SavedBlock(Cell Cell, int Material);
}
