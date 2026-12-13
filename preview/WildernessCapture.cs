using System.IO;
using System.Text.Json;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureWilderness(string directory)
    {
        var scratch = Path.Combine(Path.GetTempPath(), "lostshard-wilderness-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(scratch);
        var firstSave = Path.Combine(scratch, "first.json");
        var secondSave = Path.Combine(scratch, "second.json");
        try
        {
            const int firstSeed = 317;
            const int secondSeed = 842;
            File.WriteAllText(firstSave, JsonSerializer.Serialize(new
            {
                Blocks = Array.Empty<WorldBlock>(), Plots = Array.Empty<LandPlot>(),
                Generation = new WorldGeneration(firstSeed, WorldGeneration.CurrentVersion),
                Travel = new[]
                {
                    new { Player = PlayerIdentity.PublicId(localPlayerId), Marks = new TravelPoint?[3],
                        Survival = new { Tools = ToolsOwned.StoneSword } }
                }
            }));
            using var first = new IsolatedPlaytestHost(firstSave);
            using var second = new IsolatedPlaytestHost(secondSave, secondSeed);
            var firstSnapshot = Read(first.Target);
            var secondSnapshot = Read(second.Target);
            var firstLayout = new WildernessLayout(firstSnapshot.Generation);
            var secondLayout = new WildernessLayout(secondSnapshot.Generation);
            if (firstSnapshot.Generation.Seed != firstSeed || secondSnapshot.Generation.Seed != secondSeed ||
                firstLayout.Ruins.Length != 4 || secondLayout.Ruins.Length != 4 ||
                firstLayout.Ruins.SequenceEqual(secondLayout.Ruins))
                throw new InvalidOperationException("The two hosted seeds did not produce distinct ruin sites.");
            ValidateTrails(firstLayout);
            ValidateTrails(secondLayout);
            VerifyGroundTextureBorders(firstLayout.Trails);
            VerifyGroundTextureBorders(secondLayout.Trails);
            if (firstLayout.Trails.Routes[0].Points.SequenceEqual(secondLayout.Trails.Routes[0].Points))
                throw new InvalidOperationException("The two seeds led to the same wilderness route.");

            first.Restart();
            var reopened = Read(first.Target);
            if (reopened.Generation != firstSnapshot.Generation ||
                !new WildernessLayout(reopened.Generation).Ruins.SequenceEqual(firstLayout.Ruins))
                throw new InvalidOperationException("Reopening a generated world changed its layout.");
            var ruins = new[] { firstLayout.Ruins[0], secondLayout.Ruins[0] };
            captureServer = true;
            Capture(directory, frame =>
            {
                var index = frame / 40;
                var take = frame % 40;
                var ruin = ruins[index];
                if (take == 0)
                {
                    var snapshot = index == 0 ? reopened : secondSnapshot;
                    BeginWorld(index == 0 ? first.Target : second.Target, snapshot, interactive: false);
                    starterGuideEnabled = false;
                    WalkTrail(wilderness.Trails.Routes[0]);
                    var (entryX, entryZ) = ruin.LocalToWorld(0, 3.65);
                    var (insideX, insideZ) = ruin.LocalToWorld(0, 0.45);
                    var (archX, archZ) = ruin.LocalToWorld(0, (WildernessRuin.ArchNear + WildernessRuin.ArchFar) / 2);
                    WalkTrail(new WildernessTrail(ruin.Id, [new(entryX, entryZ), new(insideX, insideZ)]));
                    if (NaturalSolid(archX, ruin.Ground + 1.50, archZ) ||
                        !NaturalSolid(archX, ruin.Ground + WildernessRuin.ArchSpring + WildernessRuin.ArchInner + 0.15, archZ))
                        throw new InvalidOperationException("The ruin arch had blocked clearance or missing overhead collision.");
                    var (x, z) = ruin.LocalToWorld(0, 4.25);
                    position = GroundPoint(x, z);
                    yaw = Math.Atan2(ruin.X - x, ruin.Z - z);
                    pitch = -0.06;
                    var update = ExchangeCaptureAction();
                    if (!update.Creatures.Any(creature => creature.Id == ruin.GuardianId) ||
                        !AtlasLandmarks(AtlasRegion.World).Any(marker => marker.Name == ruin.Name && marker.X == ruin.X))
                        throw new InvalidOperationException("The generated ruins had no resident creature or map waypoint.");
                    if (ReadFromCapture(BuildAction.Claim, default).Notice != BuildNotice.Reserved)
                        throw new InvalidOperationException("The server allowed claiming a generated ruin.");
                    var wall = ruin.Walls[0];
                    var (wallX, wallZ) = ruin.LocalToWorld((wall.Left + wall.Right) / 2, (wall.Near + wall.Far) / 2);
                    if (!NaturalSolid(wallX, ruin.Ground + 0.75, wallZ) ||
                        Math.Abs(WalkingSurface(wallX, wallZ, ruin.Ground + 4) - (ruin.Ground + wall.Height)) > 0.02)
                        throw new InvalidOperationException("Ruin walls did not provide collision and support.");
                }
                if (index == 0 && take == 30)
                    VerifyRelic(first, ruin);
                if (take == 21)
                    ToggleWorldMap();
                if (take == 29)
                    ToggleWorldMap();

                ViewPlayer();
                if (wildernessVisual.Content is not Model3DGroup group || group.Children.Count == 0)
                    throw new InvalidOperationException("The ruin did not enter the playable scene with its terrain chunk.");
                if (take >= 29)
                {
                    var angle = ruin.FacesEast ? Math.PI * 0.5 : 0.0;
                    angle += (take - 33) * 0.11;
                    var eye = new Point3D(ruin.X + Math.Sin(angle) * 9.0, ruin.Ground + 3.8, ruin.Z + Math.Cos(angle) * 9.0);
                    SetCamera(eye, new Point3D(ruin.X, ruin.Ground + 0.7, ruin.Z) - eye, 66);
                }
            });
        }
        finally
        {
            foreach (var file in Directory.EnumerateFiles(scratch))
                File.Delete(file);
            Directory.Delete(scratch);
        }

        static BuildSnapshot Read(ServerTarget target) =>
            ConstructionWire.RequestAsync(BuildAction.Read, server: target).GetAwaiter().GetResult();

        static void ValidateTrails(WildernessLayout layout)
        {
            if (layout.Trails.Routes.Length != layout.Ruins.Length)
                throw new InvalidOperationException($"Seed {layout.Generation.Seed} routes {layout.Trails.Routes.Length} of its {layout.Ruins.Length} ruins.");
            foreach (var route in layout.Trails.Routes)
            {
                var points = route.Points;
                for (var i = 1; i < points.Length; i++)
                    if (!WildernessTrails.Walkable(points[i - 1], points[i]) ||
                        !layout.Trails.Covers(TerrainCell.Index(points[i].X), TerrainCell.Index(points[i].Z)))
                        throw new InvalidOperationException("A route did not remain walkable and painted across terrain cells.");
            }
        }

        void WalkTrail(WildernessTrail trail)
        {
            var points = trail.Points;
            position = GroundPoint(points[0].X, points[0].Z);
            grounded = true;
            verticalSpeed = 0;
            foreach (var point in points[1..])
            {
                for (var tick = 0; tick < 190; tick++)
                {
                    var dx = point.X - position.X;
                    var dz = point.Z - position.Z;
                    if (dx * dx + dz * dz <= 0.09 * 0.09)
                        break;
                    yaw = Math.Atan2(dx, dz);
                    Step(1, 0, 3.7, 0.015);
                }
                if (Math.Abs(point.X - position.X) + Math.Abs(point.Z - position.Z) > 0.3)
                    throw new InvalidOperationException($"The player could not walk to a trail point at {point} from {position}.");
            }
        }

        void VerifyRelic(IsolatedPlaytestHost host, WildernessRuin ruin)
        {
            var exterior = position;
            QueueCombat(CombatIntent.RecoverRuinRelic);
            ExchangeCaptureAction(CombatNotice.RuinRelicUnreachable);
            var (altarX, altarZ) = ruin.LocalToWorld(0, 0.52);
            Thread.Sleep(2600);
            position = GroundPoint(altarX, altarZ);
            QueueCombat(CombatIntent.RecoverRuinRelic);
            var update = ExchangeCaptureAction(CombatNotice.RuinRelicGuarded);
            var enemy = update.Creatures.Single(creature => creature.Id == ruin.GuardianId);
            var direction = ruin.FacesEast ? new Vector3D(1, 0, 0) : new Vector3D(0, 0, 1);
            for (var attempt = 0; attempt < 22 && enemy.Health > 0; attempt++)
            {
                var approach = new Point3D(enemy.X, enemy.Y, enemy.Z) + direction * 1.53;
                var movement = approach - position;
                TryWalk(position.X + Math.Clamp(movement.X, -0.72, 0.72),
                    position.Z + Math.Clamp(movement.Z, -0.72, 0.72));
                position.Y = GroundAt(position.X, position.Z);
                CaptureAim(enemy);
                Thread.Sleep(470);
                QueueCombat(CombatIntent.Sword, ToolsOwned.StoneSword.ToString());
                update = ExchangeCaptureAction();
                enemy = update.Creatures.Single(creature => creature.Id == ruin.GuardianId);
            }
            if (enemy.Mode != CreatureMode.Dropped)
                throw new InvalidOperationException($"The ruin guardian survived the test fight at {position}.");

            Thread.Sleep(2600);
            position = GroundPoint(altarX, altarZ);
            var before = ExchangeCaptureAction().Combat;
            if ((before.Hunt.ClearedRuins & (1 << ruin.Id)) == 0 || RuinRelicPrompt() is not { } prompt ||
                !prompt.Contains("Recover relic", StringComparison.Ordinal))
                throw new InvalidOperationException("The relic did not unlock when the guardian fell.");
            QueueCombat(CombatIntent.RecoverRuinRelic);
            var rewarded = ExchangeCaptureAction(CombatNotice.RuinRelicRecovered).Combat;
            if ((rewarded.Hunt.RecoveredRelics & (1 << ruin.Id)) == 0 ||
                rewarded.Bank.CarriedGold != before.Bank.CarriedGold + ruin.RewardGold)
                throw new InvalidOperationException("Relic recovery did not credit carried gold.");

            host.Restart();
            sessionServer = host.Target;
            QueueCombat(CombatIntent.RecoverRuinRelic);
            var reopened = ExchangeCaptureAction(CombatNotice.RuinRelicAlreadyRecovered).Combat;
            if (reopened.Bank.CarriedGold != rewarded.Bank.CarriedGold ||
                reopened.Hunt.RecoveredRelics != rewarded.Hunt.RecoveredRelics)
                throw new InvalidOperationException("Reopening the world lost or duplicated the ruin reward.");
            position = exterior;
        }
    }
}
