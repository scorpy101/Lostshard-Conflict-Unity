namespace Lostshard.Protocol;

public static class OrderSpiralWalk
{
    public const double CenterX = 2.5, CenterZ = 44.3;
    public const double CrownCell = 0.56, CrownRise = 0.60;
    public const double InnerRadius = 1.21, OuterRadius = 3.10;
    public const double MiddleRadius = (InnerRadius + OuterRadius) / 2;
    public const double GardenPathRadius = 6.36;
    public const double EntryAngle = -Math.PI / 2;
    public const int SegmentsPerTurn = 32, Turns = 3, Segments = SegmentsPerTurn * Turns;
    public const double SegmentAngle = Math.Tau / SegmentsPerTurn;
    public const double BridgeWidth = 1.80, BridgeBeginning = OuterRadius - 0.65, BridgeLength = 6.35;
    public const double EntryLength = 4.55, DeckDepth = 0.20;
    public const double RailStart = 3.25, RailEnd = 5.74, RailWidth = 0.10, RailHeight = 0.84;
    public static double Ground { get; } = WorldTerrain.GroundAt(CenterX, CenterZ);
    public static double CrownBase => Ground - 0.52;
    public static double GardenFloor => CrownBase + 24 * CrownRise;
    public static double StepRise => (GardenFloor - Ground) / Segments;

    public static double Start(bool dark) => EntryAngle + (dark ? Math.PI : 0);

    public static double Top(int step) => Ground + StepRise * (step + 1);

    public static (double X, double Z) Point(double angle, double radius) =>
        (CenterX + Math.Cos(angle) * radius, CenterZ + Math.Sin(angle) * radius);

    public static double Support(double x, double z, double ceiling)
    {
        var support = double.NegativeInfinity;
        if (InApproach(x, z, BridgeLength, 0))
        {
            if (GardenFloor <= ceiling)
                support = GardenFloor;
            else if (Ground + 0.035 <= ceiling && InApproach(x, z, EntryLength, 0))
                support = Ground + 0.035;
        }

        var step = SegmentAt(x, z);
        if (step < 0)
            return support;
        for (var flight = 0; flight < 2; flight++)
        for (var turn = Turns - 1; turn >= 0; turn--)
        {
            var landing = Top(FlightStep(step, flight, turn));
            if (landing > ceiling)
                continue;
            support = Math.Max(support, landing);
            break;
        }
        return support;
    }

    public static bool Solid(double x, double y, double z, double margin)
    {
        if (y < Ground - 0.25 || y > GardenFloor + RailHeight)
            return false;
        if (InApproach(x, z, BridgeLength, margin))
        {
            if (OnDeck(y, GardenFloor) || OnDeck(y, Ground + 0.035) && InApproach(x, z, EntryLength, margin))
                return true;
            if (y > GardenFloor && y < GardenFloor + RailHeight &&
                Math.Abs(x - CenterX) > BridgeWidth / 2 - RailWidth - margin &&
                Math.Abs(CenterZ - z) >= RailStart - margin && Math.Abs(CenterZ - z) <= RailEnd + margin)
                return true;
        }

        var step = SegmentAt(x, z, margin * 0.25);
        if (step < 0)
            return false;
        for (var flight = 0; flight < 2; flight++)
        for (var turn = 0; turn < Turns; turn++)
            if (OnDeck(y, Top(FlightStep(step, flight, turn))))
                return true;
        return false;
    }

    internal static bool RetainDecoration(LandmarkVoxel voxel, double x, double z)
    {
        var dx = x - CenterX;
        var dz = z - CenterZ;
        var radius = dx * dx + dz * dz;
        // Keep the fountain and pier lights, while the two walkable flights replace the old ribbons.
        if (voxel.Material is >= 1 and <= 8 && radius < 5.6 * 5.6)
            return false;
        if (voxel.Material == 17 && voxel.Y <= 2 && radius > 1.02 * 1.02 && radius < 4.0 * 4.0)
            return false;
        return voxel.Material != 46 || !InApproach(x, z, BridgeLength, 0.24);
    }

    private static int FlightStep(int angle, int flight, int turn) =>
        (angle + flight * (SegmentsPerTurn / 2)) % SegmentsPerTurn + turn * SegmentsPerTurn;

    private static bool InApproach(double x, double z, double length, double margin) =>
        Math.Abs(x - CenterX) <= BridgeWidth / 2 + margin &&
        Math.Abs(CenterZ - z) >= BridgeBeginning - margin && Math.Abs(CenterZ - z) <= length + margin;

    private static bool OnDeck(double y, double top) => y <= top && y >= top - DeckDepth;

    private static int SegmentAt(double x, double z, double margin = 0)
    {
        var dx = x - CenterX;
        var dz = z - CenterZ;
        var squared = dx * dx + dz * dz;
        var minimum = InnerRadius * Math.Cos(SegmentAngle / 2) - margin;
        if (squared < minimum * minimum || squared > (OuterRadius + margin) * (OuterRadius + margin))
            return -1;
        var angle = Math.Atan2(dz, dx) - EntryAngle;
        if (angle < 0)
            angle += Math.Tau;
        var segment = Math.Min(SegmentsPerTurn - 1, (int)(angle / SegmentAngle));
        var half = SegmentAngle / 2;
        var chord = Math.Cos(half) / Math.Cos(angle - (segment + 0.5) * SegmentAngle);
        var inner = InnerRadius * chord - margin;
        var outer = OuterRadius * chord + margin;
        return squared >= inner * inner && squared <= outer * outer ? segment : -1;
    }
}
