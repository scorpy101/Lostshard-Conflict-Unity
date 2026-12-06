using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private sealed record InventoryGesture(IDataObject Item, FrameworkElement Icon, Point Origin, Action Click);
    private sealed record DropZone(Func<IDataObject, bool> Accepts, Action<IDataObject> Drop);
    private InventoryGesture? inventoryPointer;
    private bool carryingItem;
    private bool refreshAfterDrop;
    private readonly Canvas dragLayer = new() { IsHitTestVisible = false, Visibility = Visibility.Collapsed };
    private readonly Border dropHighlight = new()
    {
        Background = Brush("#425FAA88"), BorderBrush = Brush("#AED6B9"),
        BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(6)
    };
    private readonly Border dragIcon = new()
    {
        Width = 58, Height = 51, Padding = new Thickness(4), CornerRadius = new CornerRadius(8),
        BorderThickness = new Thickness(1), BorderBrush = Brush("#C6B07E"), Background = Brush("#F8253340")
    };

    private void InitializeInventoryPointer()
    {
        dragLayer.Children.Add(dropHighlight);
        dragLayer.Children.Add(dragIcon);
        root.Children.Add(dragLayer);
        Panel.SetZIndex(dragLayer, 14);
        root.PreviewMouseMove += MoveInventoryPointer;
        root.PreviewMouseLeftButtonUp += ReleaseInventoryPointer;
        root.LostMouseCapture += (_, e) =>
        {
            if (ReferenceEquals(e.OriginalSource, root) && inventoryPointer is not null)
                EndInventoryPointer();
        };
        Deactivated += (_, _) => EndInventoryPointer();
    }

    private void InventorySource(Button button, DataObject item, Func<FrameworkElement> icon, Action click,
        Func<bool>? ready = null)
    {
        button.Click += (_, _) => click();
        button.PreviewMouseLeftButtonDown += (_, e) =>
        {
            if (inventoryPointer is not null || ready?.Invoke() == false)
                return;
            var origin = e.GetPosition(root);
            if (!Mouse.Capture(root))
                return;
            inventoryPointer = new InventoryGesture(item, icon(), origin, click);
            e.Handled = true;
        };
    }

    private void MoveInventoryPointer(object sender, MouseEventArgs e)
    {
        if (inventoryPointer is not { } gesture)
            return;
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            EndInventoryPointer();
            return;
        }
        var pointer = e.GetPosition(root);
        var travel = pointer - gesture.Origin;
        if (!carryingItem && Math.Abs(travel.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(travel.Y) < SystemParameters.MinimumVerticalDragDistance)
            return;
        if (!carryingItem)
        {
            carryingItem = true;
            dragIcon.Child = gesture.Icon;
            dragLayer.Visibility = Visibility.Visible;
        }
        Canvas.SetLeft(dragIcon, Math.Clamp(pointer.X + 11, 0, Math.Max(0, root.ActualWidth - dragIcon.Width)));
        Canvas.SetTop(dragIcon, Math.Clamp(pointer.Y + 10, 0, Math.Max(0, root.ActualHeight - dragIcon.Height)));
        var target = InventoryTarget(gesture.Item, e.GetPosition(inventoryPanel));
        dropHighlight.Visibility = target is null ? Visibility.Collapsed : Visibility.Visible;
        if (target is { } valid)
        {
            var corner = valid.TranslatePoint(new Point(), root);
            Canvas.SetLeft(dropHighlight, corner.X);
            Canvas.SetTop(dropHighlight, corner.Y);
            dropHighlight.Width = valid.ActualWidth;
            dropHighlight.Height = valid.ActualHeight;
        }
        e.Handled = true;
    }

    private FrameworkElement? InventoryTarget(IDataObject data, Point point)
    {
        if (!new Rect(inventoryPanel.RenderSize).Contains(point))
            return null;
        for (var hit = VisualTreeHelper.HitTest(inventoryPanel, point)?.VisualHit; hit is Visual;
             hit = VisualTreeHelper.GetParent(hit))
        {
            if (hit is FrameworkElement { Tag: DropZone zone } target && zone.Accepts(data))
                return target;
            if (ReferenceEquals(hit, inventoryPanel))
                break;
        }
        return null;
    }

    private void ReleaseInventoryPointer(object sender, MouseButtonEventArgs e)
    {
        if (inventoryPointer is not { } gesture)
            return;
        var target = carryingItem ? InventoryTarget(gesture.Item, e.GetPosition(inventoryPanel)) : null;
        var click = !carryingItem;
        var redraw = refreshAfterDrop;
        EndInventoryPointer(redraw: false);
        if (target?.Tag is DropZone zone)
            zone.Drop(gesture.Item);
        else if (click)
            gesture.Click();
        else if (redraw && inventoryOpen)
            UpdateInventory();
        e.Handled = true;
    }

    private void EndInventoryPointer(bool redraw = true)
    {
        if (inventoryPointer is null)
            return;
        inventoryPointer = null;
        carryingItem = false;
        dragLayer.Visibility = Visibility.Collapsed;
        dragIcon.Child = null;
        if (Mouse.Captured == root)
            Mouse.Capture(null);
        var pending = refreshAfterDrop;
        refreshAfterDrop = false;
        if (redraw && pending && inventoryOpen)
            UpdateInventory();
    }
}
