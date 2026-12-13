using Lostshard.Protocol;

internal sealed partial class ConstructionStore
{
    private const byte EmberLimit = 40;

    public byte ReadEmbers(Guid player)
    {
        lock (gate)
            return Profile(player).Embers;
    }

    public CombatNotice SpendEmber(Guid player)
    {
        lock (gate)
        {
            var profile = Profile(player);
            if (profile.Embers == 0)
                return CombatNotice.NoResources;
            return ReplaceProfile(profile with { Embers = (byte)(profile.Embers - 1) })
                ? CombatNotice.None : CombatNotice.TravelSaveFailed;
        }
    }

    public HuntStatus ReadHunt(Guid player, bool lootInReach, byte clearedRuins = 0)
    {
        lock (gate)
        {
            var profile = Profile(player);
            return new HuntStatus(profile.MendScrolls, profile.Petals, profile.KnowsMend, lootInReach, profile.Feathers,
                profile.LightScrolls, profile.KnowsLight, profile.ScreechScrolls, profile.KnowsScreech,
                profile.GateScrolls, profile.KnowsGate, profile.BriarbackContract, profile.RecoveredRelics, clearedRuins);
        }
    }

    public CombatNotice RewardRuin(Guid player, WildernessRuin ruin, bool guarded)
    {
        lock (gate)
        {
            var profile = Profile(player);
            var flag = 1 << ruin.Id;
            if ((profile.RecoveredRelics & flag) != 0)
                return CombatNotice.RuinRelicAlreadyRecovered;
            if (guarded)
                return CombatNotice.RuinRelicGuarded;
            if (profile.CarriedGold > int.MaxValue - ruin.RewardGold)
                return CombatNotice.PackFull;
            return ReplaceProfile(profile with
            {
                RecoveredRelics = (byte)(profile.RecoveredRelics | flag),
                CarriedGold = profile.CarriedGold + ruin.RewardGold
            }) ? CombatNotice.RuinRelicRecovered : CombatNotice.TravelSaveFailed;
        }
    }

    public CombatNotice RewardHunt(Guid player, CreatureKind kind, bool lightScroll)
    {
        lock (gate)
        {
            var profile = Profile(player);
            var pack = profile.Survival ?? EmptyPack;
            if (kind == CreatureKind.Fieldhen)
            {
                var scrolls = (byte)Math.Min(byte.MaxValue, profile.LightScrolls + (lightScroll ? 1 : 0));
                if (profile.Feathers >= 40 && scrolls == profile.LightScrolls && pack.RawMeat >= MaterialLimit)
                    return CombatNotice.PackFull;
                return ReplaceProfile(profile with
                {
                    Feathers = (byte)Math.Min(40, profile.Feathers + 2), LightScrolls = scrolls,
                    Survival = pack with { RawMeat = (byte)Math.Min(MaterialLimit, pack.RawMeat + 1) }
                })
                    ? CombatNotice.LootedCreature : CombatNotice.TravelSaveFailed;
            }
            if (kind == CreatureKind.MeadowHare)
            {
                if (pack.Berries >= MaterialLimit && pack.RawMeat >= MaterialLimit)
                    return CombatNotice.PackFull;
                return ReplaceProfile(profile with
                {
                    Survival = pack with { Berries = (byte)Math.Min(MaterialLimit, pack.Berries + 1),
                        RawMeat = (byte)Math.Min(MaterialLimit, pack.RawMeat + 1) }
                }) ? CombatNotice.LootedCreature : CombatNotice.TravelSaveFailed;
            }

            var gold = kind == CreatureKind.Cragwolf ? 12 : kind == CreatureKind.Briarback ? 8 : 15;
            if (HasHuntBonus(player))
                gold += Math.Max(1, gold / 5);
            if (profile.CarriedGold > int.MaxValue - gold)
                return CombatNotice.PackFull;
            var petals = kind == CreatureKind.Emberwisp ? 2 : 1;
            var screech = kind == CreatureKind.Cragwolf && !profile.KnowsScreech && profile.ScreechScrolls == 0;
            var scroll = kind == CreatureKind.Emberwisp && !profile.KnowsMend && profile.MendScrolls == 0;
            var gateScroll = kind == CreatureKind.Emberwisp && profile.GateScrolls < byte.MaxValue &&
                Random.Shared.NextDouble() < 0.05;
            var contractReady = kind == CreatureKind.Briarback && profile.BriarbackContract == HuntContractStage.Hunting;
            return ReplaceProfile(profile with
            {
                CarriedGold = profile.CarriedGold + gold,
                Embers = (byte)Math.Min(EmberLimit, profile.Embers + 2),
                RuneDust = (byte)Math.Min(100 - profile.VendorStock, profile.RuneDust + 1),
                Petals = (byte)Math.Min(40, profile.Petals + petals),
                MendScrolls = (byte)(profile.MendScrolls + (scroll ? 1 : 0)),
                ScreechScrolls = (byte)(profile.ScreechScrolls + (screech ? 1 : 0)),
                GateScrolls = (byte)(profile.GateScrolls + (gateScroll ? 1 : 0)),
                Feathers = (byte)Math.Min(40, profile.Feathers + 1),
                BriarbackContract = contractReady ? HuntContractStage.ReadyToTurnIn : profile.BriarbackContract,
                Survival = kind == CreatureKind.Briarback
                    ? pack with { RawMeat = (byte)Math.Min(MaterialLimit, pack.RawMeat + 2) } : profile.Survival
            }) ? (contractReady ? CombatNotice.ContractReady : CombatNotice.LootedCreature) : CombatNotice.TravelSaveFailed;
        }
    }

