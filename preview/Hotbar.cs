using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private enum Item : byte
    {
        Empty, Sword, Stick, Pick, Axe, TimberBlock, StoneBlock, Terracotta, Berries,
        Stone, Timber, Copper, Iron, Clay, RuneDust, Feathers, Embers, MendScroll,
        WoodenAxe, WoodenPick, WoodenSword, CopperPick, Door, Coal, LightScroll, Chest, Campfire, RawMeat, CookedMeat, ScreechScroll, Stew, Petal,
        Bow, Arrows, FishingRod, RawFish, CookedFish, GateScroll, GlassBlock
    }

    private readonly record struct Slot(Item Item, string? Spell = null);
    private Slot[] quickSlots = new Slot[9];
    private int activeSlot;
    private Item pickedItem;
    private int packPage;
    private const int PackPageSize = 24;
    private const int PackSlotCount = 2 * PackPageSize;
    private Item[] packSlots = new Item[PackSlotCount];
    private readonly (Slot Slot, int Count)[] drawnHotbar = new (Slot, int)[9];
    private int drawnActiveSlot = -1;
    private const string ItemDrag = "Lostshard.Item";
    private const string SlotDrag = "Lostshard.Slot";
    private readonly Border hotbar = new()
    {
        VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center,
        Margin = new Thickness(0, 0, 0, 54), Padding = new Thickness(5), CornerRadius = new CornerRadius(6),
        Background = Brush("#EA17262B"), IsHitTestVisible = false, Visibility = Visibility.Collapsed
    };

    private UIElement BuildItemGrid()
    {
        var pack = new StackPanel();
        var header = new DockPanel();
        var pager = new MenuPager("pack", packPage);
        DockPanel.SetDock(pager, Dock.Right);
        header.Children.Add(pager);
        header.Children.Add(Label("Your pack", 16, "#FAE8BF"));
        pack.Children.Add(header);
        var grid = new UniformGrid
        {
            Columns = 6, Margin = new Thickness(0, 0, 4, 0), Background = Brush("#182431"),
            Tag = new DropZone(data => DraggedSlot(data).HasValue, ApplyPackDrop)
        };
        pack.Children.Add(grid);
        System.Windows.Automation.AutomationProperties.SetName(grid, "Pack");
        PopulatePackSlots();
        var lastStocked = Array.FindLastIndex(packSlots, item => ItemCount(item) > 0);
        pager.PageChanged += Fill;
        Fill();
        return pack;

        void Fill()
        {
            grid.Children.Clear();
            var start = pager.Start(lastStocked + 1, PackPageSize);
            packPage = pager.Page;
            for (var index = start; index < start + PackPageSize; index++)
            {
                var target = index;
                var item = packSlots[index];
                var amount = ItemCount(item);
                var button = SlotButton("", amount > 0 && pickedItem == item);
                button.Tag = new DropZone(data => DraggedItem(data).HasValue || DraggedSlot(data).HasValue,
                    data => MovePackItem(target, data));
                button.MinHeight = 40;
                if (amount == 0)
                {
                    System.Windows.Automation.AutomationProperties.SetName(button, $"Empty pack slot {index + 1}");
                }
                else
                {
                    button.Content = ItemTile(item, amount, available: true);
                    button.ToolTip = $"{ItemName(item)} × {amount}";
                    System.Windows.Automation.AutomationProperties.SetName(button, ItemName(item));
                    InventorySource(button, new DataObject(ItemDrag, (byte)item), () => ItemTile(item, amount, true), () =>
                    {
                        pickedItem = pickedItem == item ? Item.Empty : item;
                        UpdateInventory();
                    });
                }
                grid.Children.Add(button);
            }
        }
    }

    private void PopulatePackSlots()
    {
        foreach (var item in Enum.GetValues<Item>())
        {
            if (ItemCount(item) == 0 || Array.IndexOf(packSlots, item) >= 0)
                continue;
            var slot = Array.IndexOf(packSlots, Item.Empty);
            if (slot >= 0)
                packSlots[slot] = item;
        }
    }

    private void MovePackItem(int target, IDataObject data)
    {
        if (DraggedItem(data) is not { } item)
        {
            ApplyPackDrop(data);
            return;
        }
        var source = Array.IndexOf(packSlots, item);
        if (source >= 0 && source != target)
        {
            (packSlots[source], packSlots[target]) = (packSlots[target], packSlots[source]);
            pickedItem = Item.Empty;
            SavePreferences();
        }
        UpdateInventory();
    }

    private static Item[] ValidPackSlots(Item[]? saved)
    {
        var slots = new Item[PackSlotCount];
        if (saved is null)
            return slots;
        var seen = new HashSet<Item>();
        for (var i = 0; i < Math.Min(saved.Length, slots.Length); i++)
            if (saved[i] != Item.Empty && Enum.IsDefined(saved[i]) && seen.Add(saved[i]))
                slots[i] = saved[i];
        return slots;
    }

    private UIElement BuildHotbarEditor()
    {
        var grid = new UniformGrid { Columns = quickSlots.Length, Margin = new Thickness(0, 8, 0, 6) };
        for (var index = 0; index < quickSlots.Length; index++)
        {
            var slot = index;
            var entry = quickSlots[index];
            var button = SlotButton("", index == activeSlot);
            var available = entry.Item != Item.Empty && ItemCount(entry.Item) > 0;
            button.Content = ItemTile(entry.Item, 0, available, key: available ? index + 1 : 0);
            button.ToolTip = !available ? $"Slot {index + 1}" : $"{SlotName(entry)} • Right-click to clear";
            System.Windows.Automation.AutomationProperties.SetName(button, $"Hotbar slot {slot + 1}");
            button.Tag = new DropZone(data => DraggedSlot(data).HasValue || DraggedItem(data).HasValue,
                data => ApplyHotbarDrop(slot, data));
            void SelectSlot()
            {
                if (pickedItem != Item.Empty)
                    AssignSlot(slot, pickedItem);
                else
                {
                    SetHotbarSlot(slot);
                    UpdateInventory();
                }
            }
            if (available)
                InventorySource(button, new DataObject(SlotDrag, slot), () => ItemTile(entry.Item, 0, true, subtitle: entry.Spell),
                    SelectSlot);
            else
                button.Click += (_, _) => SelectSlot();
            button.PreviewMouseRightButtonUp += (_, e) =>
            {
                AssignSlot(slot, Item.Empty);
                e.Handled = true;
            };
            grid.Children.Add(button);
        }
        return grid;
    }

    private void ApplyPackDrop(IDataObject item)
    {
        if (DraggedSlot(item) is { } slot)
            AssignSlot(slot, Item.Empty);
    }

    private void ApplyHotbarDrop(int target, IDataObject item)
    {
        if (DraggedSlot(item) is { } from && from != target)
        {
            (quickSlots[from], quickSlots[target]) = (quickSlots[target], quickSlots[from]);
            pickedItem = Item.Empty;
            SetHotbarSlot(activeSlot);
            SavePreferences();
            UpdateInventory();
        }
        else if (DraggedItem(item) is { } value)
            AssignSlot(target, value);
        else
            UpdateInventory();
    }

    private int? DraggedSlot(IDataObject item) => item.GetData(SlotDrag) is int slot &&
        (uint)slot < quickSlots.Length && quickSlots[slot].Item != Item.Empty && ItemCount(quickSlots[slot].Item) > 0
            ? slot : null;

    private Item? DraggedItem(IDataObject item) => item.GetData(ItemDrag) is byte value &&
        Enum.IsDefined((Item)value) && (Item)value != Item.Empty && ItemCount((Item)value) > 0 ? (Item)value : null;

    private void DropCarriedItem(Item item, bool stack)
    {
        if (!networked || item == Item.Empty || ItemCount(item) == 0)
            return;
        QueueCombat(CombatIntent.DropItem, $"{item} {(stack ? ItemCount(item) : 1)}");
    }

    private static readonly ControlTemplate slotTemplate = CreateSlotTemplate();
    private static readonly ControlTemplate gameButtonTemplate = CreateSlotTemplate(new Thickness(9, 6, 9, 6));

    private static Button GameButton(string text) => new()
    {
        Content = text, Template = gameButtonTemplate, Foreground = Brush("#E8EEF2"),
        Background = Brush("#2A3644"), BorderBrush = Brush("#445567"),
        Margin = new Thickness(0, 4, 4, 0), MinHeight = 31, FontSize = 13,
        Cursor = Cursors.Hand
    };

    private static ControlTemplate CreateSlotTemplate(Thickness? padding = null)
    {
        var frame = new FrameworkElementFactory(typeof(Border), "SlotFrame");
        frame.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        frame.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        frame.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        frame.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
        var content = new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(ContentPresenter.MarginProperty, padding ?? new Thickness(3));
        content.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
        content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Stretch);
        frame.AppendChild(content);
        var template = new ControlTemplate(typeof(Button)) { VisualTree = frame };
        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Border.BackgroundProperty, Brush("#435465"), "SlotFrame"));
        template.Triggers.Add(hover);
        var down = new Trigger { Property = System.Windows.Controls.Primitives.ButtonBase.IsPressedProperty, Value = true };
        down.Setters.Add(new Setter(Border.BackgroundProperty, Brush("#202B36"), "SlotFrame"));
        template.Triggers.Add(down);
        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.47, "SlotFrame"));
        template.Triggers.Add(disabled);
        return template;
    }

    private static Button SlotButton(string content, bool selected) => new()
    {
        Content = new TextBlock { Text = content, TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center, FontSize = 11 },
        Margin = new Thickness(1), MinHeight = 35, Template = slotTemplate,
        Background = Brush(selected ? "#3E4647" : "#273544"),
        BorderBrush = Brush(selected ? "#E3C184" : "#46596A"),
        Foreground = Brush("#EFF3DC")
    };

    private void AssignSlot(int index, Item item)
    {
        if (item != Item.Empty && ItemCount(item) == 0)
            return;
        if (quickSlots[index].Item != item)
            quickSlots[index] = new Slot(item);
        if (activeSlot == index)
            SetHotbarSlot(index);
        pickedItem = Item.Empty;
        SavePreferences();
        UpdateInventory();
    }

    private void SetHotbarSlot(int index)
    {
        if (activeSlot != index)
            repeatingBreak = false;
        activeSlot = index;
        var item = quickSlots[index].Item;
        var material = BuildingMaterial(item);
        if (material >= 0)
        {
            equippedMaterial = material;
            buildMode = true;
        }
        else if (item is Item.Pick or Item.Axe or Item.WoodenPick or Item.WoodenAxe or Item.CopperPick)
            buildMode = ItemCount(item) > 0;
        else
            buildMode = false;
        RefreshHotbar();
    }

    private void CycleHotbar(object sender, MouseWheelEventArgs e)
    {
        if (!playing || inventoryOpen || commandOpen || settingsOpen || paused)
            return;
        SetHotbarSlot((activeSlot + quickSlots.Length + (e.Delta < 0 ? 1 : -1)) % quickSlots.Length);
        e.Handled = true;
    }

    private void RefreshHotbar()
    {
        if (!playing)
            return;
        var identical = drawnActiveSlot == activeSlot;
        for (var n = 0; n < quickSlots.Length; n++)
        {
            var state = (quickSlots[n], ItemCount(quickSlots[n].Item));
            identical &= drawnHotbar[n] == state;
            drawnHotbar[n] = state;
        }
        hotbar.Visibility = Visibility.Visible;
        if (identical)
            return;
        drawnActiveSlot = activeSlot;
        var grid = new UniformGrid { Columns = quickSlots.Length };
        for (var n = 0; n < quickSlots.Length; n++)
        {
            var (slot, amount) = drawnHotbar[n];
            var label = $"{n + 1}  {SlotName(slot)}" + (slot.Item == Item.Empty ? "" : $"\n{(amount < 0 ? "∞" : amount.ToString())}");
            var tile = SlotButton("", n == activeSlot);
            tile.Content = ItemTile(slot.Item, amount, available: amount > 0, key: amount > 0 ? n + 1 : 0, subtitle: slot.Spell);
            tile.ToolTip = label;
            grid.Children.Add(tile);
        }
        hotbar.Child = grid;
    }

    private bool TryUseHeldItem(MouseButton button)
    {
        var slot = quickSlots[activeSlot];
        if (button == MouseButton.Right && slot.Item == Item.Stick && !buildMode)
        {
            if (ItemCount(Item.Stick) == 0)
                ShowCommandNotice("Gather a stick first.");
            else if (slot.Spell is not { Length: > 0 })
                ShowCommandNotice("Use /bind <spell> with this stick selected.");
            else
                RunSpell(slot.Spell);
            return true;
        }
        if (button == MouseButton.Right && slot.Item is Item.LightScroll or Item.MendScroll or Item.ScreechScroll or Item.GateScroll)
        {
            if (ItemCount(slot.Item) > 0)
                QueueCombat(slot.Item switch
                {
                    Item.LightScroll => CombatIntent.LearnLight,
                    Item.ScreechScroll => CombatIntent.LearnScreech,
                    Item.GateScroll => CombatIntent.LearnGate,
                    _ => CombatIntent.LearnMend
                });
            return true;
        }
        if (networked && slot.Item is Item.Bow or Item.FishingRod && ItemCount(slot.Item) > 0)
        {
            if (slot.Item == Item.Bow && button == MouseButton.Left)
                QueueCombat(CombatIntent.ShootBow);
            if (slot.Item == Item.FishingRod && button == MouseButton.Right)
                QueueCombat(CombatIntent.Fish);
            return true;
        }
        if (button == MouseButton.Right && slot.Item is Item.Berries or Item.CookedMeat or Item.Stew or Item.CookedFish)
        {
            QueueCombat(slot.Item switch
            {
                Item.Stew => CombatIntent.EatStew, Item.CookedMeat => CombatIntent.EatCookedMeat,
                Item.CookedFish => CombatIntent.EatFish, _ => CombatIntent.EatBerries
            });
            return true;
        }
        if (button == MouseButton.Left && networked && TryChopTree())
        {
            repeatingChop = true;
            return true;
        }
        if (button == MouseButton.Left && networked && AimResource() is { } node)
        {
            repeatingMining = SurvivalRules.MiningHardness(node.Kind) > 0 &&
                (!NeedsPick(node.Kind) || (SelectedTool & SurvivalRules.Picks) != 0);
            QueueHarvest();
            return true;
        }
        return false;
    }

    private ToolsOwned SelectedTool
    {
        get
        {
            var item = quickSlots[activeSlot].Item;
            return ItemCount(item) == 0 ? ToolsOwned.None : item switch
            {
                Item.Sword => ToolsOwned.StoneSword,
                Item.WoodenSword => ToolsOwned.WoodenSword,
                Item.Pick => ToolsOwned.StonePick,
                Item.CopperPick => ToolsOwned.CopperPick,
                Item.WoodenPick => ToolsOwned.WoodenPick,
                Item.Axe => ToolsOwned.StoneAxe,
                Item.WoodenAxe => ToolsOwned.WoodenAxe,
                _ => ToolsOwned.None
            };
        }
    }

    private static int BuildingMaterial(Item item) => item switch
    {
        >= Item.TimberBlock and <= Item.Terracotta => (int)item - (int)Item.TimberBlock,
        Item.Door => DoorBlock.FirstMaterial,
        Item.Chest => ChestBlock.Material,
        Item.Campfire => CampfireBlock.Material,
        Item.GlassBlock => WorldBlock.GlassMaterial,
        _ => -1
    };

    private int ItemCount(Item item) => creativeMode && BuildingMaterial(item) is >= 0
        ? Math.Max(1, survivalStatus.MaterialCount(BuildingMaterial(item)))
        : item switch
    {
        Item.Sword => !networked || (survivalStatus.Tools & ToolsOwned.StoneSword) != 0 ? 1 : 0,
        Item.WoodenSword => (survivalStatus.Tools & ToolsOwned.WoodenSword) != 0 ? 1 : 0,
        Item.Bow => (survivalStatus.Tools & ToolsOwned.Bow) != 0 ? 1 : 0,
        Item.FishingRod => (survivalStatus.Tools & ToolsOwned.FishingRod) != 0 ? 1 : 0,
        Item.WoodenAxe => (survivalStatus.Tools & ToolsOwned.WoodenAxe) != 0 ? 1 : 0,
        Item.WoodenPick => (survivalStatus.Tools & ToolsOwned.WoodenPick) != 0 ? 1 : 0,
        Item.Stick => networked ? survivalStatus.Branches : 1,
        Item.Pick => (survivalStatus.Tools & ToolsOwned.StonePick) != 0 ? 1 : 0,
        Item.CopperPick => (survivalStatus.Tools & ToolsOwned.CopperPick) != 0 ? 1 : 0,
        Item.Axe => (survivalStatus.Tools & ToolsOwned.StoneAxe) != 0 ? 1 : 0,
        Item.TimberBlock or Item.StoneBlock or Item.Terracotta => networked
            ? survivalStatus.MaterialCount((int)item - (int)Item.TimberBlock) : 1,
        Item.GlassBlock => survivalStatus.GlassBlocks,
        Item.Door => survivalStatus.Doors,
        Item.Chest => survivalStatus.Chests,
        Item.Campfire => survivalStatus.Campfires, Item.RawMeat => survivalStatus.RawMeat,
        Item.CookedMeat => survivalStatus.CookedMeat, Item.Stew => survivalStatus.Stew, Item.Petal => huntStatus.Petals,
        Item.Arrows => survivalStatus.Arrows, Item.RawFish => survivalStatus.RawFish, Item.CookedFish => survivalStatus.CookedFish,
        Item.Berries => survivalStatus.Berries, Item.Stone => survivalStatus.Stone, Item.Timber => survivalStatus.Timber,
        Item.Copper => survivalStatus.Copper, Item.Iron => survivalStatus.Iron, Item.Clay => survivalStatus.Clay,
        Item.RuneDust => travelStatus.RuneDust, Item.Feathers => huntStatus.Feathers,
        Item.Embers => networked ? currentEmbers : embers,
        Item.MendScroll => networked ? huntStatus.MendScrolls : mendScrolls,
        Item.Coal => survivalStatus.Coal, Item.LightScroll => huntStatus.LightScrolls, Item.ScreechScroll => huntStatus.ScreechScrolls,
        Item.GateScroll => huntStatus.GateScrolls, _ => 0
    };

    private byte currentEmbers;

    private static string SlotName(Slot slot) => slot.Item == Item.Stick && slot.Spell is not null
        ? slot.Spell : ItemName(slot.Item);

    private static string ItemName(Item item) => item switch
    {
        Item.Empty => "—", Item.StoneBlock => "Stone block", Item.TimberBlock => "Wooden plank", Item.GlassBlock => "Glass block",
        Item.Door => "Wooden door", Item.Sword => "Stone sword", Item.WoodenSword => "Wooden sword", Item.WoodenAxe => "Wooden axe",
        Item.WoodenPick => "Wooden pickaxe", Item.Axe => "Stone axe",
        Item.Pick => "Stone pickaxe", Item.CopperPick => "Copper pickaxe", Item.RuneDust => "Rune dust", Item.MendScroll => "Mend scroll", Item.LightScroll => "Light scroll", Item.ScreechScroll => "Screech scroll", Item.Chest => "Storage chest", Item.RawMeat => "Raw meat",
        Item.CookedMeat => "Cooked meat", Item.Stew => "Mushroom stew", Item.Petal => "Mend petal",
        Item.FishingRod => "Fishing rod", Item.RawFish => "Raw fish", Item.CookedFish => "Cooked fish", Item.GateScroll => "Gate Travel scroll",
        _ => item.ToString()
    };
}
