using System.IO;
using System.Text.Json;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureStorage(string directory, bool vaultOnly = false)
    {
        var testDirectory = Path.Combine(Path.GetTempPath(), "lostshard-storage-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(testDirectory);
        var save = Path.Combine(testDirectory, "world.json");
        File.WriteAllText(save, JsonSerializer.Serialize(new
        {
            Blocks = Array.Empty<WorldBlock>(), Plots = Array.Empty<LandPlot>(),
            Travel = new[]
            {
                new
                {
                    Player = PlayerIdentity.PublicId(localPlayerId), Marks = new TravelPoint?[3],
                    RuneDust = 0, BankGold = 0, Survival = new { Iron = 4, TimberBlocks = 10 }
                }
            }
        }));

        IsolatedPlaytestHost? host = null;
        try
        {
            host = new IsolatedPlaytestHost(save);
            sessionServer = host.Target;
            networked = true;
            captureServer = true;
            StartPlay(false);
            EnterNetwork(ReadFromCapture(BuildAction.Read, default));
            starterGuideEnabled = false;
            if (vaultOnly)
            {
                CaptureVault(directory, () =>
                {
                    host.Restart();
                    sessionServer = host.Target;
                });
                return;
            }
            position = new Point3D(-11.2, GroundAt(-11.2, 5.4), 5.4);
            var target = CellAt(new Point3D(-10.875, GroundAt(-10.875, 3.375), 3.375));
            var block = new WorldBlock(target.X, target.Y + 1, target.Z, ChestBlock.Material);
            var center = new Cell(block.X, block.Y, block.Z).Corner + new Vector3D(BlockSize / 2, BlockSize * 0.42, BlockSize / 2);
            var look = center - CombatEye();
            yaw = Math.Atan2(look.X, look.Z);
            pitch = Math.Atan2(look.Y, Math.Sqrt(look.X * look.X + look.Z * look.Z));
            var guest = LocalPose() with { Id = Guid.NewGuid() };

            Capture(directory, frame =>
            {
                ExchangeCaptureAction();
                switch (frame)
                {
                    case 0:
                        if (ReadFromCapture(BuildAction.Claim, default).Notice != BuildNotice.Changed)
                            throw new InvalidOperationException("Could not claim the storage test plot.");
                        recipeSearch = "storage chest";
                        ToggleInventory();
                        break;
                    case 6:
                        PressCaptureRecipe("Storage chest");
                        if (ExchangeCaptureAction(CombatNotice.Crafted).Combat.Survival.Chests != 1)
                            throw new InvalidOperationException("The storage recipe failed.");
                        ToggleInventory();
                        break;
                    case 12:
                        var placedChest = ReadFromCapture(BuildAction.Place, block);
                        if (placedChest.Notice != BuildNotice.Changed)
                            throw new InvalidOperationException($"Chest placement failed: {placedChest.Notice}.");
                        AcceptSnapshot(placedChest);
                        if (AimChest() != block)
                            throw new InvalidOperationException("The placed chest could not be aimed at.");
                        break;
                    case 19:
                        PresentChest(block, Request(ChestNotice.None));
                        break;
                    case 26:
                        var stowed = Request(ChestNotice.Changed, ChestAction.Store, 4);
                        if (stowed.Stored[(int)ChestItem.Iron] != 4 || stowed.Carried[(int)ChestItem.Iron] != 0 ||
                            ReadFromCapture(BuildAction.Remove, block).Notice != BuildNotice.ChestNotEmpty)
                            throw new InvalidOperationException("Storage or the nonempty break check failed.");
                        PresentChest(block, stowed);
                        break;
                    case 33:
                        RefreshGuest();
                        if (Request(ChestNotice.Changed, ChestAction.Take, 1, guest.Id).Stored[(int)ChestItem.Iron] != 3)
                            throw new InvalidOperationException("An intruder could not loot an unlocked chest.");
                        PresentChest(block, Request(ChestNotice.Changed, ChestAction.ToggleLock));
                        Request(ChestNotice.Locked, ChestAction.Take, 1, guest.Id);
                        var wall = block with { Z = block.Z + 1, Material = 0 };
                        var upper = wall with { Y = wall.Y + 1 };
                        if (ReadFromCapture(BuildAction.Place, wall).Notice != BuildNotice.Changed ||
                            ReadFromCapture(BuildAction.Place, upper).Notice != BuildNotice.Changed)
                            throw new InvalidOperationException("Could not set up the chest visibility check.");
                        Request(ChestNotice.TooFar, ChestAction.Take, 1, guest.Id);
                        FinishCaptureBreak(BuildAction.Remove, upper, LocalPose());
                        AcceptSnapshot(FinishCaptureBreak(BuildAction.Remove, wall, LocalPose()));
                        break;
                    case 48:
                        host.Restart();
                        sessionServer = host.Target;
                        AcceptSnapshot(ConstructionWire.RequestAsync(BuildAction.Read, server: sessionServer).GetAwaiter().GetResult());
                        ExchangeCaptureAction();
                        RefreshGuest();
                        Request(ChestNotice.Locked, player: guest.Id);
                        var stored = Request(ChestNotice.None);
                        if (!stored.Locked || stored.Stored[(int)ChestItem.Iron] != 3)
                            throw new InvalidOperationException("The chest contents and lock did not survive a restart.");
                        PresentChest(block, stored);
                        break;
                    case 58:
                        var returned = Request(ChestNotice.Changed, ChestAction.Take, 3);
                        if (returned.Carried[(int)ChestItem.Iron] != 3 || returned.Stored[(int)ChestItem.Iron] != 0)
                            throw new InvalidOperationException("Withdrawing stored iron did not return it to the pack.");
                        PresentChest(block, returned);
                        break;
                    case 71:
                        ToggleInventory();
                        var removed = FinishCaptureBreak(BuildAction.Remove, block, LocalPose());
                        AcceptSnapshot(removed);
                        if (removed.Notice != BuildNotice.Changed || ExchangeCaptureAction().Combat.Survival.Chests != 1)
                            throw new InvalidOperationException("An empty chest did not return to the pack.");
                        break;
                }
                ViewPlayer();
            });

            void RefreshGuest() =>
                PresenceWire.ExchangeAsync(guest, server: sessionServer).GetAwaiter().GetResult();

            ChestReply Request(ChestNotice expected, ChestAction action = ChestAction.Read, byte count = 1, Guid? player = null)
            {
                var reply = ChestWire.ExchangeAsync(block, player ?? localPlayerId, action, ChestItem.Iron, count, sessionServer)
                    .GetAwaiter().GetResult();
                if (reply.Notice != expected)
                    throw new InvalidOperationException($"Chest {action}: expected {expected}, received {reply.Notice}.");
                return reply;
            }
        }
        finally
        {
            host?.Dispose();
            File.Delete(save);
            File.Delete(save + ".tmp");
            File.Delete(save + ".lock");
            Directory.Delete(testDirectory);
        }

    }
}
