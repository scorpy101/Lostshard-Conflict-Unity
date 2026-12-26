namespace Lostshard.Protocol;

public readonly record struct GuardPost(string Name, double X, double Y, double Z, double Facing)
{
    public bool Covers(double x, double y, double z)
    {
        var dx = x - X;
        var dy = y - Y;
        var dz = z - Z;
        return dx * dx + dy * dy + dz * dz <= WorldSites.GuardRange * WorldSites.GuardRange;
    }
}

public static class OrderGuardPosts
{
    // Location and facing from the active Order Citizens records.
    private static readonly (string Name, double X, double Z, double Facing)[] source =
    [
        ("Xavier", 3778.63, -2469.67, 179), ("Ted", 3781.63, -2327.65, 1),
        ("Niel", 3821.80, -2439.44, 2), ("Brock", 3778.42, -2415.49, -179),
        ("Ulrich", 3773.53, -2327.52, -1), ("Samuel", 3852.43, -2371.31, -99),
        ("Mathew", 3815.77, -2413.84, 78), ("George", 3798.46, -2396.52, -100),
        ("Oswald", 3813.60, -2442.38, -93), ("Edward", 3779.52, -2381.58, 0),
        ("Frank", 3783.47, -2381.51, 0), ("Hank", 3798.50, -2400.50, -90),
        ("Leonard", 3806.73, -2369.14, 135), ("Isaac", 3734.58, -2409.02, -138),
        ("Kai", 3752.09, -2373.32, -133), ("John", 3734.74, -2417.88, -92),
        ("Rick", 3852.49, -2379.49, -92), ("Dan", 3764.47, -2400.54, 90),
        ("Charles", 3764.63, -2396.49, 92), ("Ash", 3784.50, -2415.38, 179),
        ("Vinny", 3710.42, -2429.56, 89), ("Willy", 3710.63, -2437.49, 91),
        ("Yohan", 3784.40, -2469.42, 179), ("Zach", 3760.45, -2431.56, -26)
    ];
    private static readonly Lazy<GuardPost[]> placed = new(() => source.Select(Place).ToArray());
    public static ReadOnlySpan<GuardPost> All => placed.Value;

    private static GuardPost Place((string Name, double X, double Z, double Facing) guard)
    {
        var corner = guard.Name switch { "Xavier" => 0, "Ted" => 1, "Vinny" => 2, "Samuel" => 3, _ => -1 };
        if (corner >= 0)
        {
            var sx = corner is 0 or 2 ? -1 : 1; var sz = corner < 2 ? -1 : 1;
            var gx = OrderGeometry.CenterX + sx * 35.7; var gz = OrderGeometry.CenterZ + sz * 35.7;
            return new GuardPost(guard.Name, gx, OrderGeometry.Ground, gz, Math.Atan2(sx,sz)*180/Math.PI);
        }
        if (guard.Name is "Isaac" or "John")
        {
            var bank = TownBanks.Order;
            var (xAtDoor, zAtDoor) = bank.Point((guard.Name == "Isaac" ? 1 : -1) * (TownBank.Width / 2 - 0.40),
                TownBank.Depth / 2 + 0.85);
            return new GuardPost(guard.Name, xAtDoor, WorldTerrain.GroundAt(xAtDoor, zAtDoor), zAtDoor, bank.Facing);
        }

        var dx = guard.X - 3781;
        var dz = guard.Z + 2399;
        var withinPlaza = dx * dx + dz * dz <= 19 * 19;
        var sourceX = TownLandmarks.OrderX + dx * (withinPlaza ? OrderSpiralWalk.CrownCell : TownLandmarks.OrderWidth);
        var sourceZ = TownLandmarks.OrderZ + dz * (withinPlaza ? OrderSpiralWalk.CrownCell : TownLandmarks.OrderDepth);
        var yaw = -guard.Facing;
        var x = sourceX;
        var z = sourceZ;
        var floor = WorldTerrain.GroundAt(x, z);

        // The plaza is wider in the standalone game. Give any compressed post a clear place beside its source anchor.
        for (var step = 0; step <= 4; step++)
        for (var side = 0; side < 8; side++)
        {
            var direction = (yaw + side * 45) * Math.PI / 180;
            x = sourceX + Math.Sin(direction) * step * 0.52;
            z = sourceZ + Math.Cos(direction) * step * 0.52;
            floor = WorldTerrain.GroundAt(x, z);
            var searchedHeight = guard.Name == "Niel" && Math.Abs(x - OrderWelcomeHall.X) < OrderWelcomeHall.Width / 2
                ? OrderWelcomeHall.UpperFloor + 0.06 : floor + 0.50;
            floor = Math.Max(floor, OrderGeometry.ReplacesLegacy(x,z) ? OrderGeometry.Support(x,z,searchedHeight) : TownLandmarks.Support(x,z,searchedHeight));
            if (!TownLayout.SolidStructure(x, floor + 0.47, z, 0.22) &&
                !TownLayout.SolidStructure(x, floor + 1.32, z, 0.22))
                return new GuardPost(guard.Name, x, floor, z, yaw);
        }

        return new GuardPost(guard.Name, sourceX, WorldTerrain.GroundAt(sourceX, sourceZ), sourceZ, yaw);
    }
}
