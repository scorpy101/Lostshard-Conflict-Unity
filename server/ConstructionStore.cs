using System.Text.Json;
using System.Text.Json.Serialization;
using System.Numerics;
using Lostshard.Protocol;

internal sealed partial class ConstructionStore
{
    private static readonly JsonSerializerOptions saveOptions = new()
    {
        IgnoreReadOnlyProperties = true
    };
    private readonly string path;
    private readonly Lock gate = new();
    private readonly Dictionary<(int X, int Y, int Z), WorldBlock> blocks = [];
    private readonly List<LandPlot> plots = [];
    private SavedWorld snapshot = new([], [], Excavations: []);
    private int campfireCount;
    private long revision = DateTime.UtcNow.Ticks;
    internal WildernessLayout Wilderness { get; }

    public ConstructionStore(string path, WorldGeneration newWorld = default)
    {
        this.path = path;
        if (!File.Exists(path))
        {
            Wilderness = new WildernessLayout(newWorld);
            if (newWorld != default && !Save())
                throw new IOException("Could not save the generated world.");
            return;
        }

        var data = File.ReadAllText(path);
        var saved = data.AsSpan().TrimStart().StartsWith("[")
            ? new SavedWorld(JsonSerializer.Deserialize<WorldBlock[]>(data) ?? [], [])
            : JsonSerializer.Deserialize<SavedWorld>(data) ?? new SavedWorld([], []);
        Wilderness = new WildernessLayout(saved.Generation);
        foreach (var block in (saved.Blocks ?? []).Take(ConstructionWire.MaxBlocks))
        {
            if (block.ValidLocation && block.ValidMaterial)
                blocks.TryAdd((block.X, block.Y, block.Z), block);
        }
        foreach (var plot in (saved.Plots ?? []).Take(ConstructionWire.MaxPlots))
        {
            if (ValidPlot(plot) && plots.All(other => !other.Intersects(plot) && other.Owner != plot.Owner))
                plots.Add(plot);
        }
        foreach (var cell in (saved.Excavations ?? []).Take(ConstructionWire.MaxExcavations))
        {
            if (cell.IsValid)
                excavations.Add(cell);
        }
        foreach (var profile in saved.Travel ?? [])
        {
            if (profile.Player != Guid.Empty && profile.Marks is { Length: MarkCount } &&
                profile.Marks.All(mark => mark is null || mark.Value.IsValid) &&
                profile.BankGold >= 0 && profile.CarriedGold >= 0)
                travel.TryAdd(profile.Player, profile with { VendorPrice = ValidPrice(profile.VendorPrice) ? profile.VendorPrice : (byte)10 });
        }
        var loadedAt = DateTimeOffset.UtcNow;
        foreach (var purse in (saved.Purses ?? []).Where(bag => bag.ExpiresAt is null || bag.ExpiresAt > loadedAt).Take(MaxPurses))
        {
            if (purse.Id != Guid.Empty && purse.Position.IsValid && purse.Gold >= 0 &&
                (purse.Gold > 0 || purse.Supplies is { Empty: false }))
                purses.TryAdd(purse.Id, purse);
        }
        foreach (var module in saved.Modules ?? [])
            if(ModularBuilding.Valid(module) && module.Id>0 && module.Health>0){modules.TryAdd(module.Id,module);nextModuleId=Math.Max(nextModuleId,module.Id+1);}
        grades.AddRange((saved.Grades??[]).Where(g=>Math.Abs(g.X)<190&&Math.Abs(g.Z)<190&&float.IsFinite(g.Height)).Take(TerrainGrading.MaxPatches));
        LoadClans(saved.Clans);
        LoadChests(saved.Chests ?? []);
        UpdateSnapshot();
    }

    public bool BlocksSight(Vector3 source, Vector3 direction, float distance, WorldBlock? endpoint = null)
    {
        lock (gate)
        {
            if (RockBlocks(source,direction,distance) || ForestRules.Aim(source, direction, forestCuts, distance) is not null)
                return true;
            for (var along = 0.15f; along < distance; along += 0.15f)
            {
                var point = source + along * direction;
                if (endpoint is { } last && Cell(point.X) == last.X && Cell(point.Y) == last.Y && Cell(point.Z) == last.Z)
                    return false;
                if (WorldSites.InWillowbankShelter(point.X, point.Y, point.Z) || TownLayout.SolidStructure(point.X, point.Y, point.Z) ||
                    IsNaturalSolid(point.X, point.Y, point.Z) ||
                    PlacedSolidAt(point.X,point.Y,point.Z))
                    return true;
            }
        }
        return false;
    }

