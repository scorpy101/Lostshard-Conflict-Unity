using System.Numerics;
using Lostshard.Protocol;

internal sealed partial class ConstructionStore
{
    private readonly HashSet<TerrainCell> excavations = [];

    private bool IsNaturalSolid(double x, double y, double z) =>
        Wilderness.Solid(x, y, z) || (WorldTerrain.OnBridge(x,z)&&y>=WorldTerrain.BridgeBottom&&y<=WorldTerrain.BridgeTop || y<=GroundHeight(x,z)&&!ChaosCavern.IsOpen(x,y,z)&&!ChaosStairs.IsOpen(x,y,z)) && !excavations.Contains(TerrainCell.At(x, y, z));

    private double NaturalSupportNear(TravelPoint point)
    {
        if (ChaosStairs.TryFloor(point.X, point.Z, point.Y + 0.15, out var stairFloor))
            return stairFloor;
        if (ChaosCavern.TryFloor(point.X, point.Z, point.Y + 0.15, out var caveFloor))
            return caveFloor;
        var wall = Wilderness.Support(point.X, point.Z, point.Y + 0.15);
        if (double.IsFinite(wall) && wall >= point.Y - 0.30)
            return wall;
        var natural = point.Y >= WorldTerrain.BridgeTop - 0.10 && WorldTerrain.OnBridge(point.X, point.Z)
            ? WorldTerrain.GroundAt(point.X, point.Z) : GroundHeight(point.X, point.Z);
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

    private BuildNotice Dig(WorldBlock request, Guid player, PlayerPose actor, bool creative)
    {
        var cell = new TerrainCell(request.X, request.Y, request.Z);
        if (!cell.IsValid || cell.Y*TerrainCell.Size >= Math.Max(Math.Max(GroundHeight(cell.X*.75,cell.Z*.75),GroundHeight((cell.X+1)*.75,cell.Z*.75)),Math.Max(GroundHeight(cell.X*.75,(cell.Z+1)*.75),GroundHeight((cell.X+1)*.75,(cell.Z+1)*.75))) || excavations.Contains(cell))
            return BuildNotice.AimAtTerrain;
        if (ExcavationRules.Reserved(cell) || Wilderness.Reserved((cell.X + 0.5) * TerrainCell.Size, (cell.Z + 0.5) * TerrainCell.Size) ||
            plots.Any(plot => plot.Contains(cell.X, cell.Z) && !CanEditPlot(plot, player)))
            return BuildNotice.Protected;
        if (excavations.Count >= ConstructionWire.MaxExcavations)
            return BuildNotice.LimitReached;

        var eye = CombatAim.Eye(actor);
        var look = CombatAim.Forward(actor);
        if (FindDigTarget(eye, look) != cell)
            return BuildNotice.AimAtTerrain;

        var prior = travel.GetValueOrDefault(player);
        var profile = prior ?? Profile(player);
        var pack = profile.Survival ?? EmptyPack;
        var tool = HeldBreakingTool(pack, actor);
        if (!creative && (tool & SurvivalRules.Picks) == 0)
            return BuildNotice.NeedPick;
        if (!creative && pack.Stone >= MaterialLimit)
            return BuildNotice.PackFull;
        if (!creative && !BlockBroken(player, request with { Material = 0 }, BuildAction.Dig, tool))
            return BuildNotice.Breaking;

        excavations.Add(cell);
        if (!creative)
            travel[player] = profile with
            {
                Survival = pack with { Stone = (byte)(pack.Stone + 1), Mining = (byte)Math.Min(pack.Mining + 1, 20) }
            };
        if (Save())
        {
            ClearBlockDamage(request);
            return BuildNotice.Changed;
        }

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