    private CombatNotice TradeHuntContract(TravelProfile profile, CombatIntent intent)
    {
        if (intent == CombatIntent.AcceptBriarbackContract)
        {
            if (profile.BriarbackContract != HuntContractStage.Available)
                return CombatNotice.ContractAlreadyActive;
            return ReplaceProfile(profile with { BriarbackContract = HuntContractStage.Hunting })
                ? CombatNotice.ContractAccepted : CombatNotice.TravelSaveFailed;
        }

        if (profile.BriarbackContract != HuntContractStage.ReadyToTurnIn)
            return CombatNotice.ContractNeedsLoot;
        if (profile.CarriedGold > int.MaxValue - HuntRules.BriarbackContractGold)
            return CombatNotice.PackFull;
        return ReplaceProfile(profile with
        {
            BriarbackContract = HuntContractStage.Available,
            CarriedGold = profile.CarriedGold + HuntRules.BriarbackContractGold
        }) ? CombatNotice.ContractPaid : CombatNotice.TravelSaveFailed;
    }

    private CombatNotice BuyBuilderBundle(TravelProfile profile, BuildingOffer offer)
    {
        if (profile.CarriedGold < offer.Price)
            return CombatNotice.NeedCarriedGold;
        var pack = profile.Survival ?? EmptyPack;
        var carried = BlockQuantity(pack, offer.Material);
        if (carried > MaterialLimit - offer.Pieces)
            return CombatNotice.VendorNoSpace;
        return ReplaceProfile(profile with
        {
            CarriedGold = profile.CarriedGold - offer.Price,
            Survival = WithBlockQuantity(pack, offer.Material, (byte)(carried + offer.Pieces))
        }) ? CombatNotice.BuilderBundleBought : CombatNotice.TravelSaveFailed;
    }

    public CombatNotice LearnLight(Guid player)
    {
        lock (gate)
        {
            var profile = Profile(player);
            if (profile.KnowsLight || profile.LightScrolls == 0)
                return CombatNotice.LightLocked;
            return ReplaceProfile(profile with { KnowsLight = true, LightScrolls = (byte)(profile.LightScrolls - 1) })
                ? CombatNotice.LightLearned : CombatNotice.TravelSaveFailed;
        }
    }

    public CombatNotice SpendLightReagent(Guid player)
    {
        lock (gate)
        {
            var profile = Profile(player);
            if (!profile.KnowsLight)
                return CombatNotice.LightLocked;
            var pack = profile.Survival ?? EmptyPack;
            if (pack.Coal == 0)
                return CombatNotice.NeedCoal;
            return ReplaceProfile(profile with { Survival = pack with { Coal = (byte)(pack.Coal - 1) } })
                ? CombatNotice.LightCast : CombatNotice.TravelSaveFailed;
        }
    }

    public CombatNotice LearnMend(Guid player)
    {
        lock (gate)
        {
            var profile = Profile(player);
            if (profile.KnowsMend || profile.MendScrolls == 0)
                return CombatNotice.MendLocked;
            return ReplaceProfile(profile with { KnowsMend = true, MendScrolls = (byte)(profile.MendScrolls - 1) })
                ? CombatNotice.MendLearned : CombatNotice.TravelSaveFailed;
        }
    }

    public CombatNotice SpendPetal(Guid player)
    {
        lock (gate)
        {
            var profile = Profile(player);
            if (!profile.KnowsMend)
                return CombatNotice.MendLocked;
            if (profile.Petals == 0)
                return CombatNotice.NeedPetal;
            return ReplaceProfile(profile with { Petals = (byte)(profile.Petals - 1) })
                ? CombatNotice.MendHealed : CombatNotice.TravelSaveFailed;
        }
    }

    private CombatNotice BuyFirstShelter(TravelProfile profile)
    {
        if (profile.BoughtFirstShelter)
            return CombatNotice.FirstShelterAlreadyBought;
        if (profile.CarriedGold < BuilderMarket.FirstShelterGold)
            return CombatNotice.NeedCarriedGold;
        var pack = profile.Survival ?? EmptyPack;
        if (pack.TimberBlocks > MaterialLimit - BuilderMarket.FirstShelterPlanks || pack.Doors >= MaterialLimit)
            return CombatNotice.VendorNoSpace;
        return ReplaceProfile(profile with
        {
            BoughtFirstShelter = true,
            CarriedGold = profile.CarriedGold - BuilderMarket.FirstShelterGold,
            Survival = pack with
            {
                TimberBlocks = (byte)(pack.TimberBlocks + BuilderMarket.FirstShelterPlanks),
                Doors = (byte)(pack.Doors + 1)
            }
        }) ? CombatNotice.FirstShelterBought : CombatNotice.TravelSaveFailed;
    }
}