    public BuildSnapshot Read(long knownRevision, BuildNotice notice = BuildNotice.None)
    {
        lock (gate)
            return Reply(knownRevision, notice);
    }

    public BuildSnapshot Resolve(BuildAction action, WorldBlock block, long knownRevision, Guid owner,
        PlayerPose actor, Guid nearbyBuilder, PlayerPose[] occupants, bool creative)
    {
        lock (gate)
        {
            if(action==BuildAction.LevelTerrain)return Reply(knownRevision,LevelTerrain(block,owner,actor,occupants,creative));
            if(action==BuildAction.ReadModules)return ReadModules(knownRevision);
            if(ModuleAction(action))return ReadModules(knownRevision,EditModule(action,block,owner,actor,occupants,creative));
            var result = action switch
            {
                BuildAction.Place or BuildAction.Remove or BuildAction.ToggleDoor => EditBlock(action, block, owner, actor, occupants, creative),
                BuildAction.PlacePlan=>PlacePlan(block,owner,actor,occupants,creative),
                BuildAction.Dig => Dig(block, owner, actor, creative),
                BuildAction.Claim or BuildAction.Release or BuildAction.TrustNearest or BuildAction.ClearTrust =>
                    EditPlot(action, owner, actor, nearbyBuilder),
                _ => BuildNotice.Invalid
            };
            var response = Reply(knownRevision, result);
            return result == BuildNotice.Breaking
                ? response with { BreakProgress = BlockBreakProgress(owner, block, action) }
                : response;
        }
    }

    private BuildSnapshot Reply(long knownRevision, BuildNotice notice) => knownRevision == revision
        ? new(notice, revision, null, null, null, Wilderness.Generation)
        : new(notice, revision, snapshot.Blocks, snapshot.Plots, snapshot.Excavations, Wilderness.Generation, Grades:grades.ToArray());

    private BuildNotice EditBlock(BuildAction action, WorldBlock block, Guid actorId, PlayerPose actor, PlayerPose[] occupants, bool creative)
    {
        if (!block.ValidLocation || (action == BuildAction.Place && !block.ValidMaterial))
            return BuildNotice.Invalid;
        var size = WorldBlock.CellSize;
        var center = new Vector3((block.X + 0.5f) * size, (block.Y + 0.5f) * size, (block.Z + 0.5f) * size);
        if (Vector3.DistanceSquared(center, CombatAim.Eye(actor)) > 6.1f * 6.1f)
            return BuildNotice.OutOfReach;
        if (plots.Any(plot => plot.Contains(block.X, block.Z) && !CanEditPlot(plot, actorId)) ||
            WorldSites.HasPublicClaim(center.X, center.Z) || Wilderness.Reserved(center.X, center.Z) ||
            action == BuildAction.Place && PublicCrossing.Reserved(center.X, center.Z))
            return BuildNotice.Protected;
        var key = (block.X, block.Y, block.Z);
        var existed = blocks.TryGetValue(key, out var old);
        if(action==BuildAction.Place&&ModuleIntersectsCell(block))return BuildNotice.Overlap;
        if (action == BuildAction.Place && DoorBlock.IsDoor(block.Material))
            return PlaceDoor(block, actorId, actor, occupants, creative);
        if (action == BuildAction.ToggleDoor || existed && DoorBlock.IsDoor(old.Material))
            return action == BuildAction.Place ? BuildNotice.Invalid : EditDoor(old, actorId, actor, occupants, action, creative);
        var prior = travel.GetValueOrDefault(actorId);
        var profile = prior ?? Profile(actorId);
        var pack = profile.Survival ?? EmptyPack;
        var material = action == BuildAction.Place ? block.Material : old.Material;
        var currentQuantity = BlockQuantity(pack, material);
        var chest = chests.GetValueOrDefault(key);
        if (action == BuildAction.Remove && material == ChestBlock.Material && chest?.Contents.Any(count => count != 0) == true)
            return BuildNotice.ChestNotEmpty;

        if (action == BuildAction.Place)
        {
            if (blocks.Count >= ConstructionWire.MaxBlocks)
                return BuildNotice.LimitReached;
            if (existed)
                return BuildNotice.Invalid;
            var cell = new TerrainCell(block.X, block.Y, block.Z);
            if (!excavations.Contains(cell) && (block.Y + 1) * size <= WorldTerrain.Height(center.X, center.Z))
                return BuildNotice.Invalid;
            if (!creative && currentQuantity == 0)
                return BuildNotice.NeedMaterial;
            blocks.Add(key, block);
        }
        else
        {
            if (!existed)
                return BuildNotice.Invalid;
            if (!creative && currentQuantity >= MaterialLimit)
                return BuildNotice.PackFull;
            if (!creative && !BlockBroken(actorId, old, action, HeldBreakingTool(pack, actor)))
                return BuildNotice.Breaking;
            blocks.Remove(key);
            chests.Remove(key);
        }

        if (!creative)
            travel[actorId] = profile with { Survival = WithBlockQuantity(pack, material,
            (byte)(currentQuantity + (action == BuildAction.Place ? -1 : 1))) };
        if (Save())
        {
            ClearBlockDamage(block);
            return BuildNotice.Changed;
        }

        if (prior is null)
            travel.Remove(actorId);
        else
            travel[actorId] = prior;
        if (chest is not null)
            chests[key] = chest;
        if (existed)
            blocks[key] = old;
        else
            blocks.Remove(key);
        return BuildNotice.SaveFailed;
    }

