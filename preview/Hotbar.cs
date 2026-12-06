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
        WoodenAxe, WoodenPick, WoodenSword, CopperPick, Door, Coal, LightScroll, Chest, Campfire, RawMeat, CookedMeat, ScreechScroll, Stew, Petal
    }

    private readonly record struct Slot(Item Item, string? Spell = null);
    private Slot[] quickSlots = new Slot[9];
    private int activeSlot;
    private Item pickedItem;
    private bool inventoryDrag;
    private bool refreshAfterDrop;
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
        var grid = new UniformGrid { Columns = 6, Margin = new Thickness(0, 0, 4, 0), AllowDrop = true, Background = Brush("#242A30") };
        grid.DragOver += (_, e) => SetDropEffect(e, allowItem: false);
        grid.Drop += (_, e) =>
        {
            ApplyPackDrop(e.Data);
            e.Handled = true;
        };
        var stockedItems = Enum.GetValues<Item>().Where(item => ItemCount(item) > 0).ToArray();
        foreach (var item in stockedItems)
        {
            var value = item;
            var amount = ItemCount(item);
            var button = SlotButton("", pickedItem == item);
            button.Content = ItemTile(item, amount, available: amount > 0);
            button.ToolTip = $"{ItemName(item)} × {amount}";
            button.MinHeight = 44;
            button.Click += (_, _) =>
            {
                pickedItem = value;
                UpdateInventory();
            };
            Point? origin = null;
            button.PreviewMouseLeftButtonDown += (_, e) => origin = e.GetPosition(button);
            button.PreviewMouseMove += (_, e) =>
            {
                if (origin is not { } start || e.LeftButton != MouseButtonState.Pressed ||
                    (e.GetPosition(button) - start).Length < 6)
                    return;
                origin = null;
                DragInventory(button, new DataObject(ItemDrag, (byte)value), DragDropEffects.Copy);
            };
            grid.Children.Add(button);
        }
        for (var empty = stockedItems.Length; empty < 24; empty++)
            grid.Children.Add(new Border
            {
                Margin = new Thickness(1), MinWidth = 44, MinHeight = 44, BorderThickness = new Thickness(1),
                BorderBrush = Brush("#384E51"), Background = Brush("#23353B")
            });
        return grid;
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
            button.AllowDrop = true;
            button.DragOver += (_, e) => SetDropEffect(e, allowItem: true);
            button.Click += (_, _) =>
            {
                if (pickedItem != Item.Empty)
                    AssignSlot(slot, pickedItem);
                else
                    SetHotbarSlot(slot);
            };
            button.PreviewMouseRightButtonUp += (_, e) =>
            {
                AssignSlot(slot, Item.Empty);
                e.Handled = true;
            };
            Point? start = null;
            button.PreviewMouseLeftButtonDown += (_, e) => start = e.GetPosition(button);
            button.PreviewMouseMove += (_, e) =>
            {
                if (!available || start is not { } origin || e.LeftButton != MouseButtonState.Pressed ||
                    (e.GetPosition(button) - origin).Length < 6)
                    return;
                start = null;
                DragInventory(button, new DataObject(SlotDrag, slot), DragDropEffects.Move);
            };
            button.Drop += (_, e) =>
            {
                e.Handled = true;
                ApplyHotbarDrop(slot, e.Data);
            };
            grid.Children.Add(button);
        }
        return grid;
    }

    private void ApplyPackDrop(IDataObject item)
    {
        if (item.GetData(SlotDrag) is int slot && slot >= 0 && slot < quickSlots.Length)
            AssignSlot(slot, Item.Empty);
    }

    private void ApplyHotbarDrop(int target, IDataObject item)
    {
        if (item.GetData(SlotDrag) is int from && from >= 0 && from < quickSlots.Length && from != target)
        {
            if (quickSlots[from].Item == Item.Empty || ItemCount(quickSlots[from].Item) == 0)
                return;
            (quickSlots[from], quickSlots[target]) = (quickSlots[target], quickSlots[from]);
            SetHotbarSlot(activeSlot);
            SavePreferences();
            UpdateInventory();
        }
        else if (item.GetData(ItemDrag) is byte value && Enum.IsDefined(typeof(Item), value))
            AssignSlot(target, (Item)value);
    }

    private void DragInventory(Button source, DataObject item, DragDropEffects mode)
    {
        inventoryDrag = true;
        try
        {
            DragDrop.DoDragDrop(source, item, mode);
        }
        finally
        {
            inventoryDrag = false;
            if (refreshAfterDrop)
            {
                refreshAfterDrop = false;
                if (inventoryOpen)
                    UpdateInventory();
            }
        }
    }

    private static void SetDropEffect(DragEventArgs e, bool allowItem)
    {
        e.Effects = e.Data.GetDataPresent(SlotDrag) ? DragDropEffects.Move :
            allowItem && e.Data.GetDataPresent(ItemDrag) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private static readonly ControlTemplate slotTemplate = CreateSlotTemplate();
    private static readonly ControlTemplate gameButtonTemplate = CreateSlotTemplate(new Thickness(9, 6, 9, 6));

    private static Button GameButton(string text) => new()
    {
        Content = text, Template = gameButtonTemplate, Foreground = Brush("#E5DFD2"),
        Background = Brush("#30353B"), BorderBrush = Brush("#565451"),
        Margin = new Thickness(0, 4, 4, 0), MinHeight = 28, FontSize = 13
    };

    private static ControlTemplate CreateSlotTemplate(Thickness? padding = null)
    {
        var frame = new FrameworkElementFactory(typeof(Border), "SlotFrame");
        frame.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        frame.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        frame.SetValue(Border.BorderThicknessProperty, new Thickness(1.5));
        frame.SetValue(Border.CornerRadiusProperty, new CornerRadius(3));
        var content = new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(ContentPresenter.MarginProperty, padding ?? new Thickness(3));
        content.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
        content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Stretch);
        frame.AppendChild(content);
        var template = new ControlTemplate(typeof(Button)) { VisualTree = frame };
        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Border.BackgroundProperty, Brush("#4D4844"), "SlotFrame"));
        template.Triggers.Add(hover);
        var down = new Trigger { Property = System.Windows.Controls.Primitives.ButtonBase.IsPressedProperty, Value = true };
        down.Setters.Add(new Setter(Border.BackgroundProperty, Brush("#232A30"), "SlotFrame"));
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
        Background = Brush(selected ? "#45413D" : "#272D35"),
        BorderBrush = Brush(selected ? "#E3C184" : "#525458"),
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
        var grid = new UniformGrid { Columns = quickSlots.Length };
        for (var n = 0; n < quickSlots.Length; n++)
        {
            var slot = quickSlots[n];
            var amount = ItemCount(slot.Item);
            var label = $"{n + 1}  {SlotName(slot)}" + (slot.Item == Item.Empty ? "" : $"\n{(amount < 0 ? "∞" : amount.ToString())}");
            var tile = SlotButton("", n == activeSlot);
            tile.Content = ItemTile(slot.Item, amount, available: amount > 0, key: amount > 0 ? n + 1 : 0, subtitle: slot.Spell);
            tile.ToolTip = label;
            grid.Children.Add(tile);
        }
        hotbar.Child = grid;
        hotbar.Visibility = Visibility.Visible;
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
        if (button == MouseButton.Right && slot.Item is Item.LightScroll or Item.MendScroll or Item.ScreechScroll)
        {
            if (ItemCount(slot.Item) > 0)
                QueueCombat(slot.Item switch
                {
                    Item.LightScroll => CombatIntent.LearnLight,
                    Item.ScreechScroll => CombatIntent.LearnScreech,
                    _ => CombatIntent.LearnMend
                });
            return true;
        }
        if (button == MouseButton.Right && slot.Item is Item.Berries or Item.CookedMeat or Item.Stew)
        {
            QueueCombat(slot.Item switch
            {
                Item.Stew => CombatIntent.EatStew, Item.CookedMeat => CombatIntent.EatCookedMeat, _ => CombatIntent.EatBerries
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
            repeatingMining = NeedsPick(node.Kind) && (SelectedTool & SurvivalRules.Picks) != 0;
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
        _ => -1
    };

    private int ItemCount(Item item) => creativeMode && BuildingMaterial(item) is >= 0
        ? Math.Max(1, survivalStatus.MaterialCount(BuildingMaterial(item)))
        : item switch
    {
        Item.Sword => !networked || (survivalStatus.Tools & ToolsOwned.StoneSword) != 0 ? 1 : 0,
        Item.WoodenSword => (survivalStatus.Tools & ToolsOwned.WoodenSword) != 0 ? 1 : 0,
        Item.WoodenAxe => (survivalStatus.Tools & ToolsOwned.WoodenAxe) != 0 ? 1 : 0,
        Item.WoodenPick => (survivalStatus.Tools & ToolsOwned.WoodenPick) != 0 ? 1 : 0,
        Item.Stick => networked ? survivalStatus.Branches : 1,
        Item.Pick => (survivalStatus.Tools & ToolsOwned.StonePick) != 0 ? 1 : 0,
        Item.CopperPick => (survivalStatus.Tools & ToolsOwned.CopperPick) != 0 ? 1 : 0,
        Item.Axe => (survivalStatus.Tools & ToolsOwned.StoneAxe) != 0 ? 1 : 0,
        Item.TimberBlock or Item.StoneBlock or Item.Terracotta => networked
            ? survivalStatus.MaterialCount((int)item - (int)Item.TimberBlock) : 1,
        Item.Door => survivalStatus.Doors,
        Item.Chest => survivalStatus.Chests,
        Item.Campfire => survivalStatus.Campfires, Item.RawMeat => survivalStatus.RawMeat,
        Item.CookedMeat => survivalStatus.CookedMeat, Item.Stew => survivalStatus.Stew, Item.Petal => huntStatus.Petals,
        Item.Berries => survivalStatus.Berries, Item.Stone => survivalStatus.Stone, Item.Timber => survivalStatus.Timber,
        Item.Copper => survivalStatus.Copper, Item.Iron => survivalStatus.Iron, Item.Clay => survivalStatus.Clay,
        Item.RuneDust => travelStatus.RuneDust, Item.Feathers => huntStatus.Feathers,
        Item.Embers => networked ? currentEmbers : embers,
        Item.MendScroll => networked ? huntStatus.MendScrolls : mendScrolls,
        Item.Coal => survivalStatus.Coal, Item.LightScroll => huntStatus.LightScrolls, Item.ScreechScroll => huntStatus.ScreechScrolls, _ => 0
    };

    private byte currentEmbers;

    private static string SlotName(Slot slot) => slot.Item == Item.Stick && slot.Spell is not null
        ? slot.Spell : ItemName(slot.Item);

    private static string ItemName(Item item) => item switch
    {
        Item.Empty => "—", Item.StoneBlock => "Stone block", Item.TimberBlock => "Wooden plank",
        Item.Door => "Wooden door", Item.Sword => "Stone sword", Item.WoodenSword => "Wooden sword", Item.WoodenAxe => "Wooden axe",
        Item.WoodenPick => "Wooden pickaxe", Item.Axe => "Stone axe",
        Item.Pick => "Stone pickaxe", Item.CopperPick => "Copper pickaxe", Item.RuneDust => "Rune dust", Item.MendScroll => "Mend scroll", Item.LightScroll => "Light scroll", Item.ScreechScroll => "Screech scroll", Item.Chest => "Storage chest", Item.RawMeat => "Raw meat",
        Item.CookedMeat => "Cooked meat", Item.Stew => "Mushroom stew", Item.Petal => "Mend petal", _ => item.ToString()
    };
}
