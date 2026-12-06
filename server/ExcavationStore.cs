using System.Numerics;
using Lostshard.Protocol;

internal sealed partial class ConstructionStore
{
    private readonly HashSet<TerrainCell> excavations = [];

    private bool IsNaturalSolid(double x, double y, double z) =>
        ExcavationRules.NaturalAt(x, y, z) && !excavations.Contains(TerrainCell.At(x, y, z));

    private double NaturalSupportNear(TravelPoint point)
    {
        if (ChaosStairs.TryFloor(point.X, point.Z, point.Y + 0.15, out var stairFloor))
            return stairFloor;
        if (ChaosCavern.TryFloor(point.X, point.Z, point.Y + 0.15, out var caveFloor))
            return caveFloor;
        if (ChaosHall.TryFloor(point.X, point.Z, point.Y + 0.15, out var hallFloor))
            return hallFloor;
        var natural = WorldTerrain.GroundAt(point.X, point.Z);
        var surface = TerrainCell.At(point.X, natural - 0.02, point.Z);
        var standing = TerrainCell.At(point.X, point.Y + 0.02, point.Z);
        if (!excavations.Contains(surface) && point.Y >= natural - 0.28)
            return natural;
        if (!excavations.Contains(standing))
            return double.PositiveInfinity;
        var bottom = standing.Y;
        while (bottom > TerrainCell.MinimumY &&
               excavations.Contains(standing with { Y = bottom - 1 }))
            bottom--;
        return bottom * TerrainCell.Size;
    }

    private BuildNotice Dig(WorldBlock request, Guid player, PlayerPose actor)
    {
        var cell = new TerrainCell(request.X, request.Y, request.Z);
        if (!ExcavationRules.CanContainTerrain(cell) || excavations.Contains(cell))
            return BuildNotice.AimAtTerrain;
        if (ExcavationRules.Reserved(cell) || plots.Any(plot => plot.Contains(cell.X, cell.Z) && !CanEditPlot(plot, player)))
            return BuildNotice.Protected;
        if (excavations.Count >= ConstructionWire.MaxExcavations)
            return BuildNotice.LimitReached;

        var eye = new Vector3(actor.X, actor.Y + ((actor.Flags & PlayerPose.Crouching) != 0 ? 1.03f : 1.48f), actor.Z);
        var look = new Vector3(MathF.Sin(actor.Yaw) * MathF.Cos(actor.Pitch),
            MathF.Sin(actor.Pitch), MathF.Cos(actor.Yaw) * MathF.Cos(actor.Pitch));
        if (FindDigTarget(eye, look) != cell)
            return BuildNotice.AimAtTerrain;

        var prior = travel.GetValueOrDefault(player);
        var profile = prior ?? Profile(player);
        var pack = profile.Survival ?? EmptyPack;
        if ((pack.Tools & SurvivalRules.Picks) == 0)
            return BuildNotice.NeedPick;
        if (pack.Stone >= MaterialLimit)
            return BuildNotice.PackFull;

        excavations.Add(cell);
        travel[player] = profile with
        {
            Survival = pack with { Stone = (byte)(pack.Stone + 1), Mining = (byte)Math.Min(pack.Mining + 1, 20) }
        };
        if (Save())
            return BuildNotice.Changed;

        excavations.Remove(cell);
        if (prior is null)
            travel.Remove(player);
        else
            travel[player] = prior;
        return BuildNotice.SaveFailed;
    }

    private TerrainCell? FindDigTarget(Vector3 eye, Vector3 look)
    {
        for (var distance = 0.05f; distance <= ExcavationRules.Reach; distance += 0.05f)
        {
            var point = eye + look * distance;
            var cell = TerrainCell.At(point.X, point.Y, point.Z);
            if (blocks.ContainsKey((cell.X, cell.Y, cell.Z)) ||
                WorldSites.InWillowbankShelter(point.X, point.Y, point.Z))
                return null;
            if (IsNaturalSolid(point.X, point.Y, point.Z))
                return cell;
        }
        return null;
    }
}
