using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private sealed partial class ConflictWalk
    {
        internal static void Capture(string directory)
        {
            Directory.CreateDirectory(directory);
            var test = new ConflictWalk(AdventurerSpecies.FlameSkull, capture: true) { ShowInTaskbar = false };
            test.Show();
            test.UpdateLayout();
            try
            {
                test.CaptureExpedition(directory);
                string?[] previous = new string?[2];
                for (var seedIndex = 0; seedIndex < test.settings.Seeds.Length; seedIndex++)
                {
                    test.ChangeSeed(test.settings.Seeds[seedIndex]);
                    test.SelectSpecies(seedIndex == 0 ? AdventurerSpecies.FlameSkull : AdventurerSpecies.Lizard);
                    var village = test.world.Sites[1];
                    var order = test.world.Sites[0];
                    var quarry = test.world.Sites[3];
                    previous[seedIndex] = $"{village.X:F3},{village.Z:F3}/{quarry.X:F3},{quarry.Z:F3}";
                    var bridgeZ = test.world.CrossingZ;
                    var riverX = test.world.Road(bridgeZ);
                    if (!test.world.OnBridge(riverX, bridgeZ) ||
                        test.world.WalkSurface(riverX, bridgeZ) <= test.world.RiverLevel + 0.5 ||
                        test.world.Height(riverX, bridgeZ) >= test.world.RiverLevel)
                        throw new InvalidOperationException("The bridge did not span the river on walkable footing.");
                    test.PumpChunks();
                    if (test.activeChunk is { } background)
                    {
                        var result = background.GetAwaiter().GetResult();
                        if (!result.Mesh.IsFrozen)
                            throw new InvalidOperationException("A streamed mesh was not safe to transfer to the render thread.");
                        test.PumpChunks();
                        if (!test.chunks.ContainsKey(result.Cell))
                            throw new InvalidOperationException("The background chunk did not reach the renderer.");
                    }
                    test.Shot(directory, $"seed-{seedIndex + 1}-order", test.world.Road(18) + 0.25,
                        18, order.X, order.Z, 0.16);
                    var guardZ = order.Z + 2.22;
                    test.WalkTo(test.world.Road(guardZ) + 3.38, guardZ);
                    test.Draw(0.4, 0);
                    test.Interact();
                    if (!test.notice.StartsWith("Order guard", StringComparison.Ordinal))
                        throw new InvalidOperationException("The gate guard could not be spoken to.");
                    test.WalkTo(order.X, order.Z);
                    if (!test.InteractExpedition() || !test.expeditionPack.HuntActive ||
                        !test.notice.StartsWith("Hunt accepted", StringComparison.Ordinal))
                        throw new InvalidOperationException("The player could not accept a Cragwolf hunt contract in Order.");
                    test.Draw(0.3, 0);
                    test.WriteFrame(directory, "contract-accepted");
                    test.Shot(directory, $"seed-{seedIndex + 1}-bridge", test.world.Road(bridgeZ - 8) - 0.7,
                        bridgeZ - 8, riverX, bridgeZ + 5);
                    var mill = ConflictWaterside.Mill(test.world).Axle;
                    test.Shot(directory, $"seed-{seedIndex + 1}-mill", riverX + (mill.X - riverX) * 0.36,
                        mill.Z - 10, mill.X, mill.Z);
                    test.Shot(directory, $"seed-{seedIndex + 1}-village", village.X * 0.38 + test.world.Road(village.Z - 10) * 0.62,
                        village.Z - 10, village.X, village.Z);
                    test.Shot(directory, $"seed-{seedIndex + 1}-wayhouse", village.X - 3.6, village.Z - 5.2,
                        village.X, village.Z);
                    var remote = test.world.RemoteVillage;
                    if (test.world.ForkRoad(remote.Z) is not { } remoteRoad ||
                        Math.Abs(remoteRoad - test.world.Road(remote.Z)) < 20 ||
                        Math.Abs(test.world.ForkRoad(test.world.ForkStart)!.Value - test.world.Road(test.world.ForkStart)) > 0.01 ||
                        Math.Abs(test.world.ForkRoad(test.world.ForkEnd)!.Value - test.world.Road(test.world.ForkEnd)) > 0.01)
                        throw new InvalidOperationException("The remote settlement route did not connect to both forks.");
                    var turn = remote.Z - 10;
                    test.Shot(directory, $"seed-{seedIndex + 1}-remote-village", test.world.ForkRoad(turn) ?? remoteRoad,
                        turn, remote.X, remote.Z, 0.10);
                    if (seedIndex == 0)
                    {
                        test.night = true;
                        test.UpdateLighting();
                        test.Shot(directory, "wayhouse-night", village.X - 3.6, village.Z - 5.2, village.X, village.Z);
                        test.night = false;
                        test.UpdateLighting();
                    }
                    test.WalkTo(quarry.X, quarry.Z - 2);
                    for (var strike = 0; strike < ConflictWalk.QuarryStrikes; strike++)
                        test.Interact();
                    if (!test.mined || test.expeditionPack.BuildMaterials < ConflictWalk.QuarryYield)
                        throw new InvalidOperationException("The roadside vein did not yield the saved building stone after being mined.");
                    var portal = test.world.Portal;
                    test.Shot(directory, $"seed-{seedIndex + 1}-portal", test.world.Road(portal.Z - 9),
                        portal.Z - 9, portal.X, portal.Z);
                    test.WalkTo(portal.X, portal.Z - 2);
                    test.Interact();
                    if (test.world.PortalExit.Distance(test.x, test.z) > 4)
                        throw new InvalidOperationException("The crossing never reached the destination.");
                    test.Interact();
                    if (test.world.Portal.Distance(test.x, test.z) > 4)
                        throw new InvalidOperationException("The return crossing never reached the guard post.");
                    var chaos = test.world.Sites[^1];
                    test.Shot(directory, $"seed-{seedIndex + 1}-chaos", test.world.Road(chaos.Z - 17),
                        chaos.Z - 17, chaos.X, chaos.Z, 0.18);
                    for (var offset = 0; offset < 180; offset += 2)
                    {
                        var nextZ = 12 + offset;
                        test.WalkTo(test.world.Road(nextZ), nextZ);
                        test.FillChunks(4);
                        var max = 2 * test.settings.FarRadius + 1;
                        if (test.chunks.Count > max * max || !test.chunks.ContainsKey(test.currentCell))
                            throw new InvalidOperationException("Chunk streaming lost the active cell or exceeded its radius.");
                    }
                    var motion = Path.Combine(directory, $"seed-{seedIndex + 1}-walk");
                    Directory.CreateDirectory(motion);
                    test.WalkTo(test.world.Road(village.Z - 15.56), village.Z - 15.56);
                    test.travelStride = test.travelGait = 0;
                    for (var frame = 0; frame < 32; frame++)
                    {
                        var along = village.Z - 15 + frame * 0.56;
                        var oldX = test.x;
                        var oldZ = test.z;
                        test.WalkTo(test.world.Road(along), along);
                        test.yaw = test.HeadingTowardRoad();
                        test.AdvanceTravelPose(oldX, oldZ, 0.16);
                        test.FillChunks(frame == 0 ? int.MaxValue : 3);
                        test.Draw(frame * 0.16, test.travelGait);
                        test.WriteFrame(motion, $"frame-{frame:D2}");
                    }
                    var stoppedPhase = test.travelStride;
                    if (test.travelGait < 0.20)
                        throw new InvalidOperationException("Walking did not produce a locomotion pose.");
                    for (var settle = 0; settle < 40; settle++)
                        test.AdvanceTravelPose(test.x, test.z, 0.016);
                    if (test.travelStride != stoppedPhase || test.travelGait > 0.02)
                        throw new InvalidOperationException("The moving pose did not settle after movement stopped.");
                }
                if (previous[0] == previous[1])
                    throw new InvalidOperationException("The seeds generated the same village and quarry.");
                test.ToggleDistance();
                test.FillChunks(int.MaxValue);
                var shortWidth = test.ViewRadius * 2 + 1;
                if (test.chunks.Count > shortWidth * shortWidth)
                    throw new InvalidOperationException("Near view did not reduce the active terrain.");
                test.ToggleDistance();
                test.FillChunks(int.MaxValue);
                var fullWidth = test.ViewRadius * 2 + 1;
                if (test.chunks.Count != fullWidth * fullWidth)
                    throw new InvalidOperationException("Full view did not restore the distant terrain.");
                test.CaptureHomestead(directory);
                test.CaptureSpeciesEffects(directory);
                test.SetOverlay(false);
                test.frontView = false;
                var scenic = test.world.Sites[1];
                test.Shot(directory, "wayhouse-clean", test.world.Road(scenic.Z - 6) - 0.25,
                    scenic.Z - 6, scenic.X, scenic.Z);
            }
            finally { test.Close(); }
        }

        private void CaptureSpeciesEffects(string directory)
        {
            ChangeSeed(settings.Seeds[0]);
            var z = world.CrossingZ + 4.3;
            WalkTo(world.Road(z) + 0.38, z);
            FillChunks(int.MaxValue);
            yaw = Math.PI + HeadingTowardRoad();
            tilt = 0.02;
            frontView = true;
            foreach (var choice in new[] { AdventurerSpecies.FlameSkull, AdventurerSpecies.Ghost })
            {
                SelectSpecies(choice);
                var frames = Path.Combine(directory, choice == AdventurerSpecies.Ghost ? "ghost-glow" : "flame-embers");
                Directory.CreateDirectory(frames);
                for (var frame = 0; frame < 28; frame++)
                {
                    Draw(frame * 0.105, 0);
                    WriteFrame(frames, $"frame-{frame:D2}");
                }
            }
        }

        private void Shot(string directory, string file, double fromX, double fromZ, double toX, double toZ, double pitch = 0.04)
        {
            WalkTo(fromX, fromZ);
            FillChunks(int.MaxValue);
            yaw = Math.Atan2(toX - fromX, toZ - fromZ);
            tilt = pitch;
            Draw(0.37, 0);
            WriteFrame(directory, file);
        }

        private void WriteFrame(string directory, string file)
        {
            surface.UpdateLayout();
            var bitmap = new RenderTargetBitmap((int)surface.ActualWidth, (int)surface.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(surface);
            var image = new PngBitmapEncoder();
            image.Frames.Add(BitmapFrame.Create(bitmap));
            using var output = File.Create(Path.Combine(directory, file + ".png"));
            image.Save(output);
        }
    }
}
