using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CapturePublicCrossing(string directory)
    {
        var temp = Path.Combine(Path.GetTempPath(), "lostshard-crossing-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        var save = Path.Combine(temp, "world.json");
        var wanted = Guid.NewGuid();
        File.WriteAllText(save, JsonSerializer.Serialize(new
        {
            Blocks = Array.Empty<WorldBlock>(), Plots = Array.Empty<LandPlot>(),
            Travel = new[]
            {
                new { Player = PlayerIdentity.PublicId(wanted), Marks = new TravelPoint?[3],
                    CarriedGold = 6, Law = new { Murders = 5, Criminal = false } }
            }
        }));
        try
        {
            using var host = new IsolatedPlaytestHost(save);
            var order = PublicCrossing.Order;
            var chaos = PublicCrossing.Chaos;
            sessionServer = host.Target;
            networked = captureServer = true;
            StartPlay(false);
            EnterNetwork(ReadFromCapture(BuildAction.Read, default));
            starterGuideEnabled = false;
            SetAt(new TravelPoint(order.Arrival.X + 2.2f,
                (float)GroundAt(order.Arrival.X + 2.2, order.Arrival.Z), order.Arrival.Z));
            Capture(directory, frame =>
            {
                switch (frame)
                {
                    case 0:
                        QueueCombat(CombatIntent.UsePublicCrossing);
                        ExchangeCaptureAction(CombatNotice.PublicCrossingMissing);
                        if (!AtlasLandmarks(AtlasRegion.World).Any(marker => marker.Name == "Public crossing to Chaos") ||
                            !AtlasLandmarks(AtlasRegion.Chaos).Any(marker => marker.Name == "Public crossing to Order"))
                            throw new InvalidOperationException("The crossing was missing from the maps.");
                        yaw = -Math.PI / 2;
                        break;
                    case 15:
                        SetAt(order.Arrival);
                        ExchangeCaptureAction();
                        var cell = CellAt(position);
                        if (ReadFromCapture(BuildAction.Claim, default).Notice != BuildNotice.Reserved ||
                            ReadFromCapture(BuildAction.Place, new WorldBlock(cell.X, cell.Y + 1, cell.Z, 0)).Notice != BuildNotice.Protected)
                            throw new InvalidOperationException("A player could build over the public arrival.");
                        CrossTo(chaos.Arrival);
                        yaw = Math.PI / 2;
                        break;
                    case 37:
                        Thread.Sleep(1000);
                        CrossTo(order.Arrival);
                        yaw = -Math.PI / 2;
                        break;
                    case 54:
                        ExchangeCaptureAction();
                        var outlawPose = LocalPose() with { Id = wanted,
                            X = chaos.Arrival.X, Y = chaos.Arrival.Y, Z = chaos.Arrival.Z, Flags = 0 };
                        var outlaw = Poll(outlawPose, CombatIntent.UsePublicCrossing).Combat;
                        if (outlaw.Notice != CombatNotice.PublicCrossingUsed || outlaw.Travel.Relocation != order.Arrival ||
                            outlaw.Respawn != RespawnSite.None || outlaw.Alignment != Alignment.Outlaw ||
                            outlaw.Bank.CarriedGold != 6)
                            throw new InvalidOperationException("A wanted traveler did not reach the Order approach alive.");
                        SetAt(new TravelPoint(order.Arrival.X + 0.78f, (float)GroundAt(order.Arrival.X + 0.78, order.Arrival.Z), order.Arrival.Z));
                        HandleCommand("/guards");
                        var called = ExchangeCaptureAction(CombatNotice.GuardCalled).Combat;
                        outlawPose = outlawPose with { X = order.Arrival.X, Y = order.Arrival.Y, Z = order.Arrival.Z };
                        var caught = Poll(outlawPose, CombatIntent.None).Combat;
                        if (called.Bank.NearbyGold != 6 || caught.Respawn != RespawnSite.Outlaw)
                            throw new InvalidOperationException("A guard call at the crossing did not capture the wanted player and leave loot.");
                        break;
                    case 70:
                        var road = wilderness.Trails.OverlandCrossing;
                        if (road.Length < 2)
                            throw new InvalidOperationException("The overland road to Chaos was missing.");
                        WalkCaptureTrail(road);
                        if (!ChaosCavern.TryPassage(HallPosition(), out var cavern, out _) || cavern.Y >= 0)
                            throw new InvalidOperationException("The overland route did not reach a Chaos entrance.");
                        Thread.Sleep(2600);
                        QueueCombat(CombatIntent.UseChaosStair);
                        if (ExchangeCaptureAction(CombatNotice.ChaosHallEntered).Combat.Travel.Relocation != cavern)
                            throw new InvalidOperationException("Using the overland route did not reach the Chaos floor.");
                        break;
                }
                animationTime += 0.13;
                ViewPlayer();
                if (frame is 1 or 16 or 38 && publicCrossingVisual.Children.Count != 1)
                    throw new InvalidOperationException("The crossing did not render at a reachable approach.");
                if (frame == 16 && (gateHint.Visibility != Visibility.Visible ||
                    !gateHint.Text.Contains("Guard calls", StringComparison.Ordinal)))
                    throw new InvalidOperationException("The Chaos portal did not warn about guard calls.");
            });

            void CrossTo(TravelPoint destination)
            {
                QueueCombat(CombatIntent.UsePublicCrossing);
                var crossed = ExchangeCaptureAction(CombatNotice.PublicCrossingUsed).Combat;
                if (crossed.Travel.Relocation != destination || HallPosition() != destination ||
                    crossed.Respawn != RespawnSite.None ||
                    TownLayout.SolidStructure(destination.X, destination.Y + 0.8, destination.Z))
                    throw new InvalidOperationException("The public crossing did not place the traveler on its clear arrival.");
            }

            void SetAt(TravelPoint point)
            {
                position = new Point3D(point.X, point.Y, point.Z);
                grounded = true;
                verticalSpeed = 0;
            }

            PresenceUpdate Poll(PlayerPose pose, CombatIntent intent) => Task.Run(() =>
                PresenceWire.ExchangeAsync(pose, intent, server: sessionServer)).GetAwaiter().GetResult();
        }
        finally
        {
            File.Delete(save);
            File.Delete(save + ".tmp");
            File.Delete(save + ".lock");
            Directory.Delete(temp);
        }
    }
}
