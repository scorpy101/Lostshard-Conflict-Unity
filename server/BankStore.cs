using Lostshard.Protocol;

internal sealed partial class ConstructionStore
{
    private const int MaxPurses = 128;
    private const int MaxVoluntaryBags = 64;
    private static readonly TimeSpan VoluntaryBagLifetime = TimeSpan.FromMinutes(5);
    private const int WithdrawAmount = 10;
    private readonly Dictionary<Guid, DroppedPurse> purses = [];

    public BankStatus ReadBank(Guid who, TravelPoint location)
    {
        lock (gate)
        {
            var purse = FindPurse(location, 8);
            return new BankStatus(TownLayout.InBank(location.X, location.Y, location.Z),
                Profile(who).CarriedGold, purse?.Gold ?? 0, purse?.Position, purse?.Supplies is not null,
                purse?.Supplies?.Kinds ?? LootKind.None);
        }
    }

    public CombatNotice Bank(Guid who, TravelPoint location, CombatIntent intent)
    {
        lock (gate)
        {
            var profile = Profile(who);
            if (intent == CombatIntent.RecoverGold)
                return RecoverBelongings(profile, location);

            if (!TownLayout.InBank(location.X, location.Y, location.Z))
                return CombatNotice.BankRequired;
            if (intent == CombatIntent.DepositGold)
            {
                if (profile.CarriedGold <= 0 || profile.BankGold > int.MaxValue - profile.CarriedGold)
                    return CombatNotice.GoldUnavailable;
                return ReplaceProfile(profile with { CarriedGold = 0, BankGold = profile.BankGold + profile.CarriedGold })
                    ? CombatNotice.Deposited : CombatNotice.TravelSaveFailed;
            }
            var amount = Math.Min(WithdrawAmount, profile.BankGold);
            if (amount <= 0 || profile.CarriedGold > int.MaxValue - amount)
                return CombatNotice.GoldUnavailable;
            return ReplaceProfile(profile with { CarriedGold = profile.CarriedGold + amount, BankGold = profile.BankGold - amount })
                ? CombatNotice.Withdrew : CombatNotice.TravelSaveFailed;
        }
    }

    public LootPileState[] ReadVisibleLoot(TravelPoint location)
    {
        lock (gate)
        {
            var now = DateTimeOffset.UtcNow;
            return purses.Values
                .Where(bag => bag.ExpiresAt is null || bag.ExpiresAt > now)
                .Select(bag => (Bag: bag, Distance: DistanceSquared(location, bag.Position)))
                .Where(candidate => candidate.Distance <= 18 * 18)
                .OrderBy(candidate => candidate.Distance)
                .Take(PresenceWire.MaxLootPiles)
                .Select(candidate => new LootPileState(candidate.Bag.Id, candidate.Bag.Position,
                    candidate.Bag.Gold, candidate.Bag.Supplies?.Kinds ?? LootKind.None))
                .ToArray();
        }
    }

    public void DropBelongings(Guid who, TravelPoint position)
    {
        lock (gate)
        {
            RemoveExpiredBags(DateTimeOffset.UtcNow);
            var profile = Profile(who);
            if (!position.IsValid || purses.Count >= MaxPurses)
                return;
            var pack = profile.Survival ?? EmptyPack;
            var supplies = new LootSupplies(pack with
                {
                    Mining = 0, Woodcutting = 0,
                    Armor = pack.Armor == ArmorState.Worn ? ArmorState.Packed : pack.Armor
                },
                profile.RuneDust, profile.Feathers, profile.Petals, profile.MendScrolls, profile.Embers, profile.LightScrolls,
                profile.ScreechScrolls, profile.GateScrolls,profile.HasBuildingPlan);
            if (supplies.Empty && profile.CarriedGold == 0)
                return;

            var purse = new DroppedPurse(Guid.NewGuid(), position, profile.CarriedGold, supplies.Empty ? null : supplies);
            purses.Add(purse.Id, purse);
            if (!ReplaceProfile(profile with
                {
                    HasBuildingPlan=false, CarriedGold = 0, Survival = new SurvivalPack(Mining: pack.Mining, Woodcutting: pack.Woodcutting),
                    RuneDust = 0, Feathers = 0, Petals = 0, MendScrolls = 0, Embers = 0, LightScrolls = 0,
                    ScreechScrolls = 0, GateScrolls = 0
                }))
                purses.Remove(purse.Id);
        }
    }

