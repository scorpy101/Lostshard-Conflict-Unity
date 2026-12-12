using System.Windows;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static readonly (int X, int Y, int Z, int A, int B, int C, int D)[] landmarkFaces =
    [
        (-1,0,0,0,4,6,2), (1,0,0,1,3,7,5), (0,-1,0,0,1,5,4),
        (0,1,0,2,6,7,3), (0,0,-1,0,2,3,1), (0,0,1,4,5,7,6)
    ];

    private void VerifyTownGateWalking(ReadOnlySpan<TownGate> gates)
    {
        foreach (var gate in gates)
        foreach (var direction in new[] { -1, 1 })
        {
            var start = gate.At(direction * 4.35);
            position = new Point3D(start.X, GroundAt(start.X, start.Z), start.Z);
            grounded = true;
            verticalSpeed = 0;
            yaw = gate.CrossesX ? -direction * Math.PI / 2 : direction > 0 ? Math.PI : 0;
            for (var tick = 0; tick < 192; tick++)
                Step(1, 0, 3.7, 0.0125);
            if (gate.Along(position.X, position.Z) * direction > -3.55)
                throw new InvalidOperationException($"{(gate.Chaos ? "Chaos" : "Order")} {gate.Direction} gate blocked walking from {direction}: {position}.");
        }
    }

    private void VerifyOrderInteriors()
    {
        var spawn = WorldSites.BlueSpawn;
        position = new Point3D(spawn.X, spawn.Y, spawn.Z);
        grounded = true;
        verticalSpeed = 0;
        yaw = 0;
        for (var tick = 0; tick < 212; tick++)
            Step(1, 0, 3.7, 0.0125);
        if (position.Z < OrderWelcomeHall.Front + OrderWelcomeHall.StairRun - 0.3 ||
            Math.Abs(position.Y - OrderWelcomeHall.Ground) > 0.26)
            throw new InvalidOperationException($"The Order welcome hall staircase blocked the spawn exit: {position}.");
        yaw = Math.PI;
        for (var tick = 0; tick < 207; tick++)
            Step(1, 0, 3.7, 0.0125);
        if (position.Z > OrderWelcomeHall.Front - 1.2 || position.Y < OrderWelcomeHall.UpperFloor - 0.09)
            throw new InvalidOperationException($"The Order welcome hall was not reachable from the street: {position}.");

        VerifyOrderCrown();
        VerifyOrderUpperFloor(TownLayout.OrderLonghouse);
        VerifyOrderUpperFloor(OrderVendors.ReagentHall);
        VerifyOrderUpperFloor(OrderVendors.StewieHouse);
    }

    private void VerifyOrderUpperFloor(TownBuilding house)
    {
        var direction = house.NorthFacing ? -1 : 1;
        var upper = house.Floor + TownBuilding.UpperRise;
        var stairCenter = house.StairLeft + TownBuilding.StairWidth / 2;
        position = new Point3D(house.X, house.Floor, house.DoorZ + direction * 1.45);
        grounded = true;
        verticalSpeed = 0;
        Walk(0, house.StairStart + 0.42);
        Walk(stairCenter, house.StairStart + 0.42);
        Walk(stairCenter, house.StairLanding - 0.21);
        if (Math.Abs(position.Y - upper) > 0.05)
            throw new InvalidOperationException($"The upper floor at {house.X}, {house.Z} was unreachable: {position}.");
        Walk(0, house.StairLanding - 0.21);
        Walk(0, 0.55);
        if (Math.Abs(position.Y - upper) > 0.05)
            throw new InvalidOperationException($"The upper floor at {house.X}, {house.Z} had a hole: {position}.");
        Walk(0, house.StairLanding - 0.21);
        Walk(stairCenter, house.StairLanding - 0.21);
        Walk(stairCenter, house.StairStart + 0.45);
        if (position.Y > house.Floor + 0.12)
            throw new InvalidOperationException($"The house stairs did not lead back down at {house.X}, {house.Z}: {position}.");

        void Walk(double left, double along)
        {
            var x = house.X + direction * left;
            var z = house.Z + direction * along;
            var dx = x - position.X;
            var dz = z - position.Z;
            yaw = Math.Atan2(dx, dz);
            var distance = Math.Sqrt(dx * dx + dz * dz);
            var steps = Math.Max(1, (int)Math.Ceiling(distance / 0.033));
            for (var i = 0; i < steps; i++)
                Step(1, 0, distance / (steps * 0.0125), 0.0125);
            if (Math.Abs(x - position.X) + Math.Abs(z - position.Z) > 0.10)
                throw new InvalidOperationException($"House route could not reach {x:F2}, {z:F2} from {position}.");
        }
    }

    private void VerifyOrderCrown()
    {
        if (TownLandmarks.CrownTrees.Count != 16)
            throw new InvalidOperationException("The elevated garden did not restore all sixteen source trees.");
        var crown = TownLandmarks.Order;
        foreach (var (x, z) in new[] { (-12, -6), (-12, 6), (12, -6), (12, 6),
            (-6, -12), (6, -12), (-6, 12), (6, 12) })
        for (var y = 1; y <= 22; y++)
        {
            var course = 0;
            for (var iz = z - 2; iz <= z + 2; iz++)
            for (var ix = x - 2; ix <= x + 2; ix++)
                if (crown.MaterialAt(ix, y, iz) is 6 or 7 or 8 or 11 or 12 or 17)
                    course++;
            if (course < 8)
                throw new InvalidOperationException($"A source pier is missing course {y} at {x}, {z}.");
        }
        for (var sample = 0; sample < 120; sample++)
        {
            var point = OrderSpiralWalk.Point(sample * Math.Tau / 120, 4.18);
            if (TownLayout.SolidStructure(point.X, OrderSpiralWalk.Ground + 0.88, point.Z, 0.19))
                throw new InvalidOperationException($"Unexpected collision around the fountain: {point}.");
        }

        foreach (var dark in new[] { false, true })
        {
            var angle = OrderSpiralWalk.Start(dark);
            for (var tread = 0; tread < OrderSpiralWalk.Segments; tread++)
            foreach (var radius in new[] { OrderSpiralWalk.InnerRadius + 0.30, OrderSpiralWalk.OuterRadius - 0.30 })
            {
                var p = OrderSpiralWalk.Point(angle + (tread + 0.5) * OrderSpiralWalk.SegmentAngle, radius);
                var deck = OrderSpiralWalk.Top(tread);
                if (OrderSpiralWalk.Support(p.X, p.Z, deck + 0.15) < deck - 0.025 ||
                    TownLayout.SolidStructure(p.X, deck + 1.38, p.Z, 0.17))
                    throw new InvalidOperationException($"A stair tread is missing or blocked at {p} and height {deck:F2}.");
            }
            var heading = dark ? Math.PI : 0;
            var approach = OrderSpiralWalk.Point(angle, OrderSpiralWalk.EntryLength + 0.5);
            position = new Point3D(approach.X, OrderSpiralWalk.Ground, approach.Z);
            yaw = heading;
            grounded = true;
            verticalSpeed = 0;
            for (var tick = 0; tick < 67; tick++)
                Step(1, 0, 3.5, 0.0125);

            WalkSpiral(angle, 1);
            var expected = OrderSpiralWalk.GardenFloor;
            if (Math.Abs(position.Y - expected) > 0.05)
                throw new InvalidOperationException($"The {angle} stair ended below the garden: {position}.");

            yaw = heading + Math.PI;
            for (var tick = 0; tick < 99; tick++)
                Step(1, 0, 3.55, 0.0125);
            if (Math.Abs(position.Y - expected) > 0.05)
                throw new InvalidOperationException($"The {angle} landing did not connect to the garden: {position}.");

            const int samples = 440;
            for (var i = 0; i <= samples; i++)
            {
                var p = OrderSpiralWalk.Point(angle + i * Math.Tau / samples, OrderSpiralWalk.GardenPathRadius);
                Follow(p, "garden circuit");
                if (Math.Abs(position.Y - expected) > 0.09)
                    throw new InvalidOperationException($"The garden circuit lost its floor at {position}.");
            }

            yaw = heading;
            for (var tick = 0; tick < 105; tick++)
                Step(1, 0, 3.20, 0.0125);
            var middle = OrderSpiralWalk.Point(angle - 0.008, OrderSpiralWalk.MiddleRadius);
            if (Math.Abs(position.Z - middle.Z) > 0.22 || Math.Abs(position.Y - expected) > 0.10)
                throw new InvalidOperationException($"The garden did not reconnect to the {angle} spiral: {position}.");
            position = new Point3D(middle.X, expected, middle.Z);
            WalkSpiral(angle, -1);
            if (position.Y > OrderSpiralWalk.Ground + 0.25)
                throw new InvalidOperationException($"The {angle} descent did not return to the plaza: {position}.");
        }

        void WalkSpiral(double angle, int direction)
        {
            const int perTurn = 384;
            var count = OrderSpiralWalk.Turns * perTurn;
            for (var i = 1; i < count; i++)
            {
                var phase = (direction > 0 ? i : count - i) * Math.Tau / perTurn;
                var p = OrderSpiralWalk.Point(angle + phase, OrderSpiralWalk.MiddleRadius);
                Follow(p, $"spiral {angle} direction {direction} step {i}");
                if (direction < 0)
                    Step(0, 0, 0, 0.035);
            }
        }

        void Follow((double X, double Z) next, string route)
        {
            TryWalk(next.X, next.Z);
            if (Math.Abs(position.X - next.X) + Math.Abs(position.Z - next.Z) > 0.05)
                throw new InvalidOperationException($"The {route} was blocked at {position}.");
        }
    }

    private static string LandmarkColor(byte material) => material switch
        {
            1 => "#34303D", 2 => "#694B83", 3 => "#48515D", 4 => "#56515C", 5 => "#8A7054",
            6 => "#EFE1A9", 7 => "#E7BB77", 8 => "#F3DFC8", 9 => "#9D563E", 10 => "#924947",
            11 => "#90A8C7CE", 12 => "#969894", 13 => "#A5A7A1", 14 => "#777E7C", 15 => "#888D89",
            16 => "#D9D5C6", 17 => "#B1B5B1", 18 => "#B2AEA0", 19 => "#789277", 20 => "#4E6DA2",
            21 => "#C6CBD1", 24 => "#9D9DA1", 25 => "#9B7D78", 28 => "#E7B950", 29 => "#8D6747", 31 => "#785642", 32 => "#669451",
            33 => "#ECE1C6", 34 => "#45568E", 35 => "#89BBCB", 36 => "#A44748", 37 => "#835E53",
            38 => "#91AA59", 39 => "#73CFBD", 40 => "#97574C", 41 => "#496F68", 42 => "#89A65B",
            43 => "#97775E", 44 => "#966AB7C8", 46 => "#B1B5B1", _ => "#A07A5F"
        };

    private void CaptureLandmarkFrame(int frame)
    {
        if (frame == 0)
        {
            StartPlay(interactive: false);
            foreach (var landmark in new[] { TownLandmarks.Order, TownLandmarks.OrderPerimeter, TownLandmarks.OrderDistrict })
            {
                var voxel = landmark.Voxels.ToArray().Where(cell => cell.Material is not (44 or 45)).MaxBy(cell => cell.Y);
                var x = landmark.CenterX + (voxel.X + 0.5) * landmark.CellWidth;
                var y = landmark.LayerY(voxel.Y + (voxel.Material == 46 ? 0.25 : 0.5));
                var z = landmark.CenterZ + (voxel.Z + 0.5) * landmark.CellDepth;
                if (!TownLayout.SolidStructure(x, y, z) || TownLandmarks.Support(x, z, y + landmark.CellHeight) <= y)
                    throw new InvalidOperationException("The imported landmark did not provide collision and support.");
            }
            VerifyTownGateWalking(TownGates.Order);
            foreach (var gate in TownGates.Order)
            {
                var wall = TownLandmarks.OrderPerimeter;
                var masonry = wall.Voxels.ToArray().Count(voxel => voxel.Y == 13 &&
                    Math.Abs(gate.Along(wall.CenterX + (voxel.X + 0.5) * wall.CellWidth,
                        wall.CenterZ + (voxel.Z + 0.5) * wall.CellDepth)) < 2.4 &&
                    Math.Abs(gate.Across(wall.CenterX + (voxel.X + 0.5) * wall.CellWidth,
                        wall.CenterZ + (voxel.Z + 0.5) * wall.CellDepth)) is > 3.1 and < 6.0);
                var originalLetters = wall.Voxels.ToArray().Count(voxel => voxel.Material == 20 &&
                    Math.Abs(gate.Along(wall.CenterX + (voxel.X + 0.5) * wall.CellWidth,
                        wall.CenterZ + (voxel.Z + 0.5) * wall.CellDepth)) < 3.6 &&
                    Math.Abs(gate.Across(wall.CenterX + (voxel.X + 0.5) * wall.CellWidth,
                        wall.CenterZ + (voxel.Z + 0.5) * wall.CellDepth)) < 6.0);
                if (masonry < 25 || originalLetters < 44 || wall.LayerY(14) - gate.Ground < 10.2)
                    throw new InvalidOperationException($"The original {gate.Direction} wall is missing the raised masonry or blue letters.");
            }
            VerifyRefugeStair(ChaosStairs.Skull, ChaosCavern.Skull.Name);
            VerifyOrderInteriors();
        }
        if (frame is >= 25 and < 40)
        {
            var hall = TownLayout.OrderLonghouse;
            var upper = frame >= 31;
            position = new Point3D(hall.X - 0.96, hall.Floor + (upper ? TownBuilding.UpperRise : 0.03),
                hall.Z + (upper ? 0.55 : 4.80));
            yaw = Math.PI - 0.38 - (frame % 6) * 0.09;
            pitch = upper ? 0.025 : -0.06;
            AnimateClouds(frame * 0.125);
            ViewPlayer();
            return;
        }
        var order = frame < 40;
        var skull = frame < 63;
        var centerX = order ? TownLandmarks.Order.CenterX : skull ? ChaosRelics.SkullX : ChaosRelics.CakeTreeX;
        var centerZ = order ? TownLandmarks.Order.CenterZ : skull ? ChaosRelics.SkullZ : ChaosRelics.CakeTreeZ;
        var ground = !order && !skull ? ChaosCavern.Floor : GroundAt(centerX, centerZ);
        var orbit = order ? Math.PI - 0.51 + frame * 0.045 : (frame - 40) * 0.097 - 0.42;
        var radius = order ? 63.5 - frame * 1.03 : skull ? 18.5 : 9.5;
        position = new Point3D(centerX, ground, centerZ);
        var focus = new Point3D(centerX, ground + (order ? 5.6 : skull ? 4.0 : 2.7), centerZ);
        var elevation = order ? 37.0 - frame * 0.42 : skull ? 2.5 + (frame - 40) * 0.11 : 1.50;
        var eye = focus + new Vector3D(Math.Sin(orbit) * radius, elevation, Math.Cos(orbit) * radius);
        animationTime = frame * 0.125;
        AnimateClouds(animationTime);
        ViewPlayer();
        aimMarker.Visibility = Visibility.Collapsed;
        hotbar.Visibility = Visibility.Collapsed;
        SetCamera(eye, focus - eye, order ? 69 : 59);
    }
}
