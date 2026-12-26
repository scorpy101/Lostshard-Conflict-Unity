using System.Buffers.Binary;

namespace Lostshard.Protocol;

public enum EquipmentLook : byte
{
    Empty, WoodenSword, StoneSword, WoodenAxe, StoneAxe, WoodenPick, StonePick, CopperPick,
    Stick, Planks, StoneBlock, Terracotta, Berries, Door, Chest, Campfire, Bow, FishingRod, GlassBlock, BuildingPlan
}

public readonly record struct PlayerPose(Guid Id, float X, float Y, float Z, float Yaw, byte Flags,
    int Outfit, float Pitch = 0, byte Equipment = 0, int Dyes = 0, EquipmentLook Gear = EquipmentLook.Empty,
    Alignment Alignment = Alignment.Lawful, byte ImpactSequence = 0, bool Down = false)
{
    public const byte Walking = 1;
    public const byte Sprinting = 2;
    public const byte Airborne = 4;
    public const byte Crouching = 8;
    public const byte Swimming = 16;
    public const byte WearingArmor = 32;
    public const byte Radiant = 64;
    public const byte Screeching = 128;
    public bool HasLight => (Flags & Radiant) != 0;
    public bool Armored => (Flags & WearingArmor) != 0;
    public const double AvatarScale = 0.70, CrouchingAvatarScale = 0.55;
    public const float StandingEyeHeight = 1.38f;
    public const float CrouchingEyeHeight = 0.96f;
    public float EyeHeight => (Flags & Crouching) != 0 ? CrouchingEyeHeight : StandingEyeHeight;

    public EquipmentLook Held => Gear != EquipmentLook.Empty ? Gear : (EquipmentLook)(Equipment & 15);
    public int Strike => Equipment >> 4;

    public bool IsValid => Id != Guid.Empty &&
        float.IsFinite(X) && Math.Abs(X) <= 144 &&
        float.IsFinite(Y) && Y is >= -9.15f and <= 30 &&
        float.IsFinite(Z) && Math.Abs(Z) <= 144 &&
        float.IsFinite(Yaw) && Math.Abs(Yaw) <= 4 &&
        float.IsFinite(Pitch) && Math.Abs(Pitch) <= 1.4f &&
        Gear is EquipmentLook.Empty or EquipmentLook.Bow or EquipmentLook.FishingRod or EquipmentLook.GlassBlock or EquipmentLook.BuildingPlan &&
        Outfit is >= 0 and < 25_312_500 && Dyes is >= 0 and < (1 << 21);
}

public enum CombatIntent : byte { None, ToggleSparring, Sword, Firebolt, Dodge, Atone, Mark1, Mark2, Mark3, Recall1, Recall2, Recall3, Cleanse, VendorList, VendorWithdraw, VendorPrice5, VendorPrice10, VendorPrice20,
    VendorBuy5, VendorBuy10, VendorBuy20, ShopBuy,
    Harvest, CraftStoneAxe, CraftStonePick, CraftCopperPick, CraftTimberBlocks, CraftStoneBlocks,
    CraftTerracotta, EatBerries, DepositGold, WithdrawGold, RecoverGold, LootCreature, LearnMend, Mend,
    ClanFound, ClanInvite, ClanAccept, ClanDecline, ClanLeave, ClanMakeHeadquarters, HillClaim, Teleport, LowerSwordsmanship, LowerMagery, ChopTree, LootTree, CraftSticks, CraftWoodenAxe, CraftWoodenPick, CraftWoodenSword,
    CraftStoneSword, Punch, LowerBrawling, CraftDoor, ToolStrike, Operator, UseChaosStair, CraftBrigandine, ToggleArmor, LearnLight, Light, CraftChest, CraftCampfire, CookMeat, EatCookedMeat, LearnScreech, Screech, CallGuards, BuyRuneDust, BuyEmber, BuyCoal, BuyPetal, BuyFeather, BuyTownSword, BuyTownArmor, BuyStew, EatStew, RegisterName,
    CraftBow, CraftArrows, ShootBow, LowerArchery, CraftFishingRod, Fish, CookFish, EatFish, TameAnimal, ReleaseCompanion, DropItem,
    VendorListGoods, VendorWithdrawGoods, VendorBuyGoods, Track, Salvage,
    Gate1, Gate2, Gate3, LearnGate, UseGate, AcceptBriarbackContract, TurnInBriarbackContract, BuyBuilderBundle,
    BuyStoneBundle, BuyGlassBundle, RecoverRuinRelic, BuyFirstShelter, UsePublicCrossing, MoonJump }
