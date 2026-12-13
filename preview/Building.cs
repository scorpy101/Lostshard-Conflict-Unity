using System.IO;
using Lostshard.Protocol;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private const double BlockSize = WorldBlock.CellSize;
    private const double BlockReach = 5;
    private const int MaxLocalBlocks = 8000;
    private static readonly (string Name, string Color)[] materials =
        [("Wooden planks", "#B28A63"), ("Willow stone", "#98A3B4"), ("Terracotta", "#BC6959"), ("Wooden door", "#B28A63")];
    private static readonly Material windowGlass = GlassFinish();
    private static readonly string[][] installedBlockTints =
        [["#B28A63", "#AE855D", "#BD936A"], ["#98A3B4", "#9FA8B5", "#8E9AAA"], ["#BC6959", "#B46355", "#C36E5C"]];
    private static readonly string SavePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "LostshardStandalone", "willowbank-construction.json");

    private readonly Dictionary<Cell, int> placed = [];
    private readonly ModelVisual3D construction = new();
    private readonly Dictionary<Cell, int> drawnPlacement = [];
    private readonly Dictionary<(int X, int Z), Model3DGroup> constructionChunks = [];
    private readonly Model3DGroup constructionScene = new();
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
        Background = Brush("#FA182330"),
        BorderBrush = Brush("#556575"), BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(12),
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        Visibility = Visibility.Collapsed
    };
    private bool inventoryOpen;
    private bool saveConstruction;
    private bool plotManagement;
    private int equippedMaterial;
    private FrameworkElement? packSurface;
    private const int BlockStrikeIntervalMs = 330;
    private bool repeatingBreak;
    private long nextBlockStrike;

    private void ToggleInventory()
    {
        EndInventoryPointer(redraw: false);
        inventoryOpen = !inventoryOpen;
        RefreshWaypoint();
        pickedItem = Item.Empty;
        inventoryPanel.Visibility = inventoryOpen ? Visibility.Visible : Visibility.Collapsed;
        Cursor = inventoryOpen ? Cursors.Arrow : Cursors.None;
        mouseCentered = false;
        if (inventoryOpen)
        {
            packPage = 0;
            UpdateInventory();
        }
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
        if (inventoryPointer is not null)
        {
            refreshAfterDrop = true;
            return;
        }
        if (ItemCount(pickedItem) == 0)
            pickedItem = Item.Empty;
        var restoreSearch = recipeSearchInput?.IsKeyboardFocusWithin == true;
        var searchCaret = restoreSearch ? recipeSearchInput!.CaretIndex : 0;
        plotManagement = false;
        skillsOpen = operatorMenuOpen = false;
        var controls = new StackPanel();
        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        var close = GameButton("Close  ·  I / Esc");
        close.Click += (_, _) => ToggleInventory();
        DockPanel.SetDock(close, Dock.Right);
        header.Children.Add(close);
        header.Children.Add(MenuTitle("Inventory"));
        controls.Children.Add(header);
        var navigation = new System.Windows.Controls.Primitives.UniformGrid
        {
            Rows = 1, Margin = new Thickness(0, 0, 0, 6)
        };

        if (networked)
        {
            AddInventoryAction(navigation, "Skills", OpenSkills);
            AddInventoryAction(navigation, "Spellbook", OpenSpellbook);
            AddInventoryAction(navigation, "Marks", OpenTravelFromInventory);
            AddInventoryAction(navigation, "Vendor", OpenMarketFromInventory);
            AddInventoryAction(navigation, "Bank", OpenBankFromInventory);
            AddInventoryAction(navigation, "Land claim", OpenPlotManagement);
            AddInventoryAction(navigation, "Clan", OpenClanFromInventory);
            if (isOperator)
                AddInventoryAction(navigation, "Operator", OpenOperatorMenu);
        }
        else
        {
            AddInventoryAction(navigation, "Settings", OpenSettings);
        }
        controls.Children.Add(navigation);
        var shelves = new Grid();
        shelves.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(networked ? 2 : 1, GridUnitType.Star) });
        if (networked)
            shelves.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.25, GridUnitType.Star) });
        var pack = new StackPanel();
        pack.Children.Add(BuildItemGrid());
        var hotbarHeading = Label("Hotbar", 16, "#FAE8BF");
        hotbarHeading.Margin = new Thickness(0, 3, 0, 0);
        pack.Children.Add(hotbarHeading);
        pack.Children.Add(BuildHotbarEditor());
        var packActions = new DockPanel();
        if (networked)
        {
            var drop = GameButton("Drop item");
            System.Windows.Automation.AutomationProperties.SetName(drop, "Drop item");
            drop.Margin = new Thickness(6, 0, 4, 0);
            drop.ToolTip = "Click with a pack item selected to drop one, or drag a stack here.";
            drop.Tag = new DropZone(data => DraggedItem(data).HasValue, data =>
            {
                if (DraggedItem(data) is { } item)
                    DropCarriedItem(item, stack: true);
            });
            drop.Click += (_, _) =>
            {
                if (pickedItem == Item.Empty)
                    ShowCommandNotice("Select an item from your pack or drag it to Drop item.");
                else
                    DropCarriedItem(pickedItem, stack: false);
            };
            DockPanel.SetDock(drop, Dock.Right);
            packActions.Children.Add(drop);
        }
        var hint = Label(pickedItem == Item.Empty ? "Drag to move or swap. Drag a hotbar shortcut back to clear it." :
            $"{ItemName(pickedItem)} selected. Assign a hotbar slot or drop it.", 11, "#C3CFD8");
        hint.TextWrapping = TextWrapping.Wrap;
        packActions.Children.Add(hint);
        pack.Children.Add(packActions);
        if (survivalStatus.Armor != ArmorState.None)
        {
            var action = survivalStatus.Armor == ArmorState.Worn ? "Remove iron brigandine" : "Equip iron brigandine";
            AddInventoryAction(pack, action, () => QueueCombat(CombatIntent.ToggleArmor));
        }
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
        inventoryPanel.Child = packSurface = controls;
        FitPackToWindow();
        if (restoreSearch && recipeSearchInput is { } search)
        {
            search.Focus();
            search.CaretIndex = Math.Min(searchCaret, search.Text.Length);
        }
        RefreshHotbar();
    }

    private void FitPackToWindow()
    {
        if (packSurface is not null && ReferenceEquals(inventoryPanel.Child, packSurface))
            inventoryPanel.Width = Math.Min(820, (root.ActualWidth > 0 ? root.ActualWidth : CanvasWidth) - 32);
    }

    private void RefreshOpenPack()
    {
        if (inventoryOpen && !travelMenu && !marketMenu && !craftingMenu && !bankMenu && !clanMenu &&
            !clanSocialOpen && !plotManagement && !skillsOpen && !operatorMenuOpen && !mapOpen && !openChest.HasValue)
            UpdateInventory();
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
            if (edited && networked && e.ChangedButton == MouseButton.Left)
                repeatingBreak = true;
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
                var response = place ? ReadFromCapture(action, block) :
                    FinishCaptureBreak(action, block, LocalPose());
                AcceptSnapshot(response);
                ShowBuildNotice(action, response.Notice);
                return response.Accepted;
            }

            if (!creativeMode && action == BuildAction.Dig &&
                (SelectedTool & SurvivalRules.Picks) == 0)
            {
                ShowCommandNotice("Equip a pickaxe to dig.");
                return false;
            }

            if (!SubmitConstruction(action, block))
                return false;
            if (!place)
            {
                nextBlockStrike = Environment.TickCount64 + BlockStrikeIntervalMs;
                BeginBlockSwing();
            }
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

    private void RepeatBlockBreak()
    {
        if (!repeatingBreak)
            return;
        if (Mouse.LeftButton != MouseButtonState.Pressed || !buildMode)
        {
            repeatingBreak = false;
            return;
        }
        if (!networkBusy && Environment.TickCount64 >= nextBlockStrike && !EditBlock(place: false))
            repeatingBreak = false;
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

    private const double PlayerBlockRadius = 0.23;

    private bool BlockIntersectsPlayer(double x, double y, double z, bool standing = false)
    {
        if (placed.Count == 0)
            return false;
        var min = CellAt(new Point3D(x - PlayerBlockRadius, y + 0.07, z - PlayerBlockRadius));
        var max = CellAt(new Point3D(x + PlayerBlockRadius, y + (crouching && !standing ? 1.14 : 1.45), z + PlayerBlockRadius));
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
        height = Math.Max(height, wilderness.Support(x, z, ceiling));
        if (dugColumns.Count != 0 && HasNearbyExcavation(x, z))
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
        if (placed.Count == 0)
            return height;
        // The edge of an overlapping block supports the player's footprint.
        var right = TerrainCell.Index(x + PlayerBlockRadius);
        var far = TerrainCell.Index(z + PlayerBlockRadius);
        var highest = Math.Min(TerrainCell.MaximumY, TerrainCell.Index(ceiling + 0.000001) - 1);
        for (var ix = TerrainCell.Index(x - PlayerBlockRadius); ix <= right; ix++)
        for (var iz = TerrainCell.Index(z - PlayerBlockRadius); iz <= far; iz++)
        for (var y = highest;
             y >= TerrainCell.MinimumY && (y + 1) * BlockSize > height; y--)
        {
            if (SolidPlacedBlock(new Cell(ix, y, iz)))
                height = (y + 1) * BlockSize;
        }
        return height;
    }

    private bool HasNearbyExcavation(double x, double z)
    {
        for (var ix = TerrainCell.Index(x - 0.21); ix <= TerrainCell.Index(x + 0.21); ix++)
        for (var iz = TerrainCell.Index(z - 0.21); iz <= TerrainCell.Index(z + 0.21); iz++)
            if (dugColumns.ContainsKey((ix, iz)))
                return true;
        return false;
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
        var changed = new HashSet<(int X, int Z)>();
        foreach (var (cell, material) in placed)
            if (!drawnPlacement.TryGetValue(cell, out var previous) || previous != material)
                Invalidate(cell);
        foreach (var cell in drawnPlacement.Keys)
            if (!placed.ContainsKey(cell))
                Invalidate(cell);

        if (changed.Count > 0)
        {
            var redraw = placed.Where(entry => changed.Contains(ChunkAt(entry.Key.X, entry.Key.Z)))
                .ToLookup(entry => ChunkAt(entry.Key.X, entry.Key.Z));
            foreach (var chunk in changed)
            {
                if (constructionChunks.Remove(chunk, out var previous))
                    constructionScene.Children.Remove(previous);
                if (!redraw.Contains(chunk))
                    continue;
                var mesh = MakeConstructionChunk(redraw[chunk]);
                constructionChunks.Add(chunk, mesh);
                constructionScene.Children.Add(mesh);
            }
            drawnPlacement.Clear();
            foreach (var (cell, material) in placed)
                drawnPlacement.Add(cell, material);
        }
        if (changed.Count > 0 || construction.Content != constructionScene)
        {
            hasPlacedDoors = hasPlacedChests = false;
            campfireCenters.Clear();
            foreach (var (cell, material) in placed)
            {
                hasPlacedDoors |= DoorBlock.IsDoor(material);
                hasPlacedChests |= material == ChestBlock.Material;
                if (material == CampfireBlock.Material)
                    campfireCenters.Add(CampfireCenter(cell));
            }
            construction.Content = constructionScene;
        }

        void Invalidate(Cell cell)
        {
            changed.Add(ChunkAt(cell.X, cell.Z));
            changed.Add(ChunkAt(cell.X - 1, cell.Z));
            changed.Add(ChunkAt(cell.X + 1, cell.Z));
            changed.Add(ChunkAt(cell.X, cell.Z - 1));
            changed.Add(ChunkAt(cell.X, cell.Z + 1));
        }
    }

    private static Point3D CampfireCenter(Cell cell) => cell.Corner + new Vector3D(BlockSize / 2, 0, BlockSize / 2);

    private Model3DGroup MakeConstructionChunk(IEnumerable<KeyValuePair<Cell, int>> entries)
    {
        var blocks = new Blocks();
        var glass = new Blocks();
        var fires = new Model3DGroup();
        foreach (var (cell, material) in entries)
        {
            if (DoorBlock.IsDoor(material))
            {
                if (!DoorBlock.IsUpper(material))
                    DrawDoor(blocks, cell, material);
                continue;
            }
            if (material == CampfireBlock.Material)
            {
                fires.Children.Add(new Model3DGroup
                {
                    Children = { placedCampfire },
                    Transform = Located(CampfireCenter(cell), 0)
                });
                continue;
            }
            if (material == ChestBlock.Material)
            {
                DrawChestModel(blocks, cell.Corner, BlockSize);
                continue;
            }
            var corner = cell.Corner;
            var faces = Blocks.Faces.All;
            var transparent = material == WorldBlock.GlassMaterial;
            if (Occludes(cell with { Z = cell.Z - 1 }, transparent)) faces &= ~Blocks.Faces.Back;
            if (Occludes(cell with { Z = cell.Z + 1 }, transparent)) faces &= ~Blocks.Faces.Front;
            if (Occludes(cell with { X = cell.X - 1 }, transparent)) faces &= ~Blocks.Faces.Left;
            if (Occludes(cell with { X = cell.X + 1 }, transparent)) faces &= ~Blocks.Faces.Right;
            if (Occludes(cell with { Y = cell.Y + 1 }, transparent)) faces &= ~Blocks.Faces.Top;
            if (Occludes(cell with { Y = cell.Y - 1 }, transparent)) faces &= ~Blocks.Faces.Bottom;
            var batch = transparent ? glass : blocks;
            var variation = (int)(unchecked((uint)(cell.X * 73856093 ^ cell.Y * 19349663 ^ cell.Z * 83492791)) % 3);
            batch.Box(corner.X, corner.Y, corner.Z, BlockSize, BlockSize, BlockSize,
                transparent ? "#7A9DC7D1" : installedBlockTints[material][variation], faces);
        }

        bool Occludes(Cell cell, bool transparent) => placed.TryGetValue(cell, out var neighbor) &&
            (neighbor is >= 0 and <= 2 || transparent && neighbor == WorldBlock.GlassMaterial);
        fires.Children.Add(blocks.Build(ArchitectureMaterials.Construction));
        var glassModel = glass.Build(_ => windowGlass);
        if (glassModel.Children.Count != 0)
            fires.Children.Add(glassModel);
        fires.Freeze();
        return fires;
    }

    private readonly record struct Cell(int X, int Y, int Z)
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public Point3D Corner => new(X * BlockSize, Y * BlockSize, Z * BlockSize);
    }

    private static Material GlassFinish()
    {
        var drawing = new DrawingGroup();
        using (var paint = drawing.Open())
        {
            paint.DrawRectangle(Brush("#3098C3CD"), null, new Rect(0, 0, 1, 1));
            paint.DrawRectangle(null, new Pen(Brush("#A8ABCED3"), 0.037), new Rect(0.025, 0.025, 0.95, 0.95));
            var sheen = new Pen(Brush("#52E4FCFF"), 0.025);
            paint.DrawLine(sheen, new Point(0.09, 0.44), new Point(0.45, 0.08));
            paint.DrawLine(sheen, new Point(0.12, 0.65), new Point(0.35, 0.42));
        }
        var material = new DiffuseMaterial(new DrawingBrush(drawing));
        material.Freeze();
        return material;
    }

    private sealed record SavedBlock(Cell Cell, int Material);
}