    private BuildNotice EditPlot(BuildAction action, Guid owner, PlayerPose actor, Guid builder)
    {
        var x = Cell(actor.X);
        var z = Cell(actor.Z);
        var index = plots.FindIndex(plot => plot.Owner == owner);
        if (action == BuildAction.Claim)
        {
            var plot = new LandPlot(x, z, owner, Guid.Empty);
            if (index >= 0)
                return BuildNotice.AlreadyOwnPlot;
            if (plots.Count >= ConstructionWire.MaxPlots)
                return BuildNotice.LimitReached;
            if (owner == Guid.Empty || WorldSites.PlotSiteReserved(x, z, actor.X, actor.Z, Wilderness))
                return BuildNotice.Reserved;
            if (plots.Any(plot.Intersects))
                return BuildNotice.Overlap;
            plots.Add(plot);
            if (Save())
                return BuildNotice.Changed;
            plots.RemoveAt(plots.Count - 1);
            return BuildNotice.SaveFailed;
        }

        if (index < 0 || !plots[index].Contains(x, z))
            return BuildNotice.NeedOwnedPlot;
        var old = plots[index];
        if (action == BuildAction.TrustNearest && (builder == Guid.Empty || builder == owner))
            return BuildNotice.NoBuilderNearby;

        if (action == BuildAction.Release)
            return ReleasePlot(index, old);

        plots[index] = old with { TrustedBuilder = action == BuildAction.TrustNearest ? builder : Guid.Empty };
        if (Save())
            return BuildNotice.Changed;

        plots[index] = old;
        return BuildNotice.SaveFailed;
    }

    private static bool ValidPlot(LandPlot plot) => plot.Owner != Guid.Empty && WorldSites.ValidPlotCenter(plot.X, plot.Z);

    private static int Cell(float value) => (int)MathF.Floor(value / WorldBlock.CellSize);

    private void UpdateSnapshot()
    {
        snapshot = new(blocks.Values.ToArray(), plots.ToArray(), Excavations: excavations.ToArray());
        campfireCount = snapshot.Blocks.Count(block => block.Material == CampfireBlock.Material);
    }

    private bool Save(bool constructionChanged = true)
    {
        var candidate = new SavedWorld(constructionChanged ? blocks.Values.ToArray() : snapshot.Blocks,
            constructionChanged ? plots.ToArray() : snapshot.Plots, travel.Values.ToArray(),
            constructionChanged ? excavations.ToArray() : snapshot.Excavations, purses.Values.ToArray(), clans.Values.ToArray(), chests.Values.ToArray(),
            Wilderness.Generation,modules.Values.ToArray(),grades.ToArray());
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(candidate, saveOptions));
            // Windows scanners can briefly hold the destination without delete sharing.
            // Retry only that rename; the candidate and in-memory transaction stay intact.
            for(int attempt=0;;attempt++)
            {
                try{File.Move(path + ".tmp", path, overwrite: true);break;}
                catch(Exception error) when(attempt<4 && OperatingSystem.IsWindows() &&
                    error is IOException or UnauthorizedAccessException && (error.HResult & 65535) is 5 or 32 or 33)
                {System.Threading.Thread.Sleep(10 << attempt);}
            }
            snapshot = candidate;
            if (constructionChanged)
            {
                campfireCount = candidate.Blocks.Count(block => block.Material == CampfireBlock.Material);
                revision++;
            }
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Construction save failed: {error.Message}");
            return false;
        }
    }

    private sealed record SavedWorld(WorldBlock[] Blocks, LandPlot[] Plots, TravelProfile[]? Travel = null, TerrainCell[]? Excavations = null,
        DroppedPurse[]? Purses = null, ClanRecord[]? Clans = null, ChestState[]? Chests = null, WorldGeneration Generation = default, BuildingModule[]? Modules = null, TerrainGrade[]? Grades = null);
}