public enum CombatNotice : byte { None, Ready, Left, SwordHit, Cast, SpellHit, Hit, Interrupted, Down, NoResources, Dodge, Guarded, Atoned, ShrineRequired, AtonementWait, Marked, MarkMissing, MarkBlocked, RecallCasting,
    Recalled, RecallInterrupted, RecallCooldown, NeedRuneDust, NeedMana, Cleansed,
    CleanseRequiresOwner, CleanseNoMarks, CleanseNeedGold, TravelSaveFailed, VendorStocked, VendorStockReturned, VendorPriceSet, VendorBought,
    VendorRequiresOwner, VendorNoOffer, VendorPriceChanged, VendorNeedGold, VendorNoSpace, Gathered, HarvestMissing, HarvestDepleted,
    HarvestNeedAxe, HarvestNeedPick, HarvestNeedCopperPick, CraftMissing, CraftAlreadyOwned,
    CraftNeedWorkbench, Crafted, PackFull, AteBerries, FoodNotNeeded, Deposited, Withdrew, BankRequired, GoldUnavailable, PurseRecovered, PurseMissing, LootedCreature, CreatureLootMissing,
    CreatureHit, CreatureDefeated, CreatureAttack, MendLearned, MendLocked, MendCast, MendHealed, NeedPetal, ClanFormed, ClanNameInvalid, ClanNameTaken, ClanAlreadyMember,
    ClanLeaderOnly, ClanInviteSent, ClanNoGuest, ClanNoInvite, ClanJoined, ClanLeft, ClanFull,
    ClanNeedsPlot, ClanHeadquartersSet, HillStandOnPoint, HillNeedsClan, HillOccupied,
    HillClaimStarted, HillClaimBroken, HillClaimScored, HillWon, Rallied, RallyLost, Teleported, NoFeather, NoTeleportPath, SkillLowered, SkillAtZero, TreeChopped, TreeTopFell, TreeFelled, TimberCollected, LootAlreadyOwned, HarvestNeedStonePick, FistHit, ToolHit, MiningChipped, ChaosHallEntered, ChaosHallLeft, ChaosStairRequired, ArmorEquipped, ArmorRemoved, LightLearned, LightLocked, LightCast, NeedCoal, LightCooldown, FireDoused, CampfireRequired, MeatCooked, MeatEaten, ScreechLearned, ScreechLocked, ScreechCast, ScreechCooldown, ScreechNeedsReagents, GuardCalled, GuardNeedsOrder, GuardNeedsLawful, GuardNoEnemy, TownPurchase, AteStew, NameRegistered, NameRejected,
    ArrowHit, ArrowFired, NeedArrows, FishingNeedsWater, FishingCast, FishCaught, FishMissed, FishCooked, FishEaten,
    CreatureTamed, TameNeedsBerries, TameNeedsAnimal, CompanionReleased, AlreadyHasCompanion,
    ItemDropped, NothingToDrop, DropNeedsGround, TooManyDrops, VendorGoodsListed, VendorGoodsBought,
    VendorGoodsMissing, VendorShelvesFull, BleedStarted, Bleeding, FistStun, Stunned, ArrowPierced, ArrowPushed,
    GateLearned, GateLocked, GateNeedsMagery, GateNeedsReagents, GateCasting, GateOpened,
    GateCooldown, GateBlocked, GateTraversed, GateMissing, ContractAccepted, ContractReady, ContractPaid,
    ContractAlreadyActive, ContractNeedsLoot, BuilderBundleBought, NeedCarriedGold,
    RuinRelicRecovered, RuinRelicUnreachable, RuinRelicGuarded, RuinRelicAlreadyRecovered,
    FirstShelterBought, FirstShelterAlreadyBought, PublicCrossingUsed, PublicCrossingMissing, PublicCrossingBlocked,
    MoonJumpCast, MoonJumpNeedsMagery, MoonJumpNeedsReagents, MoonJumpCooldown }
