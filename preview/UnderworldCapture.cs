using System.IO;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureUnderworld(string directory)
    {
        var test = Path.Combine(Path.GetTempPath(), "lostshard-underworld-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(test);
        var save = Path.Combine(test, "world.json");
        try
        {
            sessionServer = OpenSoloHost(save).GetAwaiter().GetResult();
            networked = true;
            captureServer = true;
            StartPlay(false);
            EnterNetwork(ReadFromCapture(BuildAction.Read, default));
            starterGuideEnabled = false;
            SetPoint(ChaosCavern.Spawn);
            var first = ExchangeCaptureAction();
            if (Enum.GetValues<Item>().Any(item => ItemCount(item) != 0) || first.Combat.Bank.CarriedGold != 0)
                throw new InvalidOperationException("An unused player profile did not start with an empty pack.");
            yaw = Math.PI;
            pitch = 0.04;
            Capture(directory, frame =>
            {
                if (frame == 0)
                {
                    CheckCavernFloor();
                    var ridgeTrees = ForestRules.Near(ChaosRelics.SkullX, ChaosRelics.SkullZ - 6, 30)
                        .Where(tree => tree.Id >= ForestRules.TreeCapacity - 32).ToArray();
                    if (ridgeTrees.Length < 12 || ridgeTrees.Select(tree => tree.Id).Distinct().Count() != ridgeTrees.Length ||
                        ridgeTrees.Any(tree => ChaosStairs.Contains(tree.X, tree.Z, 1) ||
                            !ForestRules.BlocksBody(tree.X, tree.Y, tree.Z, new Dictionary<ushort, TreeState>())))
                        throw new InvalidOperationException("The Chaos ridge forest must stay clear of the stairs and use collidable trunks.");
                    VerifyRefugeStair(ChaosStairs.Skull, ChaosCavern.Skull.Name);
                    VerifyRefugeStair(ChaosStairs.Back, ChaosCavern.Back.Name);
                    WalkFromChaosSpawn(ChaosCavern.Skull, skullRoute);
                    WalkFromChaosSpawn(ChaosCavern.Back, backRoute);
                    WalkSupportedFloor((27.5, -14.0), (31.4, -10.8), (45.4, -11.0), (45.4, -15.4),
                        (45.4, -11.0), (47.1, -10.875));
                    WalkSupportedFloor((24.0, -17.6), (23.2, -18.85));
                    if (!ChaosHall.Near(HallPosition(), ChaosHall.Smith, 1.6f))
                        throw new InvalidOperationException("Bunt's forge is unreachable along the Chaos floor.");
                    WalkSupportedFloor((25.35, -18.4));
                    if (!TownLayout.Near(position.X, position.Y, position.Z, TownLayout.ShrineX, TownLayout.ShrineZ, 3.05))
                        throw new InvalidOperationException("The Chaos shrine is unreachable along the Chaos floor.");
                    SetPoint(ChaosCavern.Spawn);
                }
                if (frame is > 0 and < 13)
                {
                    yaw = 3.7 - frame * 0.085;
                    pitch = 0.05;
                    for (var t = 0; t < 5; t++)
                        Step(1, 0, 3.1, 0.0125);
                }
                if (frame == 13)
                {
                    var bank = TownBanks.Chaos;
                    SetPoint(new TravelPoint((float)bank.X, (float)bank.Floor, (float)bank.DoorZ + 2.15f));
                    grounded = true;
                    verticalSpeed = 0;
                    yaw = Math.PI;
                }
                if (frame is >= 15 and <= 25)
                    for (var t = 0; t < 10; t++)
                        Step(1, 0, 3.3, 0.0125);
                if (frame == 26 && !TownLayout.InBank(position.X, position.Y, position.Z))
                    throw new InvalidOperationException($"The underground bank is unreachable: {position}.");
                if (frame is 27 or 29)
                    ToggleWorldMap();

                if (frame == 30)
                {
                    SetPoint(ChaosCavern.Skull.Cavern);
                    yaw = 0.04;
                    // The host caps position changes, so give it time before visiting a distant entrance.
                    Thread.Sleep(2600);
                    ExchangeCaptureAction();
                }
                if (frame == 35)
                {
                    SetPoint(ChaosCavern.Skull.Cavern);
                    UsePassage(ChaosCavern.Skull.Surface, CombatNotice.ChaosHallLeft);
                }
                if (frame is >= 35 and < 46)
                    yaw = Math.PI + (frame - 41) * 0.052;
                if (frame == 46)
                    UsePassage(ChaosCavern.Skull.Cavern, CombatNotice.ChaosHallEntered);
                if (frame == 54)
                {
                    Thread.Sleep(2600);
                    SetPoint(ChaosCavern.Back.Cavern);
                    yaw = 0.13;
                    ExchangeCaptureAction();
                }
                if (frame == 60)
                    UsePassage(ChaosCavern.Back.Surface, CombatNotice.ChaosHallLeft);
                if (frame == 70)
                    UsePassage(ChaosCavern.Back.Cavern, CombatNotice.ChaosHallEntered);

                if (frame is >= 30 and <= 34)
                    StairView(ChaosStairs.Skull, 0.08 + (frame - 30) * 0.17, ascending: true);
                if (frame is >= 47 and <= 53)
                    StairView(ChaosStairs.Skull, 1.02 - (frame - 47) * 0.12, ascending: false);
                if (frame > 70)
                    StairView(ChaosStairs.Back, 0.12 + (frame - 71) * 0.105, ascending: true);

                animationTime += 0.125;
                AnimateClouds(animationTime);
                skyPhase = frame is >= 42 and < 46 ? (byte)192 : Daylight.Noon;
                nextLightUpdate = 0;
                ViewPlayer();
                if (frame is >= 35 and < 46)
                {
                    var nightVista = frame >= 42;
                    if ((moon.Content is not null) != nightVista)
                        throw new InvalidOperationException("The surface moon did not follow the day and night cycle.");
                    var orbit = new Point3D(ChaosRelics.SkullX + (frame - 39) * 0.93,
                        ChaosRelics.SkullBase + 3.0 + (frame - 35) * 0.22, ChaosRelics.SkullZ + (nightVista ? 28.5 : 17.7));
                    var target = new Point3D(ChaosRelics.SkullX, ChaosRelics.SkullBase + (nightVista ? 8.4 : 4.2), ChaosRelics.SkullZ);
                    avatar.Content = null;
                    SetCamera(orbit, target - orbit, 58);
                }
                if (frame < 13)
                {
                    var orbit = new Point3D(15.5 + frame * 0.14, -1.85, -51.2 + frame * 0.10);
                    var target = new Point3D(35.0, -6.4, -41.4);
                    avatar.Content = null;
                    SetCamera(orbit, target - orbit, 77);
                }
            });
        }
        finally
        {
            using var host = SignalSoloHost();
            if (host is not null && !host.WaitForExit(6000))
                throw new InvalidOperationException("The underworld test host did not release its save.");
            File.Delete(save);
            File.Delete(save + ".tmp");
            File.Delete(save + ".lock");
            Directory.Delete(test);
        }

        void StairView(RefugeStair stair, double fraction, bool ascending)
        {
            var along = stair.Start + (stair.End - stair.Start) * fraction;
            var (x, z) = stair.Point(along, stair.Center);
            position = new Point3D(x, stair.HeightAt(along), z);
            yaw = (stair.AlongX ? Math.PI / 2 : 0) + (ascending ? 0 : Math.PI);
            pitch = ascending ? 0.11 : -0.38;
        }

        void SetPoint(TravelPoint where) => position = new Point3D(where.X, where.Y, where.Z);

        void UsePassage(TravelPoint destination, CombatNotice expected)
        {
            if (ChaosStairPrompt() is null)
                throw new InvalidOperationException($"No passage prompt at {position}.");
            Thread.Sleep(470);
            QueueCombat(CombatIntent.UseChaosStair);
            var update = ExchangeCaptureAction(expected);
            if (update.Combat.Travel.Relocation != destination)
                throw new InvalidOperationException($"The passage landed at {update.Combat.Travel.Relocation}, expected {destination}.");
            SetPoint(destination);
            FaceChaosPassage(destination);
        }
    }

    private void VerifyRefugeStair(RefugeStair stair, string name)
    {
        foreach (var direction in new[] { 1, -1 })
        foreach (var offset in new[] { -0.45, 0.0, 0.45 })
        {
            var along = direction > 0 ? stair.Start - 0.50 : stair.Exit + 0.55;
            var (x, z) = stair.Point(along, stair.Center + offset);
            var y = direction > 0 ? ChaosCavern.Floor : GroundAt(x, z);
            position = new Point3D(x, y, z);
            grounded = true;
            verticalSpeed = 0;
            yaw = stair.AlongX ? direction * Math.PI / 2 : direction > 0 ? 0 : Math.PI;
            for (var tick = 0; tick < 540; tick++)
                Step(1, 0, 3.35, 0.0125);
            var expected = direction > 0 ? stair.Exit + 0.35 : stair.Start - 0.38;
            if ((stair.Along(position.X, position.Z) - expected) * direction < 0 || Math.Abs(position.Y -
                (direction > 0 ? GroundAt(position.X, position.Z) : ChaosCavern.Floor)) > 0.25)
                throw new InvalidOperationException($"The {name} stair blocked in direction {direction}: {position}.");
        }
    }

    private void WalkFromChaosSpawn(ChaosPassage passage, TrailPoint[] route)
    {
        WalkSupportedFloor(route.Skip(1).Select(point => (point.X, point.Z)).ToArray());
        if (!ChaosHall.Near(HallPosition(), passage.Cavern, 1.45f))
            throw new InvalidOperationException($"The path to {passage.Name} did not reach its door.");
    }

    private void WalkSupportedFloor(params (double X, double Z)[] through)
    {
        var spawn = ChaosCavern.Spawn;
        position = new Point3D(spawn.X, spawn.Y, spawn.Z);
        grounded = true;
        verticalSpeed = 0;
        foreach (var next in through)
        {
            var dx = next.X - position.X;
            var dz = next.Z - position.Z;
            yaw = Math.Atan2(dx, dz);
            var ticks = (int)Math.Round(Math.Sqrt(dx * dx + dz * dz) / (3.6 * 0.0125));
            for (var tick = 0; tick < ticks; tick++)
                Step(1, 0, 3.6, 0.0125);
            if (Math.Abs(position.X - next.X) > 0.10 || Math.Abs(position.Z - next.Z) > 0.10 ||
                Math.Abs(position.Y - ChaosCavern.Floor) > 0.08)
                throw new InvalidOperationException($"The Chaos floor route stopped at {position} before {next}.");
        }

    }

    private void CheckCavernFloor()
    {
        var spawn = ChaosCavern.Spawn;
        if (Math.Abs(WalkingSurface(spawn.X, spawn.Z, spawn.Y + 0.15) - spawn.Y) > 0.02 ||
            TerrainBodyBlocked(spawn.X, spawn.Y, spawn.Z) ||
            !ExcavationRules.NaturalAt(spawn.X, ChaosCavern.Ceiling + 0.1, spawn.Z))
            throw new InvalidOperationException("The Chaos spawn did not have a valid floor or solid ceiling.");
        for (var x = ChaosCavern.Left + 0.6; x < ChaosCavern.Right - 0.6; x += 0.5)
        for (var z = ChaosCavern.Near + 0.6; z < ChaosCavern.Far - 0.6; z += 0.5)
        {
            var floor = ChaosCavern.Floor;
            if (!ChaosCavern.IsOpen(x, floor + 0.1, z) || ChaosStairs.Contains(x, z))
                continue;
            if (WalkingSurface(x, z, floor + 0.15) < floor - 0.02 ||
                !ExcavationRules.NaturalAt(x, floor - 0.05, z))
                throw new InvalidOperationException($"Missing Chaos support at {x:F1}, {z:F1}.");
        }
    }
}
