using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureInventory(string directory)
    {
        soloProfileName = "inventory-check-" + Guid.NewGuid().ToString("N");
        var profileRoot = SoloRoot;
        var namedWorld = Path.Combine(profileRoot, "worlds", "Valley");
        Directory.CreateDirectory(namedWorld);
        preferencePath = Path.Combine(profileRoot, "profile.json");
        var save = Path.Combine(namedWorld, "world.json");
        File.WriteAllText(save, JsonSerializer.Serialize(new
        {
            Blocks = Array.Empty<WorldBlock>(), Plots = Array.Empty<LandPlot>(),
            Travel = new[]
            {
                new
                {
                    Player = PlayerIdentity.PublicId(localPlayerId),
                    Marks = new TravelPoint?[3], RuneDust = 0, BankGold = 0,
                    Survival = new { Branches = 3, Timber = 2, Stone = 5 }
                }
            }
        }));
        try
        {
            quickSlots[0] = new Slot(Item.Sword);
            ShowSoloWorlds();
            FindCaptureButton(panel, "Valley");
            Capture(directory, frame =>
            {
                if (frame == 5)
                {
                    ShowCreator();
                    var oldModel = avatar.Content;
                    FindCaptureButton(panel, "Ghost").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    if (species != AdventurerSpecies.Ghost || ReferenceEquals(oldModel, avatar.Content))
                        throw new InvalidOperationException("The Ghost button did not immediately switch the preview.");
                    FindCaptureButton(panel, "Ragdoll").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    if (species != AdventurerSpecies.Ragdoll)
                        throw new InvalidOperationException("The Ragdoll button did not switch the species back.");
                    ShowSoloWorlds();
                }
                if (frame == 7)
                {
                    EnterSoloCapture("Valley");
                    if (!playing || quickSlots.Any(slot => slot.Item != Item.Empty))
                        throw new InvalidOperationException("A named world inherited another world's hotbar.");
                    ExchangeCaptureAction();
                    starterGuideEnabled = false;
                    ToggleInventory();
                }
                if (frame == 9)
                {
                    VerifyFit(764, 500);
                    if (FindNamedButton(inventoryPanel, "Next recipe page") is not { } next)
                        throw new InvalidOperationException("Recipes had no page controls.");
                    next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    if (recipePage != 1)
                        throw new InvalidOperationException("The recipe list did not switch to the next page.");
                    FindNamedButton(inventoryPanel, "Previous recipe page")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                }
                if (frame == 15)
                {
                    Drop("Hotbar slot 9", new DataObject(ItemDrag, (byte)Item.Stick));
                    Drop("Hotbar slot 4", new DataObject(ItemDrag, (byte)Item.Timber));
                    if (quickSlots[8].Item != Item.Stick || quickSlots[3].Item != Item.Timber)
                        throw new InvalidOperationException("The pack could not assign arbitrary hotbar slots.");
                    SetHotbarSlot(8);
                    HandleCommand("/bind firebolt");
                }
                if (frame == 22)
                {
                    var stoneSlot = Array.IndexOf(packSlots, Item.Stone);
                    Drop("Empty pack slot 24", new DataObject(ItemDrag, (byte)Item.Stick));
                    Drop("Stone", new DataObject(ItemDrag, (byte)Item.Stick));
                    if (packSlots[stoneSlot] != Item.Stick || packSlots[23] != Item.Stone ||
                        ItemCount(Item.Stick) != 3 || ItemCount(Item.Stone) != 5)
                        throw new InvalidOperationException("Moving or swapping pack slots lost an item or changed its quantity.");
                }
                if (frame == 27)
                {
                    Drop("Hotbar slot 4", new DataObject(SlotDrag, 8));
                    if (quickSlots[3] != new Slot(Item.Stick, "Firebolt") || quickSlots[8].Item != Item.Timber)
                        throw new InvalidOperationException("Swapping items lost the bound spell or displaced item.");
                    Drop("Pack", new DataObject(SlotDrag, 8));
                    if (quickSlots[8].Item != Item.Empty || ItemCount(Item.Timber) != 2)
                        throw new InvalidOperationException("Clearing a shortcut affected the carried item.");
                    ApplyHotbarDrop(7, new DataObject(ItemDrag, (byte)Item.Sword));
                    if (quickSlots[7].Item != Item.Empty)
                        throw new InvalidOperationException("The hotbar accepted an item missing from the pack.");
                }
                if (frame == 40)
                {
                    recipeSearch = "wooden";
                    UpdateInventory();
                    FindCaptureButton(inventoryPanel, "4 wooden planks");
                }
                if (frame == 34)
                {
                    HandleCommand("/give self feather 5");
                    var grant = ExchangeCaptureAction().Combat;
                    if (!grant.IsOperator || grant.Hunt.Feathers != 5)
                        throw new InvalidOperationException("The solo owner could not grant feathers.");
                }
                if (frame == 36)
                {
                    Drop("Drop item", new DataObject(ItemDrag, (byte)Item.Feathers));
                    var drop = ExchangeCaptureAction(CombatNotice.ItemDropped).Combat;
                    if (drop.Hunt.Feathers != 0 || !drop.Bank.NearbySupplies)
                        throw new InvalidOperationException("Dropping a stack did not leave a recoverable bag.");
                    using var snapshot = JsonDocument.Parse(File.ReadAllText(save));
                    var expiry = snapshot.RootElement.GetProperty("Purses")[0].GetProperty("ExpiresAt").GetDateTimeOffset();
                    if (expiry <= DateTimeOffset.UtcNow.AddMinutes(4) || expiry > DateTimeOffset.UtcNow.AddMinutes(5))
                        throw new InvalidOperationException("Voluntary drops should persist with an expiry of five minutes.");
                }
                if (frame == 38)
                {
                    QueueCombat(CombatIntent.RecoverGold);
                    var recovered = ExchangeCaptureAction(CombatNotice.PurseRecovered).Combat;
                    if (recovered.Hunt.Feathers != 5 || recovered.Bank.NearbySupplies)
                        throw new InvalidOperationException("Recovering a bag did not restore the exact dropped amount.");
                }
                if (frame == 47)
                {
                    PressCaptureButton("4 wooden planks");
                    ExchangeCaptureAction(CombatNotice.Crafted);
                }
                if (frame == 51)
                {
                    OpenSkills();
                    var tiers = FindNamedButton(inventoryPanel, "Swordsmanship tiers") ??
                        throw new InvalidOperationException("The swordsmanship row had no tier button.");
                    tiers.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    if (selectedSkill != "Swordsmanship")
                        throw new InvalidOperationException("A skill card did not open its tier view.");
                }
                if (frame == 56)
                {
                    FindCaptureButton(inventoryPanel, "Back to skills").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    FindCaptureButton(inventoryPanel, "Back to inventory").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                }
                if (frame == 60)
                {
                    ShowCreator();
                    EnterSoloCapture(null);
                    var fresh = ExchangeCaptureAction().Combat;
                    if (fresh.Survival.Branches != 0 || fresh.Survival.TimberBlocks != 0 || ItemCount(Item.Sword) != 0)
                        throw new InvalidOperationException("Switching to the original world retained the named world's inventory.");
                    ShowCreator();
                    EnterSoloCapture("Valley");
                    ExchangeCaptureAction();
                    if (quickSlots[3] != new Slot(Item.Stick, "Firebolt") || survivalStatus.TimberBlocks != 4)
                        throw new InvalidOperationException("The named world did not retain crafting and its hotbar.");
                    var preferences = JsonSerializer.Deserialize<PreferenceFile>(File.ReadAllText(preferencePath))!;
                    if (preferences.PackSlots?[23] != Item.Stone || huntStatus.Feathers != 5)
                        throw new InvalidOperationException("Pack placement or the recovered stack did not survive a reload.");
                    ToggleInventory();
                }

                if (frame == 65)
                {
                    ToggleWorldMap();
                    if (!mapOpen || FindCaptureButton(inventoryPanel, "Return to game") is null)
                        throw new InvalidOperationException("The map did not open from the game's inventory overlay.");
                }
                if (frame == 67 && (!HandleEscape() || mapOpen || inventoryOpen))
                    throw new InvalidOperationException("Escape did not close the map.");
                if (frame == 68)
                {
                    HandleEscape();
                    var help = FindCaptureButton(pausePanel, "Help");
                    help.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    if (!helpOpen || FindCaptureButton(pausePanel, "Back to game menu") is null)
                        throw new InvalidOperationException("The guide did not open from the game menu.");
                }
                if (frame == 73)
                    FindCaptureButton(pausePanel, "Survival").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (frame == 78 && (!HandleEscape() || !paused || helpOpen))
                    throw new InvalidOperationException("Escape did not return to the game menu from Help.");
                if (frame == 79 && (!HandleEscape() || paused))
                    throw new InvalidOperationException("Escape did not resume the game.");

                if (playing)
                {
                    animationTime += 0.125;
                    ViewPlayer();
                }
                else
                    View(frame * 0.125);
            });
        }
        finally
        {
            using var host = SignalSoloHost();
            if (host is not null && !host.WaitForExit(6000))
                throw new InvalidOperationException("The inventory test host did not release its save.");
            if (Directory.Exists(namedWorld))
            {
                foreach (var file in Directory.EnumerateFiles(namedWorld))
                    File.Delete(file);
                Directory.Delete(namedWorld);
                Directory.Delete(Path.GetDirectoryName(namedWorld)!);
            }
            var originalSave = SoloSavePath(null);
            File.Delete(originalSave + ".lock");
            foreach (var file in Directory.EnumerateFiles(profileRoot))
                File.Delete(file);
            Directory.Delete(profileRoot);
        }

        void Drop(string name, IDataObject data)
        {
            root.UpdateLayout();
            var target = FindDropZone(inventoryPanel, name) ??
                throw new InvalidOperationException($"{name} was missing from the inventory layout.");
            var center = target.TranslatePoint(new Point(target.ActualWidth / 2, target.ActualHeight / 2), inventoryPanel);
            if (InventoryTarget(data, center)?.Tag is not DropZone zone)
                throw new InvalidOperationException($"{name} rejected a visual drop at {center}: " +
                    $"target {target.RenderSize}, panel {inventoryPanel.RenderSize}, payload {DraggedItem(data)}/{DraggedSlot(data)}, " +
                    $"hit {VisualTreeHelper.HitTest(inventoryPanel, center)?.VisualHit.GetType().Name}.");
            zone.Drop(data);
        }

        void VerifyFit(double width, double height)
        {
            root.Measure(new Size(width, height));
            root.Arrange(new Rect(0, 0, width, height));
            root.UpdateLayout();
            var content = (FrameworkElement)inventoryPanel.Child;
            var position = content.TranslatePoint(new Point(content.ActualWidth, content.ActualHeight), root);
            if (position.X > width || position.Y > height || content.DesiredSize.Height > content.ActualHeight + 1)
                throw new InvalidOperationException($"Inventory exceeds a {width} × {height} client area.");
            root.Measure(new Size(CanvasWidth, CanvasHeight));
            root.Arrange(new Rect(0, 0, CanvasWidth, CanvasHeight));
        }

        static Button? FindNamedButton(DependencyObject current, string name)
        {
            if (current is Button button && System.Windows.Automation.AutomationProperties.GetName(button) == name)
                return button;
            foreach (var child in LogicalTreeHelper.GetChildren(current).OfType<DependencyObject>())
                if (FindNamedButton(child, name) is { } match)
                    return match;
            return null;
        }

        static FrameworkElement? FindDropZone(DependencyObject from, string name)
        {
            if (from is FrameworkElement { Tag: DropZone } element &&
                System.Windows.Automation.AutomationProperties.GetName(element) == name)
                return element;
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(from); i++)
                if (FindDropZone(VisualTreeHelper.GetChild(from, i), name) is { } child)
                    return child;
            return null;
        }

        void EnterSoloCapture(string? name)
        {
            var world = OpenSoloHost(SoloSavePath(name)).GetAwaiter().GetResult();
            var snapshot = ConstructionWire.RequestAsync(BuildAction.Read, server: world).GetAwaiter().GetResult();
            BeginWorld(world, snapshot, name, interactive: false);
        }
    }
}