public readonly record struct CombatStatus(byte Health, byte Mana, byte Stamina, byte Embers,
    bool Sparring, CombatNotice Notice, byte Swordsmanship, byte Magery, Alignment Alignment, byte Murders, RespawnSite Respawn, TravelStatus Travel, MarketStatus Market, SurvivalStatus Survival, BankStatus Bank, HuntStatus Hunt, ClanStatus Clan, HillStatus Hill, byte Brawling = 0, bool IsOperator = false, bool Creative = false, string OperatorReply = "", bool HasLight = false, bool HasScreech = false, TradeSkills TradeSkills = default,
    OutdoorStatus Outdoors = default, string SkillReply = "", bool HasMoonJump = false,
    byte ImpactSequence = 0, bool DamageKnockback = false);
public readonly record struct TravelPoint(float X, float Y, float Z)
{
    public bool IsValid => float.IsFinite(X) && float.IsFinite(Y) && float.IsFinite(Z) &&
        Math.Abs(X) < 143.5f && Math.Abs(Z) < 143.5f && Y is >= -9 and <= 29;
}
public readonly record struct TravelStatus(byte Marks, byte RuneDust, int BankGold, TravelPoint? Relocation,
    TravelPoint? Gate = null);
public enum MarketKind : byte { None, Hub, OwnPlot, PlayerPlot }
public readonly record struct MarketStatus(MarketKind Kind, byte Stock, byte Price, float X, float Z,
    VendorShelf Shelf = default, bool FirstShelterAvailable = false)
{
    public const byte HubPrice = 8;
}
[Flags]
public enum LootKind : byte
{
    None = 0, Materials = 4, Equipment = 8, Food = 16, Reagents = 32, Scrolls = 64
}

public readonly record struct BankStatus(bool AtBank, int CarriedGold, int NearbyGold, TravelPoint? Purse,
    bool NearbySupplies = false, LootKind NearbyLoot = LootKind.None);
public readonly record struct LootPileState(Guid Id, TravelPoint Position, int Gold, LootKind Kinds);
public sealed record PresenceUpdate(PlayerPose[] Players, CombatStatus Combat, CreaturePose[] Creatures, TreeState[] Trees,
    LootPileState[] LootPiles, byte SkyPhase = Daylight.Noon, ushort[]? ExhaustedRocks = null);

public static class PresenceWire
{
    public const byte Command = 3;
    public const byte StreamCommand = 13;
    public const int MaxPlayers = 16;
    public const int MaxLootPiles = 16;
    private const int PoseBytes = 48;
    private const int ShelfOffset = 234;
    private const int GateOffset = ShelfOffset + VendorShelf.WireSize;
    private const int GlassOffset = GateOffset + 14;
    private const int RelicsOffset = GlassOffset + 1;
    private const int LootCountOffset = RelicsOffset + 1;
    private const int RockCountOffset = LootCountOffset + 1;
    private const int HeaderBytes = RockCountOffset + 2;
    private const int CommandBytes = 128;
    private const int TreeBytes = 3;
    private const int CreatureBytes = 20;
    private const int LootPileBytes = 33;

    public static async Task<PresenceUpdate> ExchangeAsync(PlayerPose pose, CombatIntent intent = CombatIntent.None, string text = "", ServerTarget? server = null)
    {
        using var timeout = new CancellationTokenSource(Handshake.Timeout);
        var token = timeout.Token;
        using var connection = await OpenAsync(server, Command, token);
        return await ExchangeFrameAsync(connection.Stream, pose, intent, text, token);
    }

    public static async Task<PresenceChannel> OpenChannelAsync(ServerTarget? server = null, CancellationToken token = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(Handshake.Timeout);
        return new PresenceChannel(await OpenAsync(server, StreamCommand, timeout.Token));
    }

