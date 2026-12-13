using System.IO;
using System.Text.Json;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureQuarry(string directory)
    {
        var scratch = Path.Combine(Path.GetTempPath(), "lostshard-quarry-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(scratch);
        var save = Path.Combine(scratch, "world.json");
        File.WriteAllText(save, JsonSerializer.Serialize(new
        {
            Blocks = Array.Empty<WorldBlock>(), Plots = Array.Empty<LandPlot>(),
            Travel = new[]
            {
                new { Player = PlayerIdentity.PublicId(localPlayerId), Marks = new TravelPoint?[3],
                    Survival = new { Tools = ToolsOwned.StonePick, Mining = 10 } }
            }
        }));
        try
        {
            using var host = new IsolatedPlaytestHost(save);
            sessionServer = host.Target;
            captureServer = networked = true;
            StartPlay(false);
            EnterNetwork(ReadFromCapture(BuildAction.Read, default));
            starterGuideEnabled = false;
            Capture(directory, frame =>
            {
                if (frame == 0)
                {
                    position = GroundPoint(-8.5, 16.75);
                    LookAtResource(4);
                    ExchangeCaptureAction();
                    AssignSlot(0, Item.Pick);
                    SetHotbarSlot(0);
                }
                if (frame == 10)
                {
                    if (!TryUseHeldItem(MouseButton.Left))
                        throw new InvalidOperationException("The outcrop was unreachable with the stone pickaxe.");
                    var chip = ExchangeCaptureAction(CombatNotice.MiningChipped).Combat.Survival;
                    if (chip.StoneBlocks != 0 || chip.Stone != 0 || chip.Mining != 10)
                        throw new InvalidOperationException("A partial cut awarded building stone or Mining progress.");
                    Thread.Sleep(540);
                }
                if (frame == 20)
                {
                    if (!TryUseHeldItem(MouseButton.Left))
                        throw new InvalidOperationException("The outcrop did not receive the second strike.");
                    var mined = ExchangeCaptureAction(CombatNotice.Gathered).Combat;
                    if (mined.Survival.StoneBlocks != 1 || mined.Survival.Stone is < 3 or > 4 ||
                        mined.Survival.Mining != 11 || mined.Bank.CarriedGold != 0 ||
                        !craftNotice.Contains("building stone", StringComparison.Ordinal))
                        throw new InvalidOperationException("An experienced miner did not recover the expected building stone.");
                }
                if (frame == 48)
                {
                    host.Restart();
                    sessionServer = host.Target;
                    var (cell, approach) = FindFirstShelterSite();
                    position = approach;
                    if (ExchangeCaptureAction().Combat.Survival.StoneBlocks != 1)
                        throw new InvalidOperationException("Building stone did not survive reopening the world.");
                    var block = new WorldBlock(cell.X, cell.Y, cell.Z, 1);
                    var placedStone = ReadFromCapture(BuildAction.Place, block);
                    AcceptSnapshot(placedStone);
                    if (placedStone.Notice != BuildNotice.Changed || !SolidPlacedBlock(cell) ||
                        ExchangeCaptureAction().Combat.Survival.StoneBlocks != 0)
                        throw new InvalidOperationException("The recovered stone could not be placed normally.");
                    var center = cell.Corner + new Vector3D(BlockSize / 2, BlockSize / 2, BlockSize / 2);
                    var direction = center - CombatEye();
                    yaw = Math.Atan2(direction.X, direction.Z);
                    pitch = Math.Atan2(direction.Y, Math.Sqrt(direction.X * direction.X + direction.Z * direction.Z));
                }
                animationTime += 0.125;
                DrawSparring(0.125);
                ViewPlayer();
            });
        }
        finally
        {
            foreach (var file in new[] { save, save + ".tmp", save + ".lock" })
                File.Delete(file);
            Directory.Delete(scratch);
        }
    }
}
