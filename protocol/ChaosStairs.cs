namespace Lostshard.Protocol;

public readonly record struct RefugeStair(double Left, double Right, double Start, double End, bool AlongX, double Surface)
{
    public const double Headroom = 2.7, LandingRun = 2.25;
    public double Exit => End + LandingRun;
    public double Center => (Left + Right) / 2;
    public (double X, double Z) Point(double along, double across) => AlongX ? (along, across) : (across, along);
    public double Along(double x, double z) => AlongX ? x : z;

    public double HeightAt(double along)
    {
        if (along > End)
        {
            var (x, z) = Point(Math.Min(along, Exit), Center);
            return WorldTerrain.GroundAt(x, z);
        }
        var progress = Math.Clamp((along - Start) / (End - Start), 0, 1);
        return ChaosCavern.Floor + (Surface - ChaosCavern.Floor) * progress;
    }

    public bool Contains(double x, double z, double margin = 0)
    {
        var across = AlongX ? z : x;
        var along = Along(x, z);
        return across > Left - margin && across < Right + margin && along >= Start - margin && along <= Exit + margin;
    }

    public bool TryFloor(double x, double z, double ceiling, out double floor)
    {
        floor = 0;
        if (!Contains(x, z))
            return false;
        floor = HeightAt(Along(x, z));
        return floor <= ceiling && ceiling <= floor + Headroom;
    }

    public bool IsOpen(double x, double y, double z)
    {
        if (!Contains(x, z))
            return false;
        var floor = HeightAt(Along(x, z));
        return y > floor && y < floor + Headroom;
    }

    public bool Solid(double x, double y, double z, double margin)
    {
        if (!Contains(x, z, margin))
            return false;
        var height = HeightAt(Along(x, z));
        var across = AlongX ? z : x;
        return y >= height - 0.34 && y <= height ||
            HasRail(Along(x, z)) && y > height && y <= height + 0.92 &&
            Math.Min(across - Left, Right - across) < 0.11 + margin;
    }

    public bool CutsSurface(double x, double z, double ground) =>
        Contains(x, z) && Along(x, z) < Exit && HeightAt(Along(x, z)) + Headroom >= ground + 0.02;

    public bool HasRail(double along) => along < Exit - 0.35 && HeightAt(along) > ChaosCavern.Floor + 2.1;

    public double OpeningAt(double ceiling) =>
        Start + (End - Start) * Math.Clamp((ceiling - Headroom - ChaosCavern.Floor) /
            (Surface - ChaosCavern.Floor), 0, 1);
}

public static class ChaosStairs
{
    public static RefugeStair Skull { get; } = new(24.0, 27.0, -53.25, -34.5, false, WorldTerrain.GroundAt(25.5, -34.5));
    public static RefugeStair Back { get; } = new(-12, -9.75, 48.0, 66.75, true, WorldTerrain.GroundAt(66.75, -10.875));

    public static bool Contains(double x, double z, double margin = 0) =>
        Skull.Contains(x, z, margin) || Back.Contains(x, z, margin);
    public static bool IsOpen(double x, double y, double z) =>
        Skull.IsOpen(x, y, z) || Back.IsOpen(x, y, z);
    public static bool Solid(double x, double y, double z, double margin) =>
        Skull.Solid(x, y, z, margin) || Back.Solid(x, y, z, margin);
    public static bool TryFloor(double x, double z, double ceiling, out double floor) =>
        Skull.TryFloor(x, z, ceiling, out floor) || Back.TryFloor(x, z, ceiling, out floor);
    public static bool CutsSurface(double x, double z, double y) =>
        Skull.CutsSurface(x, z, y) || Back.CutsSurface(x, z, y);
}