    private static async Task<GameConnection> OpenAsync(ServerTarget? server, byte mode, CancellationToken token)
    {
        var connection = await GameConnection.ConnectAsync(server, token);
        try
        {
            var stream = connection.Stream;
            await stream.WriteAsync(new byte[] { Handshake.Version }, token);
            var reply = new byte[1];
            await stream.ReadExactlyAsync(reply, token);
            if (reply[0] != Handshake.Accepted)
                throw new IOException("Incompatible server protocol.");
            await stream.WriteAsync(new byte[] { mode }, token);
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    internal static async Task<PresenceUpdate> ExchangeFrameAsync(Stream stream, PlayerPose pose,
        CombatIntent intent, string text, CancellationToken token)
    {
        var header = new byte[HeaderBytes];
        var request = new byte[PoseBytes + 1 + CommandBytes];
        request[0] = (byte)intent;
        WritePose(request.AsSpan(1), pose);
        ClanRules.WriteName(request.AsSpan(PoseBytes + 1), text);
        await stream.WriteAsync(request, token);
        await stream.ReadExactlyAsync(header, token);
        if (header[0] >= MaxPlayers)
            throw new IOException("Invalid or full player roster.");
        var creatureCount = header[82];
        if (creatureCount > HuntRules.MaxCreatures)
            throw new IOException("Invalid creature roster length.");
        var treeCount = BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(196));
        if (treeCount > ForestRules.TreeCapacity)
            throw new IOException("Invalid tree state count.");
        var lootCount = header[LootCountOffset];
        if (lootCount > MaxLootPiles)
            throw new IOException("Invalid loot pile count.");
        var rockCount=BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(RockCountOffset));
        if(rockCount>RockField.Capacity)throw new IOException("Invalid rock state count.");
        var replySize = header[199] >> 7;
        var payload = new byte[header[0] * PoseBytes + creatureCount * CreatureBytes + treeCount * TreeBytes +
            lootCount * LootPileBytes + rockCount*2 + (replySize != 0 ? CommandBytes + 1 : 0)];
        await stream.ReadExactlyAsync(payload, token);
        var players = new PlayerPose[header[0]];
        for (var i = 0; i < players.Length; i++)
            players[i] = ReadPose(payload.AsSpan(i * PoseBytes, PoseBytes));
        var status = new CombatStatus(header[1], header[2], header[3], header[4],
            header[5] != 0, (CombatNotice)header[6], header[7], header[8], (Alignment)header[9], header[10], (RespawnSite)header[11],
            new TravelStatus(header[12], header[13], BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(14)),
                header[18] == 0 ? null : new TravelPoint(BinaryPrimitives.ReadSingleLittleEndian(header.AsSpan(19)),
                    BinaryPrimitives.ReadSingleLittleEndian(header.AsSpan(23)),
                    BinaryPrimitives.ReadSingleLittleEndian(header.AsSpan(27))),
                header[GateOffset + 1] == 0 ? null : new TravelPoint(
                    BinaryPrimitives.ReadSingleLittleEndian(header.AsSpan(GateOffset + 2)),
                    BinaryPrimitives.ReadSingleLittleEndian(header.AsSpan(GateOffset + 6)),
                    BinaryPrimitives.ReadSingleLittleEndian(header.AsSpan(GateOffset + 10)))),
            new MarketStatus((MarketKind)(header[31] & 127), header[32], header[33],
                BinaryPrimitives.ReadSingleLittleEndian(header.AsSpan(34)),
                BinaryPrimitives.ReadSingleLittleEndian(header.AsSpan(38)), VendorShelf.Read(header.AsSpan(ShelfOffset)),
                (header[31] & 128) != 0),
            new SurvivalStatus(header[42], header[43], header[44], header[45], header[46], header[47],
                header[48], header[49], header[50], header[51], (ToolsOwned)(header[52] | header[216] << 8), header[53],
                header[54], (header[55] & 1) != 0, BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(56)),
                (byte)(header[199] & 127), (ArmorState)((header[55] >> 1) & 3), header[200], header[203], header[204], header[205], header[206], header[207] != 0, header[209],
                header[217], header[218], header[219], header[GlassOffset]),
            new BankStatus((header[60] & 1) != 0, BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(61)),
                BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(65)),
                header[69] == 0 ? null : new TravelPoint(BinaryPrimitives.ReadSingleLittleEndian(header.AsSpan(70)),
                    BinaryPrimitives.ReadSingleLittleEndian(header.AsSpan(74)),
                    BinaryPrimitives.ReadSingleLittleEndian(header.AsSpan(78))), (header[60] & 2) != 0,
                (LootKind)(header[60] & 0x7C)),
            new HuntStatus(header[83], header[84], header[85] != 0, header[86] != 0, header[120], header[201],
                (header[202] & 1) != 0, header[208], (header[202] & 4) != 0, header[GateOffset], (header[202] & 16) != 0,
                (HuntContractStage)((header[202] >> 5) & 3), (byte)(header[RelicsOffset] & 15),
                (byte)(header[RelicsOffset] >> 4)),
            new ClanStatus((ClanRole)header[87], ClanRules.ReadName(header.AsSpan(88, 16)),
                ClanRules.ReadName(header.AsSpan(104, 16)), new Guid(header.AsSpan(180, 16)), header[121],
                BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(122))),
            new HillStatus(ClanRules.ReadName(header.AsSpan(126, 16)), ClanRules.ReadName(header.AsSpan(142, 16)),
                ClanRules.ReadName(header.AsSpan(158, 16)), header[174],
                BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(175)), (header[179] & 1) != 0,
                (header[179] & 2) != 0), header[198], HasLight: (header[202] & 2) != 0, HasScreech: (header[202] & 8) != 0,
            TradeSkills: new TradeSkills(header[211], header[212], header[214], header[215]),
            Outdoors: new OutdoorStatus(header[213], (FishingPhase)header[220], header[220] == 0 ? null :
                new TravelPoint(BinaryPrimitives.ReadSingleLittleEndian(header.AsSpan(222)),
                    BinaryPrimitives.ReadSingleLittleEndian(header.AsSpan(226)),
                    BinaryPrimitives.ReadSingleLittleEndian(header.AsSpan(230))),
                header[221] == 0 ? null : (CreatureKind)(header[221] - 1)),
            HasMoonJump: (header[202] & 128) != 0,
            ImpactSequence: (byte)((header[179] >> 2) & 31), DamageKnockback: (header[179] & 128) != 0);
        var creatures = new CreaturePose[creatureCount];
        var creatureStart = players.Length * PoseBytes;
        for (var i = 0; i < creatures.Length; i++)
            creatures[i] = ReadCreature(payload.AsSpan(creatureStart + i * CreatureBytes, CreatureBytes));
        var trees = new TreeState[treeCount];
        var treeStart = creatureStart + creatures.Length * CreatureBytes;
        for (var i = 0; i < trees.Length; i++)
        {
            var offset = treeStart + i * TreeBytes;
            trees[i] = TreeState.Decode(BinaryPrimitives.ReadUInt16LittleEndian(payload.AsSpan(offset)), payload[offset + 2]);
        }
        var lootStart = treeStart + trees.Length * TreeBytes;
        var lootPiles = new LootPileState[lootCount];
        for (var i = 0; i < lootPiles.Length; i++)
            lootPiles[i] = ReadLootPile(payload.AsSpan(lootStart + i * LootPileBytes, LootPileBytes));
        var rockStart=lootStart+lootPiles.Length*LootPileBytes;
        var rocks=new ushort[rockCount];
        for(int i=0;i<rocks.Length;i++)rocks[i]=BinaryPrimitives.ReadUInt16LittleEndian(payload.AsSpan(rockStart+i*2));
        if (replySize != 0)
        {
            var opStart = rockStart+rocks.Length*2;
            var reply = ClanRules.ReadName(payload.AsSpan(opStart + 1));
            status = (payload[opStart] & 4) != 0
                ? status with { IsOperator = (payload[opStart] & 1) != 0, Creative = (payload[opStart] & 2) != 0, SkillReply = reply }
                : status with { IsOperator = (payload[opStart] & 1) != 0, Creative = (payload[opStart] & 2) != 0, OperatorReply = reply };
        }
        return new PresenceUpdate(players, status, creatures, trees, lootPiles, header[210],rocks);
    }

    public static async Task<bool> ServeAsync(Stream stream, Func<PlayerPose, CombatIntent, string, PresenceUpdate?> resolve,
        CancellationToken token)
    {
        var request = new byte[PoseBytes + 1 + CommandBytes];
        if (await stream.ReadAsync(request.AsMemory(0, 1), token) == 0)
            return false;
        await stream.ReadExactlyAsync(request.AsMemory(1), token);
        var update = resolve(ReadPose(request.AsSpan(1)), (CombatIntent)request[0],
            ClanRules.ReadName(request.AsSpan(PoseBytes + 1)));
        if (update is null)
        {
            var invalid = new byte[HeaderBytes];
            invalid[0] = 255;
            await stream.WriteAsync(invalid, token);
            return false;
        }

        var players = update.Players;
        var status = update.Combat;
        var creatures = update.Creatures;
        var creatureStart = HeaderBytes + players.Length * PoseBytes;
        var treeStart = creatureStart + creatures.Length * CreatureBytes;
        var lootStart = treeStart + update.Trees.Length * TreeBytes;
        var rocks=update.ExhaustedRocks??[];
        var rockStart=lootStart+update.LootPiles.Length*LootPileBytes;
        var opStart = rockStart+rocks.Length*2;
        var skillReply = status.OperatorReply.Length == 0 && status.SkillReply.Length != 0;
        var hasOperatorState = status.IsOperator || status.Creative || status.OperatorReply.Length != 0 || skillReply;
        var response = new byte[opStart + (hasOperatorState ? CommandBytes + 1 : 0)];
        BinaryPrimitives.WriteUInt16LittleEndian(response.AsSpan(RockCountOffset),(ushort)rocks.Length);
        for(int i=0;i<rocks.Length;i++)BinaryPrimitives.WriteUInt16LittleEndian(response.AsSpan(rockStart+i*2),rocks[i]);
        response[LootCountOffset] = (byte)update.LootPiles.Length;
        response[0] = (byte)players.Length;
        response[1] = status.Health;
        response[2] = status.Mana;
        response[3] = status.Stamina;
        response[4] = status.Embers;
        response[5] = status.Sparring ? (byte)1 : (byte)0;
        response[6] = (byte)status.Notice;
        response[7] = status.Swordsmanship;
        response[8] = status.Magery;
        response[9] = (byte)status.Alignment;
        response[10] = status.Murders;
        response[11] = (byte)status.Respawn;
        response[12] = status.Travel.Marks;
        response[13] = status.Travel.RuneDust;
        BinaryPrimitives.WriteInt32LittleEndian(response.AsSpan(14), status.Travel.BankGold);
        if (status.Travel.Relocation is { } point)
        {
            response[18] = 1;
            BinaryPrimitives.WriteSingleLittleEndian(response.AsSpan(19), point.X);
            BinaryPrimitives.WriteSingleLittleEndian(response.AsSpan(23), point.Y);
            BinaryPrimitives.WriteSingleLittleEndian(response.AsSpan(27), point.Z);
        }
        response[31] = (byte)((byte)status.Market.Kind | (status.Market.FirstShelterAvailable ? 128 : 0));
        response[32] = status.Market.Stock;
        response[33] = status.Market.Price;
        BinaryPrimitives.WriteSingleLittleEndian(response.AsSpan(34), status.Market.X);
        BinaryPrimitives.WriteSingleLittleEndian(response.AsSpan(38), status.Market.Z);
        status.Market.Shelf.Write(response.AsSpan(ShelfOffset));
        response[GateOffset] = status.Hunt.GateScrolls;
        if (status.Travel.Gate is { } gate)
        {
            response[GateOffset + 1] = 1;
            BinaryPrimitives.WriteSingleLittleEndian(response.AsSpan(GateOffset + 2), gate.X);
            BinaryPrimitives.WriteSingleLittleEndian(response.AsSpan(GateOffset + 6), gate.Y);
            BinaryPrimitives.WriteSingleLittleEndian(response.AsSpan(GateOffset + 10), gate.Z);
        }
        var survival = status.Survival;
        response[42] = survival.Branches;
        response[43] = survival.Stone;
        response[44] = survival.Timber;
        response[45] = survival.Copper;
        response[46] = survival.Iron;
        response[47] = survival.Clay;
        response[48] = survival.Berries;
        response[49] = survival.TimberBlocks;
        response[50] = survival.StoneBlocks;
        response[51] = survival.TerracottaBlocks;
        response[GlassOffset] = survival.GlassBlocks;
        response[RelicsOffset] = (byte)((status.Hunt.RecoveredRelics & 15) | status.Hunt.ClearedRuins << 4);
        response[52] = (byte)survival.Tools;
        response[53] = survival.Mining;
        response[54] = survival.Woodcutting;
        response[200] = survival.Coal;
        response[203] = survival.Chests;
        response[204] = survival.Campfires;
        response[205] = survival.RawMeat;
        response[206] = survival.CookedMeat;
        response[207] = survival.NearCampfire ? (byte)1 : (byte)0;
        response[201] = status.Hunt.LightScrolls;
        response[202] = (byte)((status.Hunt.KnowsLight ? 1 : 0) | (status.HasLight ? 2 : 0) |
            (status.Hunt.KnowsScreech ? 4 : 0) | (status.HasScreech ? 8 : 0) | (status.Hunt.KnowsGate ? 16 : 0) |
            (int)status.Hunt.Contract << 5 | (status.HasMoonJump ? 128 : 0));
        response[208] = status.Hunt.ScreechScrolls;
        response[209] = survival.Stew;
        response[55] = (byte)((survival.NearWorkbench ? 1 : 0) | (byte)survival.Armor << 1);
        BinaryPrimitives.WriteUInt32LittleEndian(response.AsSpan(56), survival.Exhausted);
        response[60] = (byte)((status.Bank.AtBank ? 1 : 0) | (status.Bank.NearbySupplies ? 2 : 0) | (byte)status.Bank.NearbyLoot);
        BinaryPrimitives.WriteInt32LittleEndian(response.AsSpan(61), status.Bank.CarriedGold);
        BinaryPrimitives.WriteInt32LittleEndian(response.AsSpan(65), status.Bank.NearbyGold);
        if (status.Bank.Purse is { } purse)
        {
            response[69] = 1;
            BinaryPrimitives.WriteSingleLittleEndian(response.AsSpan(70), purse.X);
            BinaryPrimitives.WriteSingleLittleEndian(response.AsSpan(74), purse.Y);
            BinaryPrimitives.WriteSingleLittleEndian(response.AsSpan(78), purse.Z);
        }
        for (var i = 0; i < players.Length; i++)
            WritePose(response.AsSpan(HeaderBytes + i * PoseBytes), players[i]);
        response[82] = (byte)creatures.Length;
        response[83] = status.Hunt.MendScrolls;
        response[84] = status.Hunt.Petals;
        response[85] = status.Hunt.KnowsMend ? (byte)1 : (byte)0;
        response[86] = status.Hunt.LootInReach ? (byte)1 : (byte)0;
        response[120] = status.Hunt.Feathers;
        response[87] = (byte)status.Clan.Role;
        ClanRules.WriteName(response.AsSpan(88, 16), status.Clan.Name);
        ClanRules.WriteName(response.AsSpan(104, 16), status.Clan.Invite);
        status.Clan.HeadquartersOwner.TryWriteBytes(response.AsSpan(180, 16));
        response[121] = status.Clan.Members;
        BinaryPrimitives.WriteInt32LittleEndian(response.AsSpan(122), status.Clan.BonusSeconds);
        ClanRules.WriteName(response.AsSpan(126, 16), status.Hill.ActiveClan);
        ClanRules.WriteName(response.AsSpan(142, 16), status.Hill.StreakClan);
        ClanRules.WriteName(response.AsSpan(158, 16), status.Hill.Winner);
        response[174] = status.Hill.Streak;
        BinaryPrimitives.WriteInt32LittleEndian(response.AsSpan(175), status.Hill.ClaimSeconds);
        // Retain the existing hill flags; unused bits carry the owner's hit event and push type.
        response[179] = (byte)((status.Hill.OnHill ? 1 : 0) | (status.Hill.IsClaimant ? 2 : 0) |
            ((status.ImpactSequence & 31) << 2) | (status.DamageKnockback ? 128 : 0));
        for (var i = 0; i < creatures.Length; i++)
            WriteCreature(response.AsSpan(creatureStart + i * CreatureBytes, CreatureBytes), creatures[i]);
        BinaryPrimitives.WriteUInt16LittleEndian(response.AsSpan(196), (ushort)update.Trees.Length);
        response[210] = update.SkyPhase;
        response[211] = status.TradeSkills.Blacksmithy;
        response[212] = status.TradeSkills.Survivalism;
        response[213] = status.Outdoors.Archery;
        response[214] = status.TradeSkills.Fishing;
        response[215] = status.TradeSkills.Taming;
        response[216] = (byte)((ushort)survival.Tools >> 8);
        response[217] = survival.Arrows;
        response[218] = survival.RawFish;
        response[219] = survival.CookedFish;
        response[220] = (byte)status.Outdoors.Fishing;
        response[221] = status.Outdoors.Companion is { } companion ? (byte)((byte)companion + 1) : (byte)0;
        if (status.Outdoors.Float is { } bobber)
        {
            BinaryPrimitives.WriteSingleLittleEndian(response.AsSpan(222), bobber.X);
            BinaryPrimitives.WriteSingleLittleEndian(response.AsSpan(226), bobber.Y);
            BinaryPrimitives.WriteSingleLittleEndian(response.AsSpan(230), bobber.Z);
        }
        response[198] = status.Brawling;
        response[199] = (byte)(survival.Doors | (hasOperatorState ? 128 : 0));
        if (hasOperatorState)
        {
            response[opStart] = (byte)((status.IsOperator ? 1 : 0) | (status.Creative ? 2 : 0) | (skillReply ? 4 : 0));
            ClanRules.WriteName(response.AsSpan(opStart + 1), skillReply ? status.SkillReply : status.OperatorReply);
        }
        for (var i = 0; i < update.Trees.Length; i++)
        {
            var tree = update.Trees[i];
            var offset = treeStart + i * TreeBytes;
            BinaryPrimitives.WriteUInt16LittleEndian(response.AsSpan(offset), tree.Id);
            response[offset + 2] = tree.Encode();
        }
        for (var i = 0; i < update.LootPiles.Length; i++)
            WriteLootPile(response.AsSpan(lootStart + i * LootPileBytes, LootPileBytes), update.LootPiles[i]);
        await stream.WriteAsync(response, token);
        return true;
    }

    private static LootPileState ReadLootPile(ReadOnlySpan<byte> data) => new(
        new Guid(data[..16]), new TravelPoint(BinaryPrimitives.ReadSingleLittleEndian(data[16..]),
            BinaryPrimitives.ReadSingleLittleEndian(data[20..]), BinaryPrimitives.ReadSingleLittleEndian(data[24..])),
        BinaryPrimitives.ReadInt32LittleEndian(data[28..]), (LootKind)data[32]);

    private static void WriteLootPile(Span<byte> data, LootPileState pile)
    {
        pile.Id.TryWriteBytes(data);
        BinaryPrimitives.WriteSingleLittleEndian(data[16..], pile.Position.X);
        BinaryPrimitives.WriteSingleLittleEndian(data[20..], pile.Position.Y);
        BinaryPrimitives.WriteSingleLittleEndian(data[24..], pile.Position.Z);
        BinaryPrimitives.WriteInt32LittleEndian(data[28..], pile.Gold);
        data[32] = (byte)pile.Kinds;
    }

    private static CreaturePose ReadCreature(ReadOnlySpan<byte> data) => new(
        data[0], (CreatureKind)data[1], (CreatureMode)data[2], data[3],
        BinaryPrimitives.ReadSingleLittleEndian(data[4..]), BinaryPrimitives.ReadSingleLittleEndian(data[8..]),
        BinaryPrimitives.ReadSingleLittleEndian(data[12..]), BinaryPrimitives.ReadSingleLittleEndian(data[16..]));

    private static void WriteCreature(Span<byte> data, CreaturePose creature)
    {
        data[0] = creature.Id;
        data[1] = (byte)creature.Kind;
        data[2] = (byte)creature.Mode;
        data[3] = creature.Health;
        BinaryPrimitives.WriteSingleLittleEndian(data[4..], creature.X);
        BinaryPrimitives.WriteSingleLittleEndian(data[8..], creature.Y);
        BinaryPrimitives.WriteSingleLittleEndian(data[12..], creature.Z);
        BinaryPrimitives.WriteSingleLittleEndian(data[16..], creature.Yaw);
    }

    private static PlayerPose ReadPose(ReadOnlySpan<byte> data) => new(
        new Guid(data[..16]),
        BinaryPrimitives.ReadSingleLittleEndian(data[16..]),
        BinaryPrimitives.ReadSingleLittleEndian(data[20..]),
        BinaryPrimitives.ReadSingleLittleEndian(data[24..]),
        BinaryPrimitives.ReadSingleLittleEndian(data[28..]),
        data[32],
        BinaryPrimitives.ReadInt32LittleEndian(data[33..]),
        BinaryPrimitives.ReadSingleLittleEndian(data[37..]), data[41], BinaryPrimitives.ReadInt32LittleEndian(data[42..]), (EquipmentLook)data[46],
        (Alignment)(data[47] & 3), (byte)((data[47] >> 2) & 31), (data[47] & 128) != 0);

    private static void WritePose(Span<byte> data, PlayerPose pose)
    {
        pose.Id.TryWriteBytes(data);
        BinaryPrimitives.WriteSingleLittleEndian(data[16..], pose.X);
        BinaryPrimitives.WriteSingleLittleEndian(data[20..], pose.Y);
        BinaryPrimitives.WriteSingleLittleEndian(data[24..], pose.Z);
        BinaryPrimitives.WriteSingleLittleEndian(data[28..], pose.Yaw);
        data[32] = pose.Flags;
        BinaryPrimitives.WriteInt32LittleEndian(data[33..], pose.Outfit);
        BinaryPrimitives.WriteSingleLittleEndian(data[37..], pose.Pitch);
        data[41] = pose.Equipment;
        BinaryPrimitives.WriteInt32LittleEndian(data[42..], pose.Dyes);
        data[46] = (byte)pose.Gear;
        data[47] = (byte)(((byte)pose.Alignment & 3) | ((pose.ImpactSequence & 31) << 2) | (pose.Down ? 128 : 0));
    }
}
