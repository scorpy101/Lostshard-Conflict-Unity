using Lostshard.Protocol;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureControlsFrame(int frame)
    {
        switch (frame)
        {
            case < 10:
                if (frame is 0 or 3 or 6 or 9)
                {
                    species = (AdventurerSpecies)(frame / 3);
                    RefreshCreator();
                }
                orbitAngle = 0.37 + frame * Math.Tau / 9;
                View(frame * 0.125);
                if (avatar.Transform.Transform(new Point3D(0, 1.19, 0)) != new Point3D(0, 1.19, 0))
                    throw new InvalidOperationException("Character rotation moved its pivot.");
                return;
            case 10:
                if (!sessionServer.IsSolo)
                    localPlayerId = Guid.NewGuid();
                networked = true;
                StartPlay(interactive: false);
                EnterNetwork(ReadFromCapture(BuildAction.Read, default));
                position = new Point3D(-5.7, GroundAt(-5.7, 16.72), 16.72);
                LookAtResource(3);
                ExchangeCaptureAction();
                if (survivalStatus.Tools != ToolsOwned.None || survivalStatus.TimberBlocks != 0 ||
                    HeldItemModel() is not null || ItemCount(Item.Sword) != 0 || ItemCount(Item.Stick) != 0 ||
                    huntStatus.Feathers != 0 || travelStatus.BankGold != 0 || currentEmbers != 0)
                    throw new InvalidOperationException("A fresh character carried starter items.");
                var standing = position;
                var tree = SurvivalRules.Nodes[3];
                TryWalk(tree.X, tree.Z);
                if (position != standing)
                    throw new InvalidOperationException("The player passed through the trunk.");
                break;
            case 14 or 16 or 18 or 20 or 22:
                TryCaptureChop(CombatNotice.TreeChopped, (byte)((frame - 12) / 2));
                break;
            case 24:
                TryCaptureChop(CombatNotice.TreeFelled, TreeState.Felled);
                if (!TimberInReach || survivalStatus.Timber != 0)
                    throw new InvalidOperationException("Punching the base did not drop timber.");
                break;
            case 29:
                QueueCombat(CombatIntent.LootTree);
                ExchangeCaptureAction(CombatNotice.TimberCollected);
                if (survivalStatus.Timber != 5)
                    throw new InvalidOperationException("Collecting the tree did not award timber.");
                break;
            case 33:
                ToggleInventory();
                break;
            case 36 or 38:
                CaptureCraft("4 wooden planks");
                break;
            case 41:
                CaptureCraft("4 sticks");
                break;
            case 45:
                CaptureCraft("Wooden pickaxe");
                if (quickSlots.Any(slot => slot.Item != Item.Empty))
                    throw new InvalidOperationException("Crafting filled a slot without the player's input.");
                AssignSlot(0, Item.WoodenPick);
                if (SelectedTool != ToolsOwned.WoodenPick || HeldItemModel() != woodenPick)
                    throw new InvalidOperationException("The assigned wooden pickaxe was not equipped.");
                break;
            case 48:
                HandleEscape();
                break;
            case >= 49 and <= 51:
                SetGatherCamera(4, frame, 49, 51, -8.5, 16.75);
                ExchangeCaptureAction();
                break;
            case 53:
                MineCaptureStone();
                if (survivalStatus.Stone != 3 || survivalStatus.Mining != 1)
                    throw new InvalidOperationException("The wooden pickaxe did not mine stone.");
                break;
            case 56:
                ToggleInventory();
                break;
            case 60:
                CaptureCraft("Stone pickaxe");
                AssignSlot(1, Item.Pick);
                if (ItemCount(Item.Pick) != 1 || survivalStatus.Stone != 0)
                    throw new InvalidOperationException("The stone recipe did not upgrade tool progression.");
                break;
            case 65:
                HandleEscape();
                SetHotbarSlot(1);
                if (SelectedTool != ToolsOwned.StonePick || HeldItemModel() != stonePick)
                    throw new InvalidOperationException("The stone pickaxe was not equipped.");
                ToggleCamera();
                break;
            case 69:
                if (!HandleEscape() || !paused || Cursor != Cursors.Arrow || mouseCentered)
                    throw new InvalidOperationException("Escape did not release mouse look and open the game menu.");
                break;
            case 72:
                FindCaptureButton(pausePanel, "Settings").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (!settingsOpen || settingsPanel.Visibility != Visibility.Visible)
                    throw new InvalidOperationException("The Settings button did not open settings.");
                break;
            case 75:
                if (!HandleEscape() || settingsOpen || pausePanel.Visibility != Visibility.Visible)
                    throw new InvalidOperationException("Escape did not return from settings to the game menu.");
                break;
            case 77:
                FindCaptureButton(pausePanel, "Return to game").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (paused || Cursor != Cursors.None || mouseCentered)
                    throw new InvalidOperationException("Returning to game did not reset mouse look.");
                break;
        }
        animationTime += 0.125;
        DrawSparring(0.125);
        ViewPlayer();
    }

    private void GatherCaptureTimber()
    {
        position = new Point3D(-5.7, GroundAt(-5.7, 16.72), 16.72);
        LookAtResource(3);
        ExchangeCaptureAction();
        var tree = AimTree()?.Tree ?? throw new InvalidOperationException("No tree was in reach for the timber check.");
        var chunk = ForestRules.ChunkAt(tree.X, tree.Z);
        var before = CanopyShadowVertices();
        for (byte swing = 1; swing <= 6; swing++)
            TryCaptureChop(swing == 6 ? CombatNotice.TreeFelled : CombatNotice.TreeChopped,
                swing == 6 ? TreeState.Felled : swing);
        if (CanopyShadowVertices() >= before)
            throw new InvalidOperationException("The felled canopy still cast its standing shadow.");
        QueueCombat(CombatIntent.LootTree);
        ExchangeCaptureAction(CombatNotice.TimberCollected);

        int CanopyShadowVertices() =>
            ((MeshGeometry3D)((GeometryModel3D)DrawForestShadows(chunk).Children[0]).Geometry).Positions.Count;
    }

    private void CraftCaptureWoodenSword()
    {
        GatherCaptureTimber();
        foreach (var recipe in new[] { CombatIntent.CraftTimberBlocks, CombatIntent.CraftSticks, CombatIntent.CraftWoodenSword })
        {
            QueueCombat(recipe);
            ExchangeCaptureAction(CombatNotice.Crafted);
        }
        AssignSlot(0, Item.WoodenSword);
        SetHotbarSlot(0);
    }

    private void MineCaptureStone()
    {
        var original = survivalStatus;
        for (var strike = 0; strike < 3; strike++)
        {
            Thread.Sleep(510);
            if (!TryUseHeldItem(MouseButton.Left))
                throw new InvalidOperationException("The wooden pickaxe did not hit the stone.");
            ExchangeCaptureAction(strike == 2 ? CombatNotice.Gathered : CombatNotice.MiningChipped);
            if (strike < 2 && (survivalStatus.Stone != original.Stone || survivalStatus.Mining != original.Mining ||
                survivalStatus.Exhausted != original.Exhausted))
                throw new InvalidOperationException("An unfinished mining strike granted loot, skill, or depleted the rock.");
        }
    }

    private void CaptureCraft(string name)
    {
        if (recipeSearchInput is null)
            throw new InvalidOperationException("The inventory did not show its crafting panel.");
        PressCaptureRecipe(name);
        ExchangeCaptureAction(CombatNotice.Crafted);
    }

    private void TryCaptureChop(CombatNotice expected, byte lower)
    {
        Thread.Sleep(505);
        var hit = AimTree();
        if (hit is not { Upper: false } target || !TryUseHeldItem(MouseButton.Left))
            throw new InvalidOperationException("The player could not hit the trunk base.");
        ExchangeCaptureAction(expected);
        if (treeStates.GetValueOrDefault(target.Tree.Id).Lower != lower)
            throw new InvalidOperationException("The latest chop applied the wrong amount of damage.");
    }

    private PresenceUpdate ExchangeCaptureAction(CombatNotice expected = CombatNotice.None)
    {
        var pose = LocalPose();
        var intent = pendingCombatIntent;
        var text = pendingCombatText;
        pendingCombatIntent = CombatIntent.None;
        pendingCombatText = "";
        var update = Task.Run(() => PresenceWire.ExchangeAsync(pose, intent, text, sessionServer)).GetAwaiter().GetResult();
        if (expected != CombatNotice.None && update.Combat.Notice != expected)
            throw new InvalidOperationException($"{intent}: expected {expected}, received {update.Combat.Notice}.");
        PresentTrees(update.Trees);
        PresentLootPiles(update.LootPiles);
        PresentSparring(update.Combat);
        return update;
    }

    private static Button FindCaptureButton(DependencyObject root, string title)
    {
        return Find(root) ?? throw new InvalidOperationException($"Could not find enabled button {title}.");

        Button? Find(DependencyObject node)
        {
            if (node is Button { IsEnabled: true, Content: string text } &&
                text.StartsWith(title, StringComparison.Ordinal))
                return (Button)node;
            foreach (var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>())
                if (Find(child) is { } match)
                    return match;
            return null;
        }
    }
}
