using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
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
                if (frame == 7)
                {
                    EnterSoloCapture("Valley");
                    if (!playing || quickSlots.Any(slot => slot.Item != Item.Empty))
                        throw new InvalidOperationException("A named world inherited another world's hotbar.");
                    ExchangeCaptureAction();
                    starterGuideEnabled = false;
                    ToggleInventory();
                }
                if (frame == 15)
                {
                    ApplyHotbarDrop(8, new DataObject(ItemDrag, (byte)Item.Stick));
                    ApplyHotbarDrop(3, new DataObject(ItemDrag, (byte)Item.Timber));
                    if (quickSlots[8].Item != Item.Stick || quickSlots[3].Item != Item.Timber)
                        throw new InvalidOperationException("The pack could not assign arbitrary hotbar slots.");
                    SetHotbarSlot(8);
                    HandleCommand("/bind firebolt");
                }
                if (frame == 27)
                {
                    ApplyHotbarDrop(3, new DataObject(SlotDrag, 8));
                    if (quickSlots[3] != new Slot(Item.Stick, "Firebolt") || quickSlots[8].Item != Item.Timber)
                        throw new InvalidOperationException("Swapping items lost the bound spell or displaced item.");
                    ApplyPackDrop(new DataObject(SlotDrag, 8));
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
                if (frame == 47)
                {
                    PressCaptureButton("4 wooden planks");
                    ExchangeCaptureAction(CombatNotice.Crafted);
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
                    ToggleInventory();
                }

                if (frame == 70)
                {
                    ToggleWorldMap();
                    if (!mapOpen || FindCaptureButton(inventoryPanel, "Return to game") is null)
                        throw new InvalidOperationException("The map did not open from the game's inventory overlay.");
                }
                if (frame == 77 && (!HandleEscape() || mapOpen || inventoryOpen))
                    throw new InvalidOperationException("Escape did not close the map.");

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

        void EnterSoloCapture(string? name)
        {
            var world = OpenSoloHost(SoloSavePath(name)).GetAwaiter().GetResult();
            var snapshot = ConstructionWire.RequestAsync(BuildAction.Read, server: world).GetAwaiter().GetResult();
            BeginWorld(world, snapshot, name, interactive: false);
        }
    }
}