    public CombatNotice DropItem(Guid who, TravelPoint position, string selection)
    {
        var parts = selection.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2 || !byte.TryParse(parts[1], out var quantity) || quantity == 0)
            return CombatNotice.NothingToDrop;
        lock (gate)
        {
            if (!CanLand(position))
                return CombatNotice.DropNeedsGround;
            var now = DateTimeOffset.UtcNow;
            RemoveExpiredBags(now);
            if (purses.Count >= MaxPurses || purses.Values.Count(bag => bag.ExpiresAt.HasValue) >= MaxVoluntaryBags)
                return CombatNotice.TooManyDrops;
            var profile = Profile(who);
            if (!ChangeCarriedItem(profile, parts[0], -quantity, out var remaining, out var removed) || removed == 0)
                return CombatNotice.NothingToDrop;

            if (!ChangeCarriedItem(Profile(Guid.Empty), parts[0], -removed, out var dropped, out var packed) ||
                packed != -removed)
                return CombatNotice.NothingToDrop;
            var supplies = new LootSupplies(dropped.Survival ?? EmptyPack, dropped.RuneDust, dropped.Feathers,
                dropped.Petals, dropped.MendScrolls, dropped.Embers, dropped.LightScrolls, dropped.ScreechScrolls, dropped.GateScrolls,dropped.HasBuildingPlan);
            var purse = new DroppedPurse(Guid.NewGuid(), position, 0, supplies, now + VoluntaryBagLifetime);
            purses.Add(purse.Id, purse);
            if (ReplaceProfile(remaining))
                return CombatNotice.ItemDropped;
            purses.Remove(purse.Id);
            return CombatNotice.TravelSaveFailed;
        }
    }

    private CombatNotice RecoverBelongings(TravelProfile profile, TravelPoint location)
    {
        var purse = FindPurse(location, 2.4);
        if (purse is null)
            return CombatNotice.PurseMissing;
        if (profile.CarriedGold > int.MaxValue - purse.Gold)
            return CombatNotice.PackFull;

        var revised = profile with { CarriedGold = profile.CarriedGold + purse.Gold };
        var remainder = EmptyPack;
        bool planRemainder=false;
        if (purse.Supplies is { } goods)
        {
            var pack = profile.Survival ?? EmptyPack;
            if (!TryCombinePacks(pack, goods.Pack, out var merged) ||
                revised.RuneDust + goods.RuneDust + revised.VendorStock > MaxOwnedDust || revised.Feathers + goods.Feathers > 40 ||
                revised.Petals + goods.Petals > 40 || revised.MendScrolls + goods.MendScrolls > byte.MaxValue ||
                revised.Embers + goods.Embers > EmberLimit || revised.LightScrolls + goods.LightScrolls > byte.MaxValue ||
                revised.ScreechScrolls + goods.ScreechScrolls > byte.MaxValue || revised.GateScrolls + goods.GateScrolls > byte.MaxValue)
                return CombatNotice.PackFull;
            remainder = new SurvivalPack(Tools: pack.Tools & goods.Pack.Tools,
                Armor: pack.Armor != ArmorState.None && goods.Pack.Armor != ArmorState.None
                    ? ArmorState.Packed : ArmorState.None);
            planRemainder=goods.HasBuildingPlan&&revised.HasBuildingPlan;
            if (purse.Gold == 0 && goods == new LootSupplies(remainder,HasBuildingPlan:planRemainder))
                return CombatNotice.LootAlreadyOwned;
            revised = revised with
            {
                Survival = merged, RuneDust = (byte)(revised.RuneDust + goods.RuneDust),
                Feathers = (byte)(revised.Feathers + goods.Feathers), Petals = (byte)(revised.Petals + goods.Petals),
                MendScrolls = (byte)(revised.MendScrolls + goods.MendScrolls),
                Embers = (byte)(revised.Embers + goods.Embers),
                LightScrolls = (byte)(revised.LightScrolls + goods.LightScrolls),
                ScreechScrolls = (byte)(revised.ScreechScrolls + goods.ScreechScrolls),
                HasBuildingPlan=revised.HasBuildingPlan||goods.HasBuildingPlan,
                GateScrolls = (byte)(revised.GateScrolls + goods.GateScrolls)
            };
        }

        if (remainder == EmptyPack&&!planRemainder)
            purses.Remove(purse.Id);
        else
            purses[purse.Id] = purse with { Gold = 0, Supplies = new LootSupplies(remainder,HasBuildingPlan:planRemainder) };
        if (ReplaceProfile(revised))
            return CombatNotice.PurseRecovered;
        purses[purse.Id] = purse;
        return CombatNotice.TravelSaveFailed;
    }

    private static bool TryCombinePacks(SurvivalPack current, SurvivalPack drop, out SurvivalPack merged)
    {
        merged = current;
        if (current.Branches + drop.Branches > MaterialLimit || current.Stone + drop.Stone > MaterialLimit ||
            current.Timber + drop.Timber > MaterialLimit || current.Copper + drop.Copper > MaterialLimit ||
            current.Iron + drop.Iron > MaterialLimit || current.Clay + drop.Clay > MaterialLimit ||
            current.Berries + drop.Berries > MaterialLimit || current.TimberBlocks + drop.TimberBlocks > MaterialLimit ||
            current.StoneBlocks + drop.StoneBlocks > MaterialLimit || current.TerracottaBlocks + drop.TerracottaBlocks > MaterialLimit ||
            current.GlassBlocks + drop.GlassBlocks > MaterialLimit ||
            current.Doors + drop.Doors > MaterialLimit || current.Coal + drop.Coal > MaterialLimit ||
            current.Chests + drop.Chests > MaterialLimit ||
            current.Campfires + drop.Campfires > MaterialLimit || current.RawMeat + drop.RawMeat > MaterialLimit ||
            current.CookedMeat + drop.CookedMeat > MaterialLimit ||
            current.Stew + drop.Stew > MaterialLimit || current.Arrows + drop.Arrows > MaterialLimit ||
            current.RawFish + drop.RawFish > MaterialLimit || current.CookedFish + drop.CookedFish > MaterialLimit)
            return false;
        merged = current with
        {
            Branches = (byte)(current.Branches + drop.Branches), Stone = (byte)(current.Stone + drop.Stone),
            Timber = (byte)(current.Timber + drop.Timber), Copper = (byte)(current.Copper + drop.Copper),
            Iron = (byte)(current.Iron + drop.Iron), Clay = (byte)(current.Clay + drop.Clay),
            Berries = (byte)(current.Berries + drop.Berries), TimberBlocks = (byte)(current.TimberBlocks + drop.TimberBlocks),
            StoneBlocks = (byte)(current.StoneBlocks + drop.StoneBlocks), TerracottaBlocks = (byte)(current.TerracottaBlocks + drop.TerracottaBlocks),
            GlassBlocks = (byte)(current.GlassBlocks + drop.GlassBlocks),
            Tools = current.Tools | drop.Tools, Doors = (byte)(current.Doors + drop.Doors),
            Armor = current.Armor != ArmorState.None ? current.Armor : drop.Armor, Coal = (byte)(current.Coal + drop.Coal),
            Chests = (byte)(current.Chests + drop.Chests), Campfires = (byte)(current.Campfires + drop.Campfires),
            RawMeat = (byte)(current.RawMeat + drop.RawMeat), CookedMeat = (byte)(current.CookedMeat + drop.CookedMeat),
            Stew = (byte)(current.Stew + drop.Stew), Arrows = (byte)(current.Arrows + drop.Arrows),
            RawFish = (byte)(current.RawFish + drop.RawFish), CookedFish = (byte)(current.CookedFish + drop.CookedFish)
        };
        return true;
    }

    private DroppedPurse? FindPurse(TravelPoint location, double radius)
    {
        var now = DateTimeOffset.UtcNow;
        var nearest = radius * radius;
        DroppedPurse? found = null;
        foreach (var bag in purses.Values)
        {
            var distance = DistanceSquared(location, bag.Position);
            if (bag.ExpiresAt <= now || distance > nearest)
                continue;
            nearest = distance;
            found = bag;
        }
        return found;
    }

    private void RemoveExpiredBags(DateTimeOffset now)
    {
        foreach (var (id, bag) in purses)
            if (bag.ExpiresAt <= now)
                purses.Remove(id);
    }

    private static double DistanceSquared(TravelPoint a, TravelPoint b) =>
        (a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y) + (a.Z - b.Z) * (a.Z - b.Z);

    private sealed record DroppedPurse(Guid Id, TravelPoint Position, int Gold, LootSupplies? Supplies = null,
        DateTimeOffset? ExpiresAt = null);
    private sealed record LootSupplies(SurvivalPack Pack, byte RuneDust = 0, byte Feathers = 0,
        byte Petals = 0, byte MendScrolls = 0, byte Embers = 0, byte LightScrolls = 0, byte ScreechScrolls = 0,
        byte GateScrolls = 0, bool HasBuildingPlan=false)
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public LootKind Kinds
        {
            get
            {
                var kinds = HasBuildingPlan?LootKind.Equipment:LootKind.None;
                if (Pack is { Branches: > 0 } or { Stone: > 0 } or { Timber: > 0 } or { Copper: > 0 } or
                    { Iron: > 0 } or { Clay: > 0 } or { TimberBlocks: > 0 } or { StoneBlocks: > 0 } or
                    { TerracottaBlocks: > 0 } or { Doors: > 0 } or { Coal: > 0 } or { Chests: > 0 } or
                    { Campfires: > 0 } or { GlassBlocks: > 0 })
                    kinds |= LootKind.Materials;
                if (Pack is { Tools: not ToolsOwned.None } or { Armor: not ArmorState.None } or { Arrows: > 0 })
                    kinds |= LootKind.Equipment;
                if (Pack is { Berries: > 0 } or { RawMeat: > 0 } or { CookedMeat: > 0 } or
                    { Stew: > 0 } or { RawFish: > 0 } or { CookedFish: > 0 })
                    kinds |= LootKind.Food;
                if (RuneDust > 0 || Feathers > 0 || Petals > 0 || Embers > 0)
                    kinds |= LootKind.Reagents;
                if (MendScrolls > 0 || LightScrolls > 0 || ScreechScrolls > 0 || GateScrolls > 0)
                    kinds |= LootKind.Scrolls;
                return kinds;
            }
        }

        public bool Empty => Pack == new SurvivalPack() && RuneDust == 0 && Feathers == 0 && Petals == 0 &&
            MendScrolls == 0 && Embers == 0 && LightScrolls == 0 && ScreechScrolls == 0 && GateScrolls == 0 && !HasBuildingPlan;
    }
}
