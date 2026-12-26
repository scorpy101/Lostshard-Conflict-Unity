using System.Numerics;
using Lostshard.Protocol;

internal sealed partial class PresenceRoster(ConstructionStore construction, Func<long>? time = null,
    int hillSeconds = ClanRules.ClaimSeconds, HashSet<Guid>? operators = null, Guid? soloOperator = null,
    Func<double>? perkRoll = null)
{
    private const long CriminalDuration = 300_000;
    private const long AtonementDelay = 45_000;
    private const byte OutlawThreshold = MurderRules.RedThreshold;
    private readonly Dictionary<Guid, long> offlineCrimeEnds = [];
    private long nextLawSweep;
    private readonly Lock gate = new();
    private readonly Dictionary<Guid, Fighter> players = [];

    public PresenceUpdate? Exchange(PlayerPose pose, CombatIntent intent, string text = "")
    {
        if (!pose.IsValid)
            return null;

        lock (gate)
        {
            var now = time?.Invoke() ?? Environment.TickCount64;
            gates.RemoveAll(gate => now >= gate.ClosesAt);
            foreach (var id in players.Where(item => now - item.Value.Received > 2500)
                         .Select(item => item.Key).ToArray())
            {
                var departed = players[id];
                if (departed.CrimeEndsAt != 0 && departed.Murders < OutlawThreshold)
                    offlineCrimeEnds[departed.PublicId] = departed.CrimeEndsAt;
                players.Remove(id);
            }
            ExpireOfflineCrimes(now);

            if (!players.TryGetValue(pose.Id, out var fighter))
            {
                if (players.Count >= PresenceWire.MaxPlayers)
                    return null;
                fighter = new Fighter(pose, now);
                fighter.Skills = construction.ReadCombatSkills(fighter.PublicId);
                fighter.Companion = construction.Companion(fighter.PublicId);
                fighter.CompanionPosition = Position(pose);
                fighter.CompanionId = (byte)Enumerable.Range(240, PresenceWire.MaxPlayers)
                    .First(id => !players.Values.Any(other => other.CompanionId == id));
                fighter.RegisteredName = construction.CharacterName(fighter.PublicId);
                if (fighter.RegisteredName is { } name)
                    fighter.Alias = name;
                RestoreLaw(fighter, now);
                if (GetAlignment(fighter, now) != Alignment.Lawful &&
                    ChaosHall.Near(Location(pose), WorldSites.BlueSpawn, 3))
                {
                    var destination = ChaosCavern.Spawn;
                    fighter.Relocation = destination;
                    fighter.Pose = pose with { X = destination.X, Y = destination.Y, Z = destination.Z };
                }
                players.Add(pose.Id, fighter);
            }

            UpdateFighter(fighter, pose, now);
            TickBleed(fighter, now);
            RefreshCriminalFlag(fighter, now);
            if (!InPracticeField(fighter.Pose) && fighter.Sparring)
                LeaveSparring(fighter);
            TickWildlife(now);
            CheckGuard(fighter, now);
            TickHill(now);
            if (intent == CombatIntent.None && fighter.RegisteredName is null && ClanRules.ValidName(text))
                fighter.Alias = text;
            if (intent == CombatIntent.RegisterName)
            {
                fighter.Notice = construction.RegisterCharacterName(fighter.PublicId, text);
                if (fighter.Notice == CombatNotice.NameRegistered)
                    fighter.Alias = fighter.RegisteredName = text;
            }
            else if (intent == CombatIntent.Operator)
                fighter.OperatorReply = ExecuteOperator(fighter, text, now);
            else if (intent == CombatIntent.CallGuards)
                CallGuards(fighter, now);
            else
                ApplyIntent(fighter, intent, now, text);
            TickHill(now);
            CheckGuard(fighter, now);

            var nearby = players.Values.Where(other => other.Pose.Id != pose.Id &&
                    Vector3.DistanceSquared(Position(other.Pose), Position(fighter.Pose)) < 80 * 80)
                .Select(other => other.Pose with
                {
                    Id = other.PublicId,
                    Alignment = DisplayAlignment(other, now),
                    Outfit = MurderRules.Appearance(other.ReputationPreview ?? other.Murders, other.ReputationPreview.HasValue ? false : other.PermanentRed),
                    ImpactSequence = other.ImpactSequence,
                    Down = other.Health <= 0,
                    Flags = (byte)((other.Pose.Flags & ~(PlayerPose.WearingArmor | PlayerPose.Radiant | PlayerPose.Screeching)) |
                        (construction.ReadArmor(other.PublicId) == ArmorState.Worn ? PlayerPose.WearingArmor : 0) |
                        (now < other.LightUntil ? PlayerPose.Radiant : 0) |
                        (now < other.ScreechUntil ? PlayerPose.Screeching : 0))
                }).ToArray();
            var status = new CombatStatus((byte)fighter.Health, (byte)fighter.Mana,
                (byte)fighter.Stamina, construction.ReadEmbers(fighter.PublicId), fighter.Sparring, fighter.Notice,
                fighter.Skills.Swordsmanship, fighter.Skills.Magery, DisplayAlignment(fighter, now), fighter.ReputationPreview ?? fighter.Murders, fighter.Respawn,
                construction.ReadTravel(fighter.PublicId, fighter.Relocation) with { Gate = VisibleGate(Location(fighter.Pose)) },
                construction.ReadMarket(fighter.PublicId, Location(fighter.Pose)),
                construction.ReadSurvival(fighter.PublicId, Location(fighter.Pose), now),
                construction.ReadBank(fighter.PublicId, Location(fighter.Pose)),
                construction.ReadHunt(fighter.PublicId, NearbyLoot(fighter) is not null, ClearedRuins()),
                construction.ReadClan(fighter.PublicId, now), HillFor(fighter, now), fighter.Skills.Brawling,
                IsOperator(fighter), fighter.Creative, fighter.OperatorReply, now < fighter.LightUntil,
                now < fighter.ScreechUntil, construction.ReadTradeSkills(fighter.PublicId), OutdoorFor(fighter, now),
                fighter.SkillReply, HasMoonJump: now < fighter.MoonJumpUntil,
                ImpactSequence: fighter.ImpactSequence, DamageKnockback: fighter.DamageKnockback && fighter.Relocation.HasValue);
            fighter.Notice = CombatNotice.None;
            if (fighter.OperatorReply.Length == 0)
                fighter.SkillReply = "";
            fighter.OperatorReply = "";
            if (fighter.DamageKnockback && fighter.Relocation.HasValue) fighter.KnockbackDelivered = true;
            return new PresenceUpdate(nearby, status, VisibleWildlife(fighter), construction.ReadForest(now),
                construction.ReadVisibleLoot(Location(fighter.Pose)), skyPhase, construction.ReadExhaustedRocks(now));
        }
    }

    public BuildSnapshot Construct(BuildAction action, WorldBlock block, long revision, Guid identity)
    {
        if (action == BuildAction.Read)
            return construction.Read(revision);
        if(action==BuildAction.ReadModules)return construction.Resolve(action,block,revision,Guid.Empty,default,Guid.Empty,[],false);

        lock (gate)
        {
            var now = time?.Invoke() ?? Environment.TickCount64;
            if (!players.TryGetValue(identity, out var player) || player.Health <= 0 || now - player.Received > 2500)
                return ModuleActionReply();
            BuildSnapshot ModuleActionReply()=>action is >=BuildAction.ReadModules and <=BuildAction.StrikeModule
                ? construction.Resolve(BuildAction.ReadModules,default,revision,Guid.Empty,default,Guid.Empty,[],false) with {Notice=BuildNotice.NeedActivePlayer}
                : construction.Read(revision, BuildNotice.NeedActivePlayer);

            var nearby = action == BuildAction.TrustNearest
                ? players.Values.Where(other => other != player && other.Health > 0 && now - other.Received <= 2500)
                    .Select(other => (other.PublicId, Distance: Vector3.DistanceSquared(Position(other.Pose), Position(player.Pose))))
                    .Where(other => other.Distance <= 16).OrderBy(other => other.Distance)
                    .Select(other => other.PublicId).FirstOrDefault()
                : Guid.Empty;
            var occupants = action is >=BuildAction.PlaceModule and <=BuildAction.LevelTerrain || action == BuildAction.ToggleDoor || action == BuildAction.PlacePlan || action == BuildAction.Place && DoorBlock.IsNewDoor(block.Material)
                ? players.Values.Where(other => other != player && other.Health > 0 && now - other.Received <= 2500)
                    .Select(other => other.Pose).ToArray()
                : [];
            return construction.Resolve(action, block, revision, player.PublicId, player.Pose, nearby, occupants, player.Creative);
        }
    }

    private void UpdateFighter(Fighter fighter, PlayerPose pose, long now)
    {
        var dt = (now - fighter.Received) / 1000f;
        fighter.Received = now;
        if (fighter.Respawn != RespawnSite.None)
        {
            if (!AtRespawn(pose, fighter.Respawn))
                return;
            fighter.Pose = pose;
            if (now < fighter.ReadyAt)
                return;
            fighter.Respawn = RespawnSite.None;
            fighter.Restore();
        }
        else if (fighter.Relocation is { } destination)
        {
            if ((!fighter.DamageKnockback || fighter.KnockbackDelivered) &&
                Vector3.DistanceSquared(Position(pose), ToVector(destination)) <=
                (fighter.DamageKnockback ? Math.Pow(2 + dt * 12, 2) : 0.25f))
            {
                fighter.Pose = pose;
                fighter.Relocation = null;
                fighter.DamageKnockback = fighter.KnockbackDelivered = false;
            }
        }
        else if (Vector3.DistanceSquared(Position(fighter.Pose), Position(pose)) <= Math.Pow(2 + dt * 12, 2))
        {
            fighter.Pose = pose;
        }
        fighter.Stamina = Math.Min(100, fighter.Stamina + 17 * dt);
        fighter.Mana = Math.Min(70, fighter.Mana + 5 * dt);
        UpdateOutdoor(fighter, now, dt);
        AdvanceRecall(fighter, now);
        AdvanceRally(fighter, now);
        if (fighter.CastAt > 0 && fighter.CastAt <= now)
        {
            fighter.CastAt = 0;
            if (fighter.Health > 0 && fighter.Mending)
            {
                fighter.Mending = false;
                var receipt = construction.SpendPetal(fighter.PublicId);
                fighter.Notice = receipt;
                if (receipt == CombatNotice.MendHealed)
                {
                    fighter.Mana -= 23;
                    fighter.Health = Math.Min(100, fighter.Health + 34);
                    TrainCombatSkill(fighter, CombatSkill.Magery);
                }
            }
            else if (fighter.Health > 0)
            {
                fighter.Notice = construction.SpendEmber(fighter.PublicId);
                if (fighter.Notice != CombatNotice.None)
                    return;
                fighter.Mana -= 18;
                TrainCombatSkill(fighter, CombatSkill.Magery);
                Hit(fighter, now, 9.5f, 0.76f, 23 + fighter.Skills.Magery, CombatNotice.SpellHit);
            }
        }
    }

    private void ApplyIntent(Fighter fighter, CombatIntent intent, long now, string text)
    {
        if (fighter.Health <= 0 || fighter.Relocation.HasValue)
            return;
        if (now < fighter.StunnedUntil && intent != CombatIntent.None)
        {
            fighter.Notice = CombatNotice.Stunned;
            return;
        }
        if (fighter.Rally is not null && intent != CombatIntent.Dodge)
            return;
        if (intent is CombatIntent.Track or CombatIntent.Salvage)
        {
            if (fighter.CastAt != 0 || fighter.Recall is not null)
                fighter.SkillReply = "Finish the current cast first.";
            else if (intent == CombatIntent.Track)
                fighter.SkillReply = Track(fighter, text, now);
            else
                fighter.SkillReply = construction.Salvage(fighter.PublicId, Location(fighter.Pose), text);
            return;
        }
        if (intent is >= CombatIntent.ClanFound and <= CombatIntent.HillClaim)
        {
            ApplyClanIntent(fighter, intent, text, now);
            return;
        }
        if (intent is CombatIntent.LootCreature or CombatIntent.LearnMend or CombatIntent.Mend or CombatIntent.RecoverRuinRelic)
        {
            if (fighter.CastAt == 0 && fighter.Recall is null && now >= fighter.DodgingUntil)
                ApplyHuntIntent(fighter, intent, now);
            return;
        }
        if (intent is >= CombatIntent.DepositGold and <= CombatIntent.RecoverGold)
        {
            if (fighter.CastAt == 0 && fighter.Recall is null)
                fighter.Notice = construction.Bank(fighter.PublicId, Location(fighter.Pose), intent);
            return;
        }
        if (intent == CombatIntent.DropItem)
        {
            if (fighter.CastAt == 0 && fighter.Recall is null)
                fighter.Notice = construction.DropItem(fighter.PublicId, Location(fighter.Pose), text);
            return;
        }
        if ((intent is >= CombatIntent.Harvest and <= CombatIntent.EatBerries) ||
            intent is CombatIntent.ChopTree or CombatIntent.LootTree or CombatIntent.CraftSticks or CombatIntent.CraftWoodenAxe
                or CombatIntent.CraftWoodenPick or CombatIntent.CraftWoodenSword or CombatIntent.CraftStoneSword or CombatIntent.CraftDoor
                or CombatIntent.CraftBrigandine or CombatIntent.ToggleArmor or CombatIntent.CraftChest
                or CombatIntent.CraftCampfire or CombatIntent.CookMeat or CombatIntent.EatCookedMeat or CombatIntent.EatStew
                or CombatIntent.CraftBow or CombatIntent.CraftArrows or CombatIntent.CraftFishingRod or CombatIntent.CookFish or CombatIntent.EatFish)
        {
            if (fighter.CastAt == 0 && fighter.Recall is null && now >= fighter.DodgingUntil)
                ProcessSurvival(fighter, intent, now, text);
            return;
        }
        if (intent is >= CombatIntent.VendorList and <= CombatIntent.ShopBuy or >= CombatIntent.BuyRuneDust and <= CombatIntent.BuyStew
            or CombatIntent.AcceptBriarbackContract or CombatIntent.TurnInBriarbackContract or CombatIntent.BuyFirstShelter ||
            BuilderMarket.Find(intent).HasValue)
        {
            if (fighter.CastAt == 0 && fighter.Recall is null)
                fighter.Notice = construction.Trade(fighter.PublicId, Location(fighter.Pose), intent);
            return;
        }
        if (intent is CombatIntent.VendorListGoods or CombatIntent.VendorWithdrawGoods or CombatIntent.VendorBuyGoods)
        {
            if (fighter.CastAt == 0 && fighter.Recall is null)
                fighter.Notice = construction.TradeGoods(fighter.PublicId, Location(fighter.Pose), intent, text);
            return;
        }
        if (intent is >= CombatIntent.Mark1 and <= CombatIntent.Cleanse)
        {
            ApplyTravelIntent(fighter, intent, now);
            return;
        }
        if (intent is >= CombatIntent.Gate1 and <= CombatIntent.Gate3)
        {
            BeginGate(fighter, (int)intent - (int)CombatIntent.Gate1, now);
            return;
        }
        if ((fighter.Recall is not null || fighter.Rally is not null) && intent != CombatIntent.Dodge)
            return;
        if (intent is CombatIntent.LowerSwordsmanship or CombatIntent.LowerMagery or CombatIntent.LowerBrawling or CombatIntent.LowerArchery)
        {
            if (fighter.CastAt == 0 && now >= fighter.DodgingUntil)
            {
                var skill = intent switch
                {
                    CombatIntent.LowerMagery => CombatSkill.Magery,
                    CombatIntent.LowerBrawling => CombatSkill.Brawling,
                    CombatIntent.LowerArchery => CombatSkill.Archery,
                    _ => CombatSkill.Swordsmanship
                };
                (fighter.Skills, fighter.Notice) = construction.ChangeCombatSkill(fighter.PublicId, skill, lower: true);
            }
            return;
        }
        if (intent == CombatIntent.Atone)
        {
            TryAtone(fighter, now);
            return;
        }
        if (intent == CombatIntent.ToggleSparring && InPracticeField(fighter.Pose))
        {
            if (fighter.Sparring)
                LeaveSparring(fighter);
            else
            {
                fighter.Sparring = true;
                fighter.Notice = CombatNotice.Ready;
            }
            return;
        }
        if (now < fighter.ReadyAt || now < fighter.DodgingUntil)
            return;

        switch (intent)
        {
            case CombatIntent.LearnGate when fighter.CastAt == 0:
                fighter.Notice = construction.LearnGate(fighter.PublicId);
                break;
            case CombatIntent.UseGate:
                UseGate(fighter, now);
                break;
            case CombatIntent.ShootBow when fighter.CastAt == 0:
                ShootBow(fighter, now);
                break;
            case CombatIntent.Fish when fighter.CastAt == 0:
                Fish(fighter, now);
                break;
            case CombatIntent.TameAnimal when fighter.CastAt == 0:
                Tame(fighter, now);
                break;
            case CombatIntent.ReleaseCompanion when fighter.Companion is not null:
                fighter.Notice = construction.AdoptCompanion(fighter.PublicId, null);
                if (fighter.Notice == CombatNotice.CompanionReleased)
                    fighter.Companion = null;
                break;
            case CombatIntent.UseChaosStair when fighter.CastAt == 0:
                UseChaosStair(fighter, now);
                break;
            case CombatIntent.UsePublicCrossing when fighter.CastAt == 0:
                UsePublicCrossing(fighter, now);
                break;
            case CombatIntent.LearnLight when fighter.CastAt == 0:
                fighter.Notice = construction.LearnLight(fighter.PublicId);
                break;
            case CombatIntent.LearnScreech when fighter.CastAt == 0:
                fighter.Notice = construction.LearnScreech(fighter.PublicId);
                break;
            case CombatIntent.Screech when fighter.CastAt == 0:
                CastScreech(fighter, now);
                break;
            case CombatIntent.Light when fighter.CastAt == 0:
                CastLight(fighter, now);
                break;
            case CombatIntent.Teleport when fighter.CastAt == 0:
                CastTeleport(fighter, now);
                break;
            case CombatIntent.MoonJump when fighter.CastAt == 0:
                CastMoonJump(fighter, now);
                break;
            case CombatIntent.Sword when fighter.CastAt == 0 && fighter.Stamina >= 12:
                var held = SurvivalRules.ReadTool(text);
                if ((held is not (ToolsOwned.WoodenSword or ToolsOwned.StoneSword)) ||
                    !construction.OwnsTool(fighter.PublicId, held))
                    break;
                fighter.Stamina -= 12;
                fighter.ReadyAt = now + 460;
                var force = held == ToolsOwned.StoneSword ? 18 : 13;
                if (Hit(fighter, now, CombatAim.SwordReach, 0.78f, force + fighter.Skills.Swordsmanship, CombatNotice.SwordHit))
                    TrainCombatSkill(fighter, CombatSkill.Swordsmanship);
                break;
            case CombatIntent.ToolStrike when fighter.CastAt == 0 && fighter.Stamina >= 11:
                var tool = SurvivalRules.ReadTool(text);
                if ((tool & (SurvivalRules.Picks | ToolsOwned.StoneAxe | ToolsOwned.WoodenAxe)) == 0 ||
                    !construction.OwnsTool(fighter.PublicId, tool))
                    break;
                fighter.Stamina -= 11;
                fighter.ReadyAt = now + 560;
                var damage = tool switch
                {
                    ToolsOwned.StoneAxe => 15, ToolsOwned.WoodenAxe => 11,
                    ToolsOwned.CopperPick => 10, ToolsOwned.StonePick => 9, _ => 8
                };
                if (tool is ToolsOwned.StoneAxe or ToolsOwned.WoodenAxe)
                    damage += construction.AxeDamageBonus(fighter.PublicId);
                Hit(fighter, now, CombatAim.ToolReach, CombatAim.ToolRadius, damage, CombatNotice.ToolHit);
                break;
            case CombatIntent.Punch when fighter.CastAt == 0 && fighter.Stamina >= 8:
                fighter.Stamina -= 8;
                fighter.ReadyAt = now + 410;
                if (Hit(fighter, now, CombatAim.HandReach, 0.55f, 7 + fighter.Skills.Brawling / 2, CombatNotice.FistHit))
                    TrainCombatSkill(fighter, CombatSkill.Brawling);
                break;
            case CombatIntent.Firebolt when fighter.CastAt == 0:
                if (fighter.Mana >= 18 && construction.ReadEmbers(fighter.PublicId) > 0)
                {
                    fighter.CastAt = now + 420;
                    fighter.Mending = false;
                    fighter.Notice = CombatNotice.Cast;
                }
                else
                {
                    fighter.Notice = CombatNotice.NoResources;
                }
                break;
            case CombatIntent.Dodge when fighter.Stamina >= 28:
                fighter.CastAt = 0;
                fighter.Recall = null;
                fighter.Rally = null;
                fighter.Stamina -= 28;
                fighter.DodgingUntil = now + 260;
                fighter.Notice = CombatNotice.Dodge;
                break;
        }
    }

    private void TrainCombatSkill(Fighter fighter, CombatSkill skill)
    {
        var (skills, notice) = construction.ChangeCombatSkill(fighter.PublicId, skill);
        fighter.Skills = skills;
        if (notice != CombatNotice.None)
            fighter.Notice = notice;
    }

    private bool Hit(Fighter attacker, long now, float reach, float tolerance, int damage, CombatNotice notice)
    {
        var pose = attacker.Pose;
        var source = CombatAim.Eye(pose);
        var forward = CombatAim.Forward(pose);
        var water = notice == CombatNotice.SpellHit ? CombatAim.FirstWater(source, forward, reach) : reach;
        var willDouse = water < reach && !construction.BlocksSight(source, forward, water);
        var best = willDouse ? water : reach;
        Fighter? target = null;
        foreach (var candidate in players.Values)
        {
            if (candidate == attacker || candidate.Health <= 0 || candidate.DodgingUntil > now)
                continue;

            // Sword swings get a slightly broader arc than bolts, against the same body volumes.
            var along = CombatAim.HitAdventurer(source, forward, candidate.Pose,
                reach <= 3f ? 0.21f : 0.11f);
            if (along >= best)
                continue;

            if (construction.BlocksSight(source, forward, along))
                continue;
            best = along;
            target = candidate;
        }
        if (TryHitWildlife(attacker, source, forward, best, tolerance, damage, now))
            return true;
        if (target is null)
        {
            if (willDouse)
                attacker.Notice = CombatNotice.FireDoused;
            return false;
        }

        var practice = attacker.Sparring && target.Sparring &&
            InPracticeField(attacker.Pose) && InPracticeField(target.Pose);
        attacker.Notice = notice;
        if (notice != CombatNotice.SpellHit && construction.ReadArmor(target.PublicId) == ArmorState.Worn)
        {
            if (notice == CombatNotice.ArrowHit && RollPerk(SkillTiers.ArrowPierceChance(attacker.Skills.Archery)))
                attacker.Notice = CombatNotice.ArrowPierced;
            else
                damage = SurvivalRules.MitigatePhysicalDamage(damage);
        }
        if (!practice && !attacker.Creative && !target.Creative)
            AdjudicateAttack(attacker, target, damage, now);
        Hurt(target, now, damage, CombatNotice.Hit, !practice, Position(attacker.Pose));
        ApplyImpactPerk(attacker, target, notice, now);
        return true;
    }

    private static Alignment GetAlignment(Fighter fighter, long now) =>
        fighter.PermanentRed || fighter.Murders >= OutlawThreshold ? Alignment.Outlaw
        : fighter.Murders >= MurderRules.GrayThreshold || now < fighter.CrimeEndsAt ? Alignment.Criminal
        : Alignment.Lawful;
    private static Alignment DisplayAlignment(Fighter fighter,long now) => fighter.ReputationPreview is { } count
        ? count>=10?Alignment.Outlaw:count>=5?Alignment.Criminal:Alignment.Lawful : GetAlignment(fighter,now);

    private void CheckGuard(Fighter fighter, long now)
    {
        if (fighter.Creative || fighter.ReputationPreview.HasValue || fighter.Health <= 0 || GetAlignment(fighter, now) == Alignment.Lawful)
            return;
        foreach (var guard in OrderGuardPosts.All)
        {
            if (!guard.Covers(fighter.Pose.X, fighter.Pose.Y, fighter.Pose.Z))
                continue;
            Defeat(fighter, now, CombatNotice.Guarded, dropBelongings: true);
            return;
        }
    }

    private void Defeat(Fighter fighter, long now, CombatNotice notice, bool dropBelongings)
    {
        if (dropBelongings)
            construction.DropBelongings(fighter.PublicId, Location(fighter.Pose));
        LeaveSparring(fighter);
        fighter.Health = 0;
        fighter.BleedTicks = 0;
        fighter.StunnedUntil = 0;
        fighter.LightUntil = fighter.ScreechUntil = fighter.MoonJumpUntil = 0;
        fighter.Recall = null;
        fighter.Rally = null;
        fighter.Relocation = null;
        fighter.DamageKnockback = fighter.KnockbackDelivered = false;
        fighter.ReadyAt = now + 2600;
        fighter.Respawn = GetAlignment(fighter, now) == Alignment.Lawful
            ? RespawnSite.Blue : RespawnSite.Outlaw;
        fighter.Notice = notice;
    }

    private static bool AtRespawn(PlayerPose pose, RespawnSite site) => site == RespawnSite.Outlaw
        ? ChaosHall.Near(Location(pose), ChaosCavern.Spawn, 2.5f)
        : ChaosHall.Near(Location(pose), WorldSites.BlueSpawn, 2.5f);

    private void TryAtone(Fighter fighter, long now)
    {
        if (!TownLayout.Near(fighter.Pose.X, fighter.Pose.Y, fighter.Pose.Z,
                TownLayout.ShrineX, TownLayout.ShrineZ, 3.05))
        {
            fighter.Notice = CombatNotice.ShrineRequired;
            return;
        }
        if (fighter.CrimeEndsAt - now > CriminalDuration - AtonementDelay)
        {
            fighter.Notice = CombatNotice.AtonementWait;
            return;
        }
        var law = construction.ReadLaw(fighter.PublicId);
        if (!construction.SaveLaw(fighter.PublicId, law with { Criminal = false, CriminalUntil = null }))
        {
            fighter.Notice = CombatNotice.TravelSaveFailed;
            return;
        }
        fighter.CrimeEndsAt = 0;
        fighter.Murders = law.Murders;
        fighter.PermanentRed = law.PermanentRed;
        fighter.Notice = CombatNotice.Atoned;
    }

    // Willowbank's open meadow avoids adjudicating attacks through the cabin or across the river.
    private static bool InPracticeField(PlayerPose pose) =>
        pose.X is >= -4 and <= 3.65f && pose.Z is >= 0.6f and <= 11.2f && pose.Y is >= 0 and <= 4;

    private static Vector3 Position(PlayerPose pose) => new(pose.X, pose.Y, pose.Z);

    private static void LeaveSparring(Fighter fighter)
    {
        fighter.Sparring = false;
        fighter.CastAt = 0;
        fighter.Notice = CombatNotice.Left;
    }


    private sealed class Fighter(PlayerPose pose, long received)
    {
        public Guid PublicId { get; } = PlayerIdentity.PublicId(pose.Id);
        public PlayerPose Pose = pose;
        public long Received = received;
        public float Health = 100, Mana = 70, Stamina = 100;
        public CombatSkills Skills;
        public CastLine? Line;
        public CreatureKind? Companion;
        public byte CompanionId;
        public Vector3 CompanionPosition;
        public float CompanionYaw;
        public bool CompanionMoving;
        public bool Sparring, Mending;
        public long MoonJumpUntil, NextMoonJump;
        public long ReadyAt, CastAt, DodgingUntil;
        public int BleedTicks;
        public byte ImpactSequence;
        public long NextBleed, StunnedUntil;
        public CombatNotice Notice;
        public RespawnSite Respawn;
        public byte Murders;
        public bool PermanentRed;
        public byte? ReputationPreview;
        public long CrimeEndsAt;
        public long NextRecall, NextGate;
        public long LightUntil, ScreechUntil;
        public long NextHarvest;
        public RecallCast? Recall;
        public RallyCast? Rally;
        public bool AcceptsRally = true;
        public long NextClanMessage;
        public string Alias = "";
        public string? RegisteredName;
        public string OperatorReply = "";
        public string SkillReply = "";
        public long NextTrack;
        public bool Creative;
        public TravelPoint? Relocation;
        public bool DamageKnockback, KnockbackDelivered;

        public void Restore()
        {
            Health = Stamina = 100;
            Mana = 70;
            CastAt = DodgingUntil = LightUntil = ScreechUntil = 0;
            Line = null;
        }
    }
}
