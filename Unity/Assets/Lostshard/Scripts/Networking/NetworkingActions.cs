// Wire values from protocol. Keep their order in sync with that source.
namespace Lostshard.UnityGame
{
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

    public enum EquipmentLook : byte
    {
    Empty, WoodenSword, StoneSword, WoodenAxe, StoneAxe, WoodenPick, StonePick, CopperPick,
    Stick, Planks, StoneBlock, Terracotta, Berries, Door, Chest, Campfire, Bow, FishingRod, GlassBlock, BuildingPlan
    }

    public enum Alignment : byte { Lawful, Criminal, Outlaw }

    public enum RespawnSite : byte { None, Blue, Outlaw }
}
