using System.IO;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private const string ChestDragFormat = "Lostshard.ChestItem";
    private bool hasPlacedChests;
    private bool chestBusy;
    private WorldBlock? openChest;

    private WorldBlock? AimChest()
    {
        if (!hasPlacedChests || FindBuildTarget() is not { HitsBlock: true } target ||
            placed.GetValueOrDefault(target.Hit) != ChestBlock.Material)
            return null;
        var center = target.Hit.Corner + new Vector3D(BlockSize / 2, BlockSize * 0.42, BlockSize / 2);
        return (center - CombatEye()).Length <= 3.8
            ? new WorldBlock(target.Hit.X, target.Hit.Y, target.Hit.Z, ChestBlock.Material)
            : null;
    }

    private bool UseAimedChest()
    {
        if (AimChest() is not { } block)
            return false;
        if (!chestBusy)
            _ = ChangeChest(block);
        return true;
    }

    private async Task ChangeChest(WorldBlock block, ChestAction action = ChestAction.Read, ChestItem item = default)
    {
        if (chestBusy)
            return;
        chestBusy = true;
        var epoch = networkEpoch;
        try
        {
            var quantity = (byte)(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? 5 : 1);
            var reply = await ChestWire.ExchangeAsync(block, localPlayerId, action, item, quantity, sessionServer);
            var vault = block == ChestBlock.BankVault;
            if (epoch != networkEpoch || (action == ChestAction.Read ? inventoryOpen && !(vault && bankMenu) : openChest != block))
                return;
            if (reply.Notice is ChestNotice.Locked or ChestNotice.Missing or ChestNotice.TooFar)
            {
                if (openChest == block && inventoryOpen)
                    ToggleInventory();
                ShowCommandNotice(reply.Notice switch
                {
                    ChestNotice.Locked => "That chest is locked.",
                    ChestNotice.Missing => "That chest has been removed.",
                    _ => vault ? "Move to a bank counter." : "Stand closer with a clear view of the chest."
                });
                return;
            }
            PresentChest(block, reply);
            nextPresence = 0;
        }
        catch (Exception error) when (error is IOException or SocketException or OperationCanceledException)
        {
            if (epoch == networkEpoch)
                ShowCommandNotice("Could not reach the chest. Try again.");
        }
        finally
        {
            if (epoch == networkEpoch)
                chestBusy = false;
        }
    }

    private void PresentChest(WorldBlock block, ChestReply reply)
    {
        if (!inventoryOpen)
            ToggleInventory();
        openChest = block;
        bankMenu = false;
        inventoryPanel.Width = 540;
        var panel = new StackPanel();
        var vault = block == ChestBlock.BankVault;
        panel.Children.Add(Label(vault ? "Personal bank chest" : reply.Locked ? "Locked storage chest" : "Storage chest",
            23, "#F2E2B4"));
        panel.Children.Add(Label("Click or drag to move one item. Hold Shift to move five.", 12, "#CDE4D9"));
        var shelves = new UniformGrid { Columns = 2 };
        shelves.Children.Add(ChestColumn("Your pack", reply.Carried, ChestAction.Store));
        shelves.Children.Add(ChestColumn(vault ? "In your vault" : "In this chest", reply.Stored, ChestAction.Take));
        panel.Children.Add(shelves);
        if (reply.Notice == ChestNotice.SaveFailed)
            panel.Children.Add(Label("The server could not save the change.", 12, "#FFD597"));
        else if (reply.Notice == ChestNotice.NothingToMove)
            panel.Children.Add(Label("There is no room or none of that item remains.", 12, "#FFD597"));
        if (reply.CanLock)
        {
            AddInventoryAction(panel, reply.Locked ? "Unlock chest" : "Lock chest", () => _ = ChangeChest(block, ChestAction.ToggleLock));
            panel.Children.Add(Label("Locked storage follows your plot permissions.", 12, "#CDE4D9"));
        }
        AddInventoryAction(panel, "Close", ToggleInventory);
        inventoryPanel.Child = panel;

        StackPanel ChestColumn(string title, byte[] counts, ChestAction action)
        {
            var column = new StackPanel { Margin = new Thickness(0, 8, 10, 8), AllowDrop = true, Background = Brush("#101A1C") };
            column.DragOver += (_, e) =>
            {
                e.Effects = ChestDrag(e.Data, action).HasValue ? DragDropEffects.Move : DragDropEffects.None;
                e.Handled = true;
            };
            column.Drop += (_, e) =>
            {
                if (ChestDrag(e.Data, action) is { } transfer)
                    _ = ChangeChest(block, transfer.Action, transfer.Item);
                e.Handled = true;
            };
            column.Children.Add(Label(title, 15, "#F2E2B4"));
            var items = new StackPanel();
            foreach (var value in Enum.GetValues<ChestItem>())
            {
                var count = counts[(int)value];
                if (count == 0)
                    continue;
                var item = value switch
                {
                    ChestItem.Timber => Item.Timber, ChestItem.Planks => Item.TimberBlock, ChestItem.Sticks => Item.Stick,
                    ChestItem.Stone => Item.Stone, ChestItem.Copper => Item.Copper, ChestItem.Iron => Item.Iron,
                    ChestItem.Coal => Item.Coal, ChestItem.RuneDust => Item.RuneDust, ChestItem.LightScroll => Item.LightScroll,
                    ChestItem.RawMeat => Item.RawMeat, ChestItem.ScreechScroll => Item.ScreechScroll,
                    ChestItem.Stew => Item.Stew, _ => Item.CookedMeat
                };
                var button = new Button { Content = $"{ItemName(item)}  ×{count}", Margin = new Thickness(0, 3, 4, 0) };
                Point? start = null;
                button.PreviewMouseLeftButtonDown += (_, e) => start = e.GetPosition(button);
                button.PreviewMouseMove += (_, e) =>
                {
                    if (chestBusy || start is not { } origin || e.LeftButton != MouseButtonState.Pressed ||
                        (e.GetPosition(button) - origin).Length < SystemParameters.MinimumHorizontalDragDistance)
                        return;
                    start = null;
                    DragDrop.DoDragDrop(button, new DataObject(ChestDragFormat, (action, value)), DragDropEffects.Move);
                };
                button.Template = gameButtonTemplate;
                button.Click += (_, _) => _ = ChangeChest(block, action, value);
                items.Children.Add(button);
            }
            if (items.Children.Count == 0)
                items.Children.Add(Label("Empty", 12, "#CDE4D9"));
            column.Children.Add(new ScrollViewer { MaxHeight = 256, Content = items, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            return column;
        }
    }

    private static (ChestAction Action, ChestItem Item)? ChestDrag(IDataObject data, ChestAction columnAction) =>
        data.GetData(ChestDragFormat) is ValueTuple<ChestAction, ChestItem> item && item.Item1 != columnAction
            ? item : null;

    private static Model3D HeldChest()
    {
        var model = new Blocks();
        DrawChestModel(model, new Point3D(-0.18, -0.23, -0.18), 0.36);
        return model.Build();
    }

    private static void DrawChestModel(Blocks model, Point3D at, double size)
    {
        Box(0.055, 0.015, 0.075, 0.89, 0.58, 0.85, "#8D603F");
        Box(0.023, 0.55, 0.05, 0.954, 0.18, 0.90, "#B38352");
        Box(0.112, 0.73, 0.087, 0.776, 0.13, 0.83, "#A4734A");
        foreach (var side in new[] { 0.165, 0.75 })
            Box(side, 0.08, 0.055, 0.086, 0.62, 0.89, "#5D4E51");
        foreach (var front in new[] { 0.016, 0.916 })
            Box(0.423, 0.43, front, 0.154, 0.20, 0.072, "#D1AA64");

        void Box(double x, double y, double z, double width, double height, double depth, string color) =>
            model.Box(at.X + x * size, at.Y + y * size, at.Z + z * size, width * size, height * size, depth * size, color);
    }
}
