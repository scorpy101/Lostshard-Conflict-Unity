namespace Lostshard.Protocol;

public readonly record struct TownBank(double X, double Z, bool Chaos)
{
    public const double Width = 8.8, Depth = 8.1, Wall = 0.40;
    public const double Eaves = 4.35, DoorWidth = 2.65;
    public const double OrderJamb = 0.53;
    public double EntranceHalfWidth => Chaos ? DoorWidth / 2 : Width / 2 - OrderJamb;
    public double EntranceHeight => Chaos ? 3.12 : 3.83;
    public const double CounterDepth = 0.55, CounterHeight = 0.95, TellerPlatform = 0.32;
    public double Floor => Chaos ? ChaosCavern.Floor : WorldTerrain.GroundAt(X, Z);
    public double DoorZ => Z + Depth / 2;
    public double Facing => Chaos ? 0 : 90;
    public (double X, double Z) Point(double across, double forward) =>
        Chaos ? (X + across, Z + forward) : (X + forward, Z - across);
    public (double Across, double Forward) Local(double x, double z) =>
        Chaos ? (x - X, z - Z) : (Z - z, x - X);
    private static readonly double[] orderCounters = [-2.48, 0, 2.48];
    private static readonly double[] chaosCounter = [-1.85, 1.85];
    private static readonly string[] orderTellers = ["Jones", "Schmidt", "Mike"];
    private static readonly string[] chaosTellers = ["Bruce", "Wayne"];
    public ReadOnlySpan<double> Counters => Chaos ? chaosCounter : orderCounters;
    public double StallWidth => Chaos ? 2.85 : 1.78;
    public ReadOnlySpan<string> TellerNames => Chaos ? chaosTellers : orderTellers;

    public bool AtCounter(double x, double y, double z)
    {
        var (across, forward) = Local(x, z);
        if (Math.Abs(y - Floor) > 2.1 || Math.Abs(forward) > 2.0)
            return false;
        if (Chaos && Math.Abs(x - X) < 0.35)
            return true;
        foreach (var counter in Counters)
            if (Math.Abs(across - counter) <= StallWidth / 2 + 0.32)
                return true;
        return false;
    }

    private bool OnStall(double x, double z, double margin)
    {
        var (across, forward) = Local(x, z);
        if (Math.Abs(forward) >= CounterDepth / 2 + margin)
            return false;
        foreach (var counter in Counters)
            if (Math.Abs(across - counter) < StallWidth / 2 + margin)
                return true;
        return false;
    }

    public bool Covers(double x, double z, double margin = 0)
    {
        var (across, forward) = Local(x, z);
        return Math.Abs(across) < Width / 2 + margin && Math.Abs(forward) < Depth / 2 + margin;
    }

    internal bool KeepImportedVoxel(double x, double y, double z)
    {
        var entrance = EntranceApproach(x, z, 0.55);
        return (!Covers(x, z, 1.32) && !entrance) || y < Floor - 0.12 || y > Floor + Eaves + 1.30;
    }

    public bool EntranceApproach(double x, double z, double margin = 0)
    {
        var (across, forward) = Local(x, z);
        return Math.Abs(across) < EntranceHalfWidth + margin &&
            forward >= Depth / 2 - Wall - margin && forward <= Depth / 2 + 5.0 + margin;
    }

    internal bool Solid(double x, double y, double z, double margin)
    {
        if (!Covers(x, z, margin) || y < Floor - 0.14 || y > Floor + Eaves + 0.45)
            return false;
        var height = y - Floor;
        var (signedAcross, depth) = Local(x, z);
        var across = Math.Abs(signedAcross);
        if (height >= Eaves)
            return Chaos || OrderBankCanopy.Covers(x, z, this);
        if (across > Width / 2 - Wall - margin || depth < -Depth / 2 + Wall + margin)
            return true;
        if (depth > Depth / 2 - Wall - margin)
            return across >= EntranceHalfWidth - margin || height >= EntranceHeight;
        return height <= CounterHeight && OnStall(x, z, margin) ||
            !Chaos && Math.Abs(signedAcross + 2.63) < 1.0 + margin &&
            depth is > -3.8 and < -2.8 && height < 2.65;
    }

    internal double Support(double x, double z, double ceiling)
    {
        if (!Covers(x, z))
            return double.NegativeInfinity;
        var floor = Floor;
        if (floor + Eaves + 0.45 <= ceiling && (Chaos || OrderBankCanopy.Covers(x, z, this)))
            return floor + Eaves + 0.45;
        if (floor + CounterHeight <= ceiling && OnStall(x, z, 0))
            return floor + CounterHeight;
        var (across, forward) = Local(x, z);
        if (floor + TellerPlatform <= ceiling && Math.Abs(across) < Width / 2 - 0.75 &&
            forward is > -1.68 and < -0.31)
            return floor + TellerPlatform;
        return double.NegativeInfinity;
    }
}

public static class TownBanks
{
    public static TownBank Order { get; } = new(TownLayout.BlueBankX, TownLayout.BlueBankZ + 1.12, false);
    public static TownBank Chaos { get; } = new(TownLayout.AshBankX, TownLayout.AshBankZ + 1.12, true);

    public static bool Solid(double x, double y, double z, double margin) =>
        (z >= 0 ? Order : Chaos).Solid(x, y, z, margin);

    public static double Support(double x, double z, double ceiling) =>
        (z >= 0 ? Order : Chaos).Support(x, z, ceiling);
}
