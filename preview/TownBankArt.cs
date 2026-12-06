using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static Model3D DrawTownBank(TownBank bank)
    {
        const double width = TownBank.Width;
        const double depth = TownBank.Depth;
        const double wall = TownBank.Wall;
        const double eaves = TownBank.Eaves;
        var doorway = bank.EntranceHalfWidth * 2;
        var blocks = new Blocks();
        var trim = bank.Chaos ? "#916967" : "#C3C9C9";
        var pillars = bank.Chaos ? "#5B505A" : "#7F8E9D";
        var stone = bank.Chaos ? "#76636C" : "#A7AEB3";
        var timber = bank.Chaos ? "#77504B" : "#90694C";
        var glass = bank.Chaos ? "#C28369" : "#688CA3";

        var front = depth / 2 - wall;
        var side = (width - doorway) / 2;
        Box(-width / 2, 0.011, -depth / 2, width, 0.022, depth, trim);
        Box(-width / 2, 0, -depth / 2, width, eaves, wall, stone);
        Box(-width / 2, 0, -depth / 2, wall, eaves, depth, stone);
        Box(width / 2 - wall, 0, -depth / 2, wall, eaves, depth, stone);
        Box(-width / 2, 0, front, side, eaves, wall, stone);
        Box(doorway / 2, 0, front, side, eaves, wall, stone);
        Box(-doorway / 2, bank.EntranceHeight, front, doorway, eaves - bank.EntranceHeight, wall, trim);
        if (bank.Chaos)
        {
            Box(-width / 2, eaves, -depth / 2, width, 0.29, depth, pillars);
            Box(-width / 2 - 0.12, eaves + 0.29, -depth / 2 - 0.12, width + 0.24, 0.16, depth + 0.24, trim);
        }
        else
        {
            const double span = width / OrderBankCanopy.Columns;
            const double row = depth / OrderBankCanopy.Rows;
            for (var iz = 0; iz < OrderBankCanopy.Rows; iz++)
            for (var ix = 0; ix < OrderBankCanopy.Columns; ix++)
            {
                var tile = OrderBankCanopy.Tile(ix, iz);
                if (tile == 17)
                    Box(-width / 2 + ix * span, eaves, -depth / 2 + iz * row,
                        span, 0.45, row, (ix + iz) % 4 == 0 ? trim : pillars);
            }
        }

        foreach (var x in bank.Chaos
            ? new[] { -width / 2 + 0.09, -doorway / 2 - 0.22, doorway / 2 + 0.015, width / 2 - 0.29 }
            : new[] { -width / 2 + 0.11, width / 2 - 0.32 })
        {
            Box(x, 0.0, front - 0.07, 0.21, eaves, 0.53, pillars);
            Box(x - 0.045, 0.06, front - 0.12, 0.30, 0.24, 0.61, trim);
            Box(x - 0.045, eaves - 0.41, front - 0.12, 0.30, 0.24, 0.61, trim);
        }
        foreach (var x in bank.Chaos ? new[] { -3.65, 2.22 } : [])
        {
            Box(x, 1.03, depth / 2 + 0.012, 1.42, 1.52, 0.035, pillars);
            Box(x + 0.10, 1.13, depth / 2 + 0.046, 1.22, 1.32, 0.025, glass);
            Box(x + 0.72, 1.10, depth / 2 + 0.078, 0.06, 1.38, 0.018, trim);
            Box(x + 0.08, 1.75, depth / 2 + 0.078, 1.26, 0.075, 0.018, trim);
        }
        Box(-width / 2 + 0.75, 0.025, -1.68, width - 1.50, TownBank.TellerPlatform - 0.025, 1.37, timber);
        foreach (var desk in bank.Counters)
        {
            var start = desk - bank.StallWidth / 2;
            Box(start, 0.025, -TownBank.CounterDepth / 2,
                bank.StallWidth, TownBank.CounterHeight - 0.09, TownBank.CounterDepth, timber);
            Box(start, TownBank.CounterHeight - 0.14, -TownBank.CounterDepth / 2,
                bank.StallWidth, 0.14, TownBank.CounterDepth, trim);
            if (bank.Chaos)
                continue;
            foreach (var x in new[] { start + 0.04, start + bank.StallWidth - 0.14 })
                Box(x, TownBank.CounterHeight, -0.13, 0.10, 0.95, 0.13, pillars);
            Box(start, 1.83, -0.16, bank.StallWidth, 0.12, 0.19, trim);
            Box(desk - 0.18, TownBank.CounterHeight, -0.17, 0.36, 0.05, 0.27, "#E8D4A5");
            Box(desk - bank.StallWidth / 2, 1.2, -0.14, 0.13, 0.65, 0.21, "#8DB1BB");
            Box(desk + bank.StallWidth / 2 - 0.13, 1.2, -0.14, 0.13, 0.65, 0.21, "#8DB1BB");
        }
        Box(-0.8, 0.037, 0.78, 1.60, 0.012, 2.63, bank.Chaos ? "#995854" : "#5D719A");
        for (var row = 0; row < 3; row++)
        for (var column = 0; column < 2; column++)
        {
            var x = 1.30 + 0.60 * column;
            Box(x, 0.20 + 0.62 * row, -3.54, 0.47, 0.47, 0.34, timber);
            Box(x + 0.18, 0.38 + 0.62 * row, -3.20, 0.11, 0.08, 0.06, "#D4AC74");
        }

        if (!bank.Chaos)
        {
            Box(-3.63, 0, -3.80, 2.0, 2.65, 1.0, "#626C7A");
            Box(-3.48, 0.18, -2.81, 1.70, 2.32, 0.075, "#9EABB2");
            Box(-3.28, 0.48, -2.72, 1.37, 0.13, 0.055, "#CBD0CD");
            Box(-3.28, 1.95, -2.72, 1.37, 0.13, 0.055, "#CBD0CD");
            Box(-2.77, 1.12, -2.66, 0.27, 0.24, 0.075, "#E0BE76");
            Box(-2.69, 1.18, -2.58, 0.12, 0.09, 0.065, "#4D5364");
        }

        var result = new Model3DGroup
        {
            Children =
            {
                blocks.Build(), TownServiceSign(bank.Chaos ? "CHAOS BANK" : "ORDER BANK", bank.X,
                    bank.DoorZ + 0.09, bank.Floor + eaves - 0.86 - GroundAt(bank.X, bank.DoorZ + 0.09))
            }
        };
        if (!bank.Chaos)
        {
            var panes = new Blocks();
            const double span = width / OrderBankCanopy.Columns;
            const double row = depth / OrderBankCanopy.Rows;
            for (var iz = 0; iz < OrderBankCanopy.Rows; iz++)
            for (var ix = 0; ix < OrderBankCanopy.Columns; ix++)
                if (OrderBankCanopy.Tile(ix, iz) == 11)
                    panes.Box(bank.X - width / 2 + ix * span, bank.Floor + eaves + 0.31,
                        bank.Z - depth / 2 + iz * row, span, 0.14, row, "#809FCDD4");
            result.Children.Add(panes.Build());
        }
        for (var i = 0; i < bank.Counters.Length; i++)
        {
            var nameX = bank.X + bank.Counters[i];
            var nameZ = bank.Z + 0.17;
            var nameY = bank.Floor + 2.00 - GroundAt(nameX, nameZ);
            result.Children.Add(TownServiceSign(bank.TellerNames[i].ToUpperInvariant(), nameX, nameZ, nameY));
        }
        result.Freeze();
        return result;

        void Box(double x, double y, double z, double w, double h, double d, string color) =>
            blocks.Box(bank.X + x, bank.Floor + y, bank.Z + z, w, h, d, color);
    }
}
