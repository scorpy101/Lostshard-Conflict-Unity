using Lostshard.Protocol;

internal sealed partial class ConstructionStore
{
    private const int MarkCount = 3;
    private const int CleansePrice = 20;
    private readonly Dictionary<Guid, TravelProfile> travel = [];

    public TravelStatus ReadTravel(Guid player, TravelPoint? relocation)
    {
        lock (gate)
        {
            var profile = Profile(player);
            byte marks = 0;
            for (var i = 0; i < MarkCount; i++)
                if (profile.Marks[i].HasValue)
                    marks |= (byte)(1 << i);
            return new TravelStatus(marks, profile.RuneDust, profile.BankGold, relocation);
        }
    }

    public CombatNotice SaveMark(Guid player, int slot, TravelPoint point)
    {
        lock (gate)
        {
            if (!CanLand(point))
                return CombatNotice.MarkBlocked;
            var previous = Profile(player);
            var marks = (TravelPoint?[])previous.Marks.Clone();
            marks[slot] = point;
            return ReplaceProfile(previous with { Marks = marks }) ? CombatNotice.Marked : CombatNotice.TravelSaveFailed;
        }
    }

    public (CombatNotice Notice, TravelPoint? Destination) CheckRecall(Guid player, int slot)
    {
        lock (gate)
        {
            var profile = Profile(player);
            if (profile.Marks[slot] is not { } destination)
                return (CombatNotice.MarkMissing, null);
            if (profile.RuneDust == 0)
                return (CombatNotice.NeedRuneDust, null);
            if (!CanLand(destination))
                return (CombatNotice.MarkBlocked, null);
            return (CombatNotice.RecallCasting, destination);
        }
    }

    public CombatNotice CompleteRecall(Guid player, int slot, TravelPoint expected)
    {
        lock (gate)
        {
            var profile = Profile(player);
            if (profile.Marks[slot] != expected)
                return CombatNotice.MarkMissing;
            if (!CanLand(expected))
                return CombatNotice.MarkBlocked;
            if (profile.RuneDust == 0)
                return CombatNotice.NeedRuneDust;
            return ReplaceProfile(profile with { RuneDust = (byte)(profile.RuneDust - 1) })
                ? CombatNotice.Recalled : CombatNotice.TravelSaveFailed;
        }
    }

    public CombatNotice CleanseMarks(Guid player, TravelPoint position)
    {
        lock (gate)
        {
            var plot = plots.FirstOrDefault(item => item.Owner == player &&
                item.Contains(Cell(position.X), Cell(position.Z)));
            if (plot.Owner == Guid.Empty)
                return CombatNotice.CleanseRequiresOwner;

            var replacements = new Dictionary<Guid, TravelProfile>();
            foreach (var old in travel.Values)
            {
                if (CanEditPlot(plot, old.Player))
                    continue;
                var marks = old.Marks.Select(mark => mark is { } destination &&
                        plot.Contains(Cell(destination.X), Cell(destination.Z)) ? null : mark).ToArray();
                if (!old.Marks.AsSpan().SequenceEqual(marks))
                    replacements.Add(old.Player, old with { Marks = marks });
            }
            if (replacements.Count == 0)
                return CombatNotice.CleanseNoMarks;

            var owner = Profile(player);
            if (owner.BankGold < CleansePrice)
                return CombatNotice.CleanseNeedGold;
            replacements.Add(player, owner with { BankGold = owner.BankGold - CleansePrice });
            return ReplaceProfiles(replacements.Values) ? CombatNotice.Cleansed : CombatNotice.TravelSaveFailed;
        }
    }

