using System.IO;
using System.Text.Json;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal enum ConflictPiece : byte { Stone, Timber, Window, Arch, Roof, Lamp, Ridge }
internal readonly record struct ConflictCell(int X, int Y, int Z);
internal readonly record struct ConflictPlacement(ConflictCell Cell, ConflictPiece Piece, int QuarterTurn);

internal sealed class ConflictPlot
{
    internal const double Unit = 1.20;
    internal const int Radius = 3;
    internal const int Levels = 5;
    private readonly Dictionary<ConflictCell, ConflictPlacement> placed = [];
    private readonly ConflictWorld world;
    private readonly string? savePath;
    internal IEnumerable<ConflictPlacement> Pieces => placed.Values;

    internal ConflictPlot(ConflictWorld world, string? saveRoot)
    {
        this.world = world;
        if (saveRoot is null)
            return;
        savePath = Path.Combine(saveRoot, world.Seed.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".json");
        if (!File.Exists(savePath))
            return;
        if (new FileInfo(savePath).Length > 100_000)
            throw new InvalidDataException("The Conflict homestead save is larger than expected.");
        var entries = JsonSerializer.Deserialize<ConflictPlacement[]>(File.ReadAllText(savePath)) ?? [];
        foreach (var entry in entries)
        {
            if (!Contains(entry.Cell) || !Enum.IsDefined(entry.Piece) || entry.QuarterTurn is < 0 or > 3 ||
                !placed.TryAdd(entry.Cell, entry))
                throw new InvalidDataException("The Conflict homestead save has an invalid piece.");
        }
    }

    internal Point3D Center(ConflictCell cell) =>
        new(world.Homestead.X + cell.X * Unit, world.HomesteadFloor + cell.Y * Unit, world.Homestead.Z + cell.Z * Unit);

    internal ConflictCell CellAt(Point3D point) =>
        new((int)Math.Floor((point.X - world.Homestead.X) / Unit + 0.5),
            (int)Math.Floor((point.Y - world.HomesteadFloor) / Unit),
            (int)Math.Floor((point.Z - world.Homestead.Z) / Unit + 0.5));

    internal static bool Contains(ConflictCell cell) =>
        cell.X is >= -Radius and <= Radius && cell.Z is >= -Radius and <= Radius && cell.Y is >= 0 and < Levels;

    internal bool Occupied(ConflictCell cell) => placed.ContainsKey(cell);

    internal bool Supported(ConflictCell cell, ConflictPiece piece, int turn)
    {
        if (cell.Y == 0)
            return true;
        var below = cell with { Y = cell.Y - 1 };
        if (CanCarry(below))
            return true;
        if (piece != ConflictPiece.Ridge)
            return false;
        return turn % 2 == 0
            ? CanCarry(below with { X = cell.X - 1 }) && CanCarry(below with { X = cell.X + 1 })
            : CanCarry(below with { Z = cell.Z - 1 }) && CanCarry(below with { Z = cell.Z + 1 });
    }

    private bool CanCarry(ConflictCell cell) =>
        placed.TryGetValue(cell, out var support) && support.Piece is ConflictPiece.Stone or ConflictPiece.Timber or ConflictPiece.Window;

    internal bool TryPlace(ConflictPlacement piece)
    {
        if (!Contains(piece.Cell) || !Enum.IsDefined(piece.Piece) || piece.QuarterTurn is < 0 or > 3 ||
            !Supported(piece.Cell, piece.Piece, piece.QuarterTurn) || !placed.TryAdd(piece.Cell, piece))
            return false;
        try { Save(); }
        catch
        {
            placed.Remove(piece.Cell);
            throw;
        }
        return true;
    }

    internal bool TryRemove(ConflictCell cell)
    {
        if (Occupied(cell with { Y = cell.Y + 1 }) || !placed.Remove(cell, out var entry))
            return false;
        if (placed.Values.Any(value => value.Piece == ConflictPiece.Ridge &&
            !Supported(value.Cell, value.Piece, value.QuarterTurn)))
        {
            placed.Add(cell, entry);
            return false;
        }
        try { Save(); }
        catch
        {
            placed.Add(cell, entry);
            throw;
        }
        return true;
    }

    internal bool Obstructs(double x, double y, double z)
    {
        var position = new Point3D(x, y, z);
        return Blocks(position) || Blocks(position + new Vector3D(0, 0.91, 0)) ||
            Blocks(position + new Vector3D(0, 1.68, 0));

        bool Blocks(Point3D point)
        {
            var cell = CellAt(point);
            if (!placed.TryGetValue(cell, out var entry))
            {
                if (!placed.TryGetValue(cell with { Y = cell.Y - 1 }, out var below) || below.Piece != ConflictPiece.Arch)
                    return false;
                entry = below;
                cell = below.Cell;
            }
            if (entry.Piece == ConflictPiece.Lamp)
                return false;
            if (entry.Piece is ConflictPiece.Window or ConflictPiece.Roof or ConflictPiece.Ridge or ConflictPiece.Arch or ConflictPiece.Timber)
            {
                var center = Center(cell);
                var across = entry.QuarterTurn % 2 == 0 ? point.X - center.X : point.Z - center.Z;
                var forward = entry.QuarterTurn % 2 == 0 ? point.Z - center.Z : point.X - center.X;
                if (entry.Piece == ConflictPiece.Arch)
                {
                    var height = point.Y - center.Y - 1.40;
                    var arc = across * across + Math.Max(0, height) * Math.Max(0, height);
                    return Math.Abs(forward) < 0.18 && arc is >= 0.185 and <= 0.387;
                }
                if (entry.Piece is ConflictPiece.Window or ConflictPiece.Timber)
                    return Math.Abs(forward) < 0.15;
                var roofHeight = entry.Piece == ConflictPiece.Ridge ? 0.56 + 0.22 * (1 - Math.Min(1, Math.Abs(across) / 0.60)) :
                    0.30 + (entry.QuarterTurn >= 2 ? -across : across) * 0.46;
                return Math.Abs(point.Y - center.Y - roofHeight) < 0.1;
            }
            return true;
        }
    }

    internal double Floor(double x, double terrain, double z, double maximumStep)
    {
        var cell = CellAt(new Point3D(x, world.HomesteadFloor + 0.01, z));
        for (var level = 0; level < Levels; level++)
            if (placed.TryGetValue(cell with { Y = level }, out var piece) &&
                piece.Piece == ConflictPiece.Stone)
            {
                var top = world.HomesteadFloor + (level + 1) * Unit;
                if (top <= maximumStep)
                    terrain = Math.Max(terrain, top);
            }
        return terrain;
    }

    private void Save()
    {
        if (savePath is null)
            return;
        Directory.CreateDirectory(Path.GetDirectoryName(savePath)!);
        var temp = savePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(placed.Values));
            File.Move(temp, savePath, overwrite: true);
        }
        finally
        {
            File.Delete(temp);
        }
    }
}