    private bool CanLand(TravelPoint point)
    {
        if (!point.IsValid || WorldSites.InWillowbankShelter(point.X, point.Y + 0.5, point.Z) ||
            TownLayout.SolidStructure(point.X, point.Y + 0.5, point.Z, 0.24) ||
            TownLayout.SolidStructure(point.X, point.Y + 1.38, point.Z, 0.24) ||
            ForestRules.BlocksBody(point.X, point.Y, point.Z, forestCuts))
            return false;

        var ground = DestinationSupport(point);
        var support = Cell(point.Y - 0.05f);
        var x = Cell(point.X);
        var z = Cell(point.Z);
        if ((Math.Abs(point.Y - ground) > 0.28) &&
            (Math.Abs((support + 1) * WorldBlock.CellSize - point.Y) > 0.18f ||
            !HasSolidPlacedBlock(x, support, z)))
            return false;

        for (var xx = Cell(point.X - 0.23f); xx <= Cell(point.X + 0.23f); xx++)
        for (var yy = Cell(point.Y + 0.075f); yy <= Cell(point.Y + 1.45f); yy++)
        for (var zz = Cell(point.Z - 0.23f); zz <= Cell(point.Z + 0.23f); zz++)
            if (PlacedSolidAt(Math.Clamp(point.X,xx*WorldBlock.CellSize+.01,(xx+1)*WorldBlock.CellSize-.01),Math.Max(point.Y+.075,yy*WorldBlock.CellSize+.02),Math.Clamp(point.Z,zz*WorldBlock.CellSize+.01,(zz+1)*WorldBlock.CellSize-.01)) ||
                (IsNaturalSolid(Math.Clamp(point.X, xx * TerrainCell.Size + 0.02, (xx + 1) * TerrainCell.Size - 0.02),
                    Math.Max(point.Y + 0.075, yy * TerrainCell.Size + 0.02),
                    Math.Clamp(point.Z, zz * TerrainCell.Size + 0.02, (zz + 1) * TerrainCell.Size - 0.02)) &&
                    yy != Cell(point.Y)))
                return false;

        return true;
    }

    private double DestinationSupport(TravelPoint point)
    {
        var natural = NaturalSupportNear(point);
        var ceiling = point.Y + 0.15;
        var built = OrderGeometry.ReplacesLegacy(point.X, point.Z) ? OrderGeometry.Support(point.X, point.Z, ceiling) :
            Math.Max(TownLandmarks.Support(point.X, point.Z, ceiling), TownLayout.BuildingSupport(point.X, point.Z, ceiling));
        for(int y=Cell(point.Y+.3f);y>=Cell(point.Y)-4;y--)
            if(blocks.TryGetValue((Cell(point.X),y,Cell(point.Z)),out var block)&&!DoorBlock.IsOpen(block.Material))
            {
                var surface=(y+(BuildingPlan.IsSlope(block.Material)?BuildingPlan.Surface(block.Material,point.X/WorldBlock.CellSize-block.X,point.Z/WorldBlock.CellSize-block.Z):1))*WorldBlock.CellSize;
                if(surface<=ceiling+.15)built=Math.Max(built,surface);
            }
        built=Math.Max(built,ModuleSupport(point.X,point.Z,ceiling));
        return double.IsFinite(natural) ? Math.Max(natural, built) : built;
    }

    private TravelProfile Profile(Guid player) => travel.TryGetValue(player, out var profile)
        ? profile : new TravelProfile(player, new TravelPoint?[MarkCount], 0, 0, Survival: new SurvivalPack(), Feathers: 0);

    private bool ReplaceProfile(TravelProfile profile) => ReplaceProfiles([profile]);

    private bool ReplaceProfiles(IEnumerable<TravelProfile> replacements)
    {
        var prepared = new List<TravelProfile>();
        foreach (var replacement in replacements)
        {
            var (slots, overflow) = ReconcileInventory(replacement);
            if (overflow)
            {
                var before = InventoryTotals(Profile(replacement.Player));
                if (InventoryTotals(replacement).Any(entry => entry.Value > before.GetValueOrDefault(entry.Key)))
                    return false;
            }
            prepared.Add(replacement with { Inventory = slots });
        }
        var previous = new Dictionary<Guid, TravelProfile?>();
        foreach (var item in prepared)
        {
            previous.Add(item.Player, travel.GetValueOrDefault(item.Player));
            travel[item.Player] = item;
        }
        if (Save(constructionChanged: false))
            return true;
        foreach (var (player, original) in previous)
        {
            if (original is null)
                travel.Remove(player);
            else
                travel[player] = original;
        }
        return false;
    }

    private sealed record TravelProfile(Guid Player, TravelPoint?[] Marks, byte RuneDust, int BankGold, byte VendorStock = 0, byte VendorPrice = 10, SurvivalPack? Survival = null, int CarriedGold = 0, byte MendScrolls = 0, byte Petals = 0, bool KnowsMend = false, byte Feathers = 0, CombatSkills Skills = default, byte Embers = 0,
        byte LightScrolls = 0, bool KnowsLight = false, byte ScreechScrolls = 0, bool KnowsScreech = false,
        byte[]? Vault = null, LawState Law = default, TradeSkills TradeSkills = default,
        string? CharacterName = null, DateTimeOffset CharacterNamedAt = default, CreatureKind? Companion = null,
        VendorShelf VendorShelf = default, byte GateScrolls = 0, bool KnowsGate = false,
        HuntContractStage BriarbackContract = HuntContractStage.Available, byte RecoveredRelics = 0,
        bool BoughtFirstShelter = false, InventorySlot[]? Inventory = null, bool HasBuildingPlan = false);
}
