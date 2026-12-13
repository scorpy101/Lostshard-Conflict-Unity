using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly TextBlock sparringHud = new()
    {
        HorizontalAlignment = HorizontalAlignment.Right,
        VerticalAlignment = VerticalAlignment.Top,
        Margin = new Thickness(0, 17, 17, 0),
        Padding = new Thickness(8, 5, 8, 5),
        Background = Brush("#E017262B"),
        Foreground = Brush("#E8F3EF"),
        Visibility = Visibility.Collapsed,
        IsHitTestVisible = false, MaxWidth = 250, TextWrapping = TextWrapping.Wrap
    };
    private readonly ModelVisual3D sparringWeapon = new();
    private readonly ModelVisual3D sparringCast = new();
    private double sparringSwing;
    private int strikeSequence;
    private double sparringGlow;
    private bool hasMoonJump;
    private CombatIntent pendingCombatIntent;
    private string sparringNotice = "";

    private string pendingCombatText = "";

    private void QueueCombat(CombatIntent intent, string text = "")
    {
        if (pendingCombatIntent != CombatIntent.None)
            return;
        pendingCombatIntent = intent;
        if (intent is CombatIntent.Sword or CombatIntent.ToolStrike or CombatIntent.Punch or CombatIntent.Harvest or CombatIntent.ChopTree or CombatIntent.ShootBow)
        {
            strikeSequence = (strikeSequence + 1) % 16;
            PlayCue(AudioCue.Strike);
        }
        else if (intent is CombatIntent.Teleport or CombatIntent.Firebolt or CombatIntent.Mend or CombatIntent.Light or CombatIntent.MoonJump or
            CombatIntent.Screech or >= CombatIntent.Gate1 and <= CombatIntent.Gate3)
            PlayCue(AudioCue.Spell);
        pendingCombatText = text;
        if (intent is CombatIntent.Sword or CombatIntent.ToolStrike or CombatIntent.Punch or CombatIntent.ShootBow)
            sparringSwing = 0.46;
        nextPresence = 0;
    }

    private void ClearSparring()
    {
        sparringWeapon.Content = sparringCast.Content = null;
        arrowVisual.Content = null;
        ClearCombatFeedback();
        hasSpellLight = false;
        hasMoonJump = false;
        SetScreech(false);
        spellLight.Content = null;
        spellLight.Children.Clear();
        sparringSwing = sparringGlow = 0;
        strikeSequence = 0;
        pendingCombatIntent = CombatIntent.None;
        pendingCombatText = "";
        sparringNotice = "";
        combatSkills = default;
        tradeSkills = default;
        outdoors = default;
        skillNotice = "";
        isOperator = creativeMode = false;
        sparringHud.Visibility = Visibility.Collapsed;
    }

    private void PresentSparring(CombatStatus status)
    {
        var tookDamage = lastPresenceHealth is { } before && status.Health < before ||
            status.Notice is CombatNotice.Hit or CombatNotice.Interrupted or CombatNotice.CreatureAttack or CombatNotice.Down or CombatNotice.Guarded;
        lastPresenceHealth = status.Health;
        if (tookDamage)
            ShowHurt();
        if (status.Notice is CombatNotice.SwordHit or CombatNotice.FistHit or CombatNotice.ToolHit or
            CombatNotice.SpellHit or CombatNotice.CreatureHit or CombatNotice.CreatureDefeated or CombatNotice.ArrowHit or
            CombatNotice.BleedStarted or CombatNotice.FistStun or CombatNotice.ArrowPierced or CombatNotice.ArrowPushed)
            ConfirmHit(status.Notice == CombatNotice.CreatureDefeated);
        if (HeldAppearance() == EquipmentLook.Bow && status.Notice is CombatNotice.ArrowFired or
            CombatNotice.ArrowHit or CombatNotice.ArrowPierced or CombatNotice.ArrowPushed or CombatNotice.CreatureHit or CombatNotice.CreatureDefeated)
            BeginArrow();
        if (currentEmbers != status.Embers)
        {
            currentEmbers = status.Embers;
            RefreshHotbar();
            RefreshOpenPack();
            if (travelMenu && spellbookPage)
                DrawSpellbook();
        }
        hasSpellLight = status.HasLight;
        hasMoonJump = status.HasMoonJump;
        SetScreech(status.HasScreech);
        PresentTravel(status.Travel);
        PresentBank(status.Bank, status.Notice);
        PresentHunt(status.Hunt);
        PresentClan(status.Clan, status.Hill, status.Notice);
        PresentMarket(status.Market, status.Notice);
        PresentSurvival(status.Survival, status.Notice);
        var companionChanged = outdoors.Companion != status.Outdoors.Companion;
        outdoors = status.Outdoors;
        PresentSkills(status);
        if (companionChanged && skillsOpen)
            OpenSkills();
        PresentOperator(status);
        if (status.Notice != CombatNotice.None)
        {
            sparringNotice = status.Notice switch
            {
                CombatNotice.Ready => "Sparring active. Left click to strike, R to dodge.",
                CombatNotice.Left => "Sparring ended.",
                CombatNotice.SwordHit => "Sword hit.",
                CombatNotice.FistHit => "Punch landed.",
                CombatNotice.BleedStarted => "Your sword left a bleeding wound.",
                CombatNotice.Bleeding => "You are bleeding.",
                CombatNotice.FistStun => "Your punch stunned the target.",
                CombatNotice.Stunned => "You are stunned.",
                CombatNotice.ArrowPierced => "Your arrow pierced the target’s armor.",
                CombatNotice.ArrowPushed => "Your arrow knocked the target back.",
                CombatNotice.MeatCooked => "Cooked meat added to your pack.",
                CombatNotice.AteStew => "Mushroom stew restored health and stamina.",
                CombatNotice.TownPurchase => "Purchase complete.",
                CombatNotice.MeatEaten => "Cooked meat restored health and stamina.",
                CombatNotice.CampfireRequired => "Stand beside an accessible campfire.",
                CombatNotice.ChaosHallEntered => "You descended into Chaos.",
                CombatNotice.ChaosHallLeft => "You reached the surface.",
                CombatNotice.ChaosStairRequired => "Stand beside the Skull Gate or Back Passage.",
                CombatNotice.ToolHit => "Tool strike landed.",
                CombatNotice.ArrowHit => "Arrow hit.",
                CombatNotice.ArrowFired => "Arrow fired.",
                CombatNotice.NeedArrows => "Craft arrows before shooting.",
                CombatNotice.FishingNeedsWater => "Aim at open river water from the bank.",
                CombatNotice.FishingCast => "Float cast. Wait for a bite.",
                CombatNotice.FishCaught => "Fish added to your pack.",
                CombatNotice.FishMissed => "The fish got away. Cast again.",
                CombatNotice.FishCooked => "Cooked fish added to your pack.",
                CombatNotice.FishEaten => "Cooked fish restored health and stamina.",
                CombatNotice.CreatureTamed => "Your new companion will follow you.",
                CombatNotice.TameNeedsBerries => "Bring more berries to tame the animal.",
                CombatNotice.TameNeedsAnimal => "Crouch and aim at a nearby hare or hen with berries selected.",
                CombatNotice.CompanionReleased => "You released your companion.",
                CombatNotice.AlreadyHasCompanion => "Release your companion from Skills before adopting another.",
                CombatNotice.MiningChipped => "The deposit is cracking. Keep mining.",
                CombatNotice.Cast => "Casting Firebolt...",
                CombatNotice.SpellHit => "Firebolt hit.",
                CombatNotice.FireDoused => "The river extinguished your Firebolt.",
                CombatNotice.Hit => "Hit by a rival.",
                CombatNotice.Interrupted => "Hit by a rival. Firebolt interrupted.",
                CombatNotice.Down => "You were defeated.",
                CombatNotice.Guarded => "An Order guard struck you down.",
                CombatNotice.GuardCalled => "An Order guard struck down the nearby offender.",
                CombatNotice.GuardNeedsOrder => "Call guards from inside Order.",
                CombatNotice.GuardNeedsLawful => "Only lawful players can call an Order guard.",
                CombatNotice.GuardNoEnemy => "No criminal or murderer is within reach.",
                CombatNotice.Atoned => "The shrine restored your lawful status.",
                CombatNotice.ShrineRequired => "Atonement is available at the Chaos (Ashwatch) shrine.",
                CombatNotice.AtonementWait => "The shrine requires 45 seconds without a new offense.",
                CombatNotice.NoResources => "Firebolt requires mana and an ember.",
                CombatNotice.Dodge => "Dodge",
                CombatNotice.Marked => "Destination marked.",
                CombatNotice.MarkMissing => "This slot is empty or the mark was removed.",
                CombatNotice.MarkBlocked => "The destination has no safe footing or is blocked.",
                CombatNotice.RecallCasting => "Casting Recall... Hold still.",
                CombatNotice.Recalled => "Recalled. Spent one rune dust.",
                CombatNotice.RecallInterrupted => "Travel spell interrupted.",
                CombatNotice.Teleported => "Teleported. Spent one feather.",
                CombatNotice.NoFeather => "Teleport requires one feather.",
                CombatNotice.NoTeleportPath => "No safe landing in that direction.",
                CombatNotice.GateLearned => "Gate Travel added to your spellbook.",
                CombatNotice.GateLocked => "Learn Gate Travel from an Emberwisp scroll.",
                CombatNotice.GateNeedsMagery => "Gate Travel requires Magery level 40.",
                CombatNotice.GateNeedsReagents => "Gate Travel requires one rune dust and one stick.",
                CombatNotice.GateCasting => "Opening a gate. Hold still.",
                CombatNotice.GateOpened => "Gate open for ten seconds. Press E to step through.",
                CombatNotice.GateCooldown => "Your gate spell is still recovering.",
                CombatNotice.GateBlocked => "The gate needs two separate locations with clear footing.",
                CombatNotice.GateTraversed => "You stepped through the gate.",
                CombatNotice.GateMissing => "There is no open gate within reach.",
                CombatNotice.ItemDropped => "Item dropped for five minutes. Press E near the bag to pick it up.",
                CombatNotice.NothingToDrop => "There is no carried item to drop.",
                CombatNotice.DropNeedsGround => "Stand on clear ground to drop an item.",
                CombatNotice.TooManyDrops => "Too many bags are on the ground. Pick one up or wait for a bag to expire.",
                CombatNotice.Rallied => "Arrived beside your clanmate.",
                CombatNotice.RallyLost => "Your clanmate moved out of a safe landing area.",
                CombatNotice.RecallCooldown => "Recall is cooling down.",
                CombatNotice.NeedRuneDust => "Recall requires rune dust.",
                CombatNotice.NeedMana => "Recall requires 25 mana.",
                CombatNotice.Cleansed => "Outsider marks erased. Spent 20 bank gold.",
                CombatNotice.CleanseRequiresOwner => "Stand on your own plot to cleanse it.",
                CombatNotice.CleanseNoMarks => "Your plot has no outsider marks.",
                CombatNotice.CleanseNeedGold => "Cleansing requires 20 bank gold.",
                CombatNotice.TravelSaveFailed => "The server could not save the change.",
                CombatNotice.VendorStocked => "Listed one rune dust.",
                CombatNotice.VendorStockReturned => "Unsold stock returned to your pack.",
                CombatNotice.VendorPriceSet => "Vendor price updated.",
                CombatNotice.VendorBought => "Bought one rune dust.",
                CombatNotice.VendorRequiresOwner => "Stand on your own plot to manage the vendor.",
                CombatNotice.VendorNoOffer => "No stock available here.",
                CombatNotice.VendorPriceChanged => "The price changed. Check the new quote.",
                CombatNotice.VendorNeedGold => "You need more bank gold.",
                CombatNotice.VendorNoSpace => "Inventory or vendor stock is full.",
                CombatNotice.Gathered => craftNotice,
                CombatNotice.MoonJumpCast => "Moon Jump active for ten seconds.",
                CombatNotice.MoonJumpNeedsMagery => $"Moon Jump requires Magery {SkillTiers.Level(MoonJumpRules.MageryRequired)}.",
                CombatNotice.MoonJumpNeedsReagents => "Moon Jump needs one feather and one rune dust.",
                CombatNotice.MoonJumpCooldown => "Moon Jump is still recovering.",
                CombatNotice.TreeChopped => "The axe cut into the trunk.",
                CombatNotice.TreeTopFell => "The crown fell. Press E near its timber.",
                CombatNotice.TreeFelled => "The tree fell. Press E near its timber.",
                CombatNotice.TimberCollected => "Timber added to your pack.",
                CombatNotice.HarvestMissing => "Aim at a nearby resource and press G.",
                CombatNotice.HarvestDepleted => "This resource is recovering.",
                CombatNotice.HarvestNeedAxe => "Craft a stone axe to harvest timber.",
                CombatNotice.HarvestNeedPick => "Equip a wooden pickaxe or better to mine this deposit.",
                CombatNotice.HarvestNeedStonePick => "Copper requires a stone pickaxe or better.",
                CombatNotice.HarvestNeedCopperPick => "This vein requires a copper pick.",
                CombatNotice.CraftMissing => "The recipe needs more materials or pack space.",
                CombatNotice.CraftAlreadyOwned => "You already own that item.",
                CombatNotice.ArmorEquipped => "Iron brigandine equipped.",
                CombatNotice.ArmorRemoved => "Iron brigandine removed.",
                CombatNotice.CraftNeedWorkbench => "Make this tool at the Blue Gate workbench.",
                CombatNotice.Crafted => "Crafted.",
                CombatNotice.PackFull => "Your pack is full.",
                CombatNotice.AteBerries => "Ate berries and recovered health and stamina.",
                CombatNotice.FoodNotNeeded => "Health and stamina are full.",
                CombatNotice.Deposited => "Carried gold deposited.",
                CombatNotice.Withdrew => "Gold withdrawn. It can drop if you die.",
                CombatNotice.BankRequired => "Speak to a banker at Blue Gate or Chaos (Ashwatch).",
                CombatNotice.GoldUnavailable => "There is no gold available for that transfer.",
                CombatNotice.PurseRecovered => "Recovered dropped belongings.",
                CombatNotice.PurseMissing => "No dropped belongings within reach.",
                CombatNotice.LootAlreadyOwned => "Only spare tools remain. You already own them.",
                CombatNotice.LootedCreature => "Hunt reward added to your pack.",
                CombatNotice.ContractReady => "Briarback loot recovered. Return to Chuck in Order for payment.",
                CombatNotice.ContractPaid => "Contract payment added to your pack.",
                CombatNotice.RuinRelicRecovered => "Relic recovered. The gold is in your pack.",
                CombatNotice.RuinRelicUnreachable => "Move within reach of the relic.",
                CombatNotice.RuinRelicGuarded => "Defeat the ruin’s guardian first.",
                CombatNotice.RuinRelicAlreadyRecovered => "You have already recovered this relic.",
                CombatNotice.PublicCrossingUsed => "You crossed the public passage.",
                CombatNotice.PublicCrossingMissing => "Stand on the ground close to the crossing.",
                CombatNotice.PublicCrossingBlocked => "The crossing landing is blocked.",
                CombatNotice.BuilderBundleBought => "Building supplies added to your pack.",
                CombatNotice.CreatureLootMissing => "No creature loot within reach.",
                CombatNotice.CreatureHit => "Hit the creature.",
                CombatNotice.CreatureDefeated => "Creature defeated. Approach and press E to loot.",
                CombatNotice.CreatureAttack => "Hit by a creature. Watch for windup.",
                CombatNotice.MendLearned => "Mend learned. Press 2 to select it.",
                CombatNotice.MendLocked => "Learn a Mend scroll from your inventory.",
                CombatNotice.MendCast => "Casting Mend...",
                CombatNotice.LightLearned => "Light is now in your spellbook.",
                CombatNotice.LightLocked => "Learn Light from a Fieldhen scroll.",
                CombatNotice.LightCast => "Light cast. Your aura lasts ten seconds.",
                CombatNotice.NeedCoal => "Light requires one coal.",
                CombatNotice.ScreechLearned => "You learned Screech. Cast it or bind it to a stick.",
                CombatNotice.ScreechLocked => "Learn Screech from a Cragwolf scroll.",
                CombatNotice.ScreechCast => "Screech drives nearby creatures away.",
                CombatNotice.ScreechCooldown => "Your Screech is still active.",
                CombatNotice.ScreechNeedsReagents => "Screech needs one ember and one rune dust.",
                CombatNotice.LightCooldown => "Your Light spell is still active.",
                CombatNotice.MendHealed => "Mend restored health.",
                CombatNotice.NeedPetal => "Mend requires a petal.",
                _ => ClanMessage(status.Notice)
            };
        }

        if (status.Notice == CombatNotice.FireDoused)
            PlayCue(AudioCue.Splash);
        if (status.Notice == CombatNotice.Cast)
            sparringGlow = 0.42;
        if (status.Notice == CombatNotice.MendCast)
            sparringGlow = 0.61;
        if (status.Notice == CombatNotice.RecallCasting)
            sparringGlow = 1.75;
        if (status.Notice == CombatNotice.GateCasting)
            sparringGlow = GateRules.CastMilliseconds / 1000.0;
        if (status.Notice is CombatNotice.Interrupted or CombatNotice.RecallInterrupted or CombatNotice.MarkMissing
            or CombatNotice.MarkBlocked or CombatNotice.Recalled or CombatNotice.Down or CombatNotice.Guarded
            or CombatNotice.Rallied or CombatNotice.RallyLost or CombatNotice.GateOpened or CombatNotice.GateBlocked)
            sparringGlow = 0;
        if (status.Notice == CombatNotice.Dodge)
            dodgeTime = 0.25;
        if (status.Respawn != RespawnSite.None)
        {
            position = SpawnPoint(status.Respawn);
            if (status.Notice is CombatNotice.Down or CombatNotice.Guarded)
                yaw = Math.PI;
            verticalSpeed = 0;
            swimming = false;
            grounded = true;
        }

        DrawSidePanel(status);
    }

    private string shownHudNotice = "";
    private long hudNoticeUntil;
    private long lastHudUpdate;
    private void DrawSidePanel(CombatStatus status)
    {
        var now = Environment.TickCount64;
        if (shownHudNotice != sparringNotice)
        {
            shownHudNotice = sparringNotice;
            hudNoticeUntil = now + 4200;
        }
        else if (now - lastHudUpdate < 125)
            return;
        lastHudUpdate = now;
        sparringHud.Visibility = Visibility.Visible;
        sparringHud.Inlines.Clear();
        Add($"{status.Alignment}   •   Murders {status.Murders}", status.Alignment == Alignment.Lawful ? "#B9DCFF" : "#F59B99");
        Add($"Health {status.Health}", "#FDA09A");
        Add($"Mana {status.Mana}", "#A8CCFF");
        Add($"Stamina {status.Stamina}", "#EDCB77");
        Add($"Gold {status.Bank.CarriedGold}  •  Bank {status.Travel.BankGold}", "#F0DA94");
        if (status.Respawn != RespawnSite.None)
            Add(status.Respawn == RespawnSite.Outlaw ? "Respawning at Chaos" : "Respawning at Blue Gate", "#D8DDD6");
        if (now < hudNoticeUntil && shownHudNotice.Length > 0)
            Add(shownHudNotice, "#D8DDD6");

        void Add(string line, string color)
        {
            if (sparringHud.Inlines.Count > 0)
                sparringHud.Inlines.Add(new System.Windows.Documents.LineBreak());
            sparringHud.Inlines.Add(new System.Windows.Documents.Run(line) { Foreground = Brush(color) });
        }
    }

    private static Point3D SpawnPoint(RespawnSite site)
    {
        if (site == RespawnSite.Outlaw)
        {
            var cave = ChaosCavern.Spawn;
            return new Point3D(cave.X, cave.Y, cave.Z);
        }
        var order = WorldSites.BlueSpawn;
        return new Point3D(order.X, order.Y, order.Z);
    }

    private void DrawSparring(double dt)
    {
        foreach (var pile in playerLoot.Values)
            pile.Loot.Update(dt);
        DrawFlyingArrow(dt);
        sparringSwing = Math.Max(0, sparringSwing - dt);
        harvestSwing = Math.Max(0, harvestSwing - dt);
        sparringGlow = Math.Max(0, sparringGlow - dt);
        sparringWeapon.Content = !networked || thirdPerson ? null
            : harvestSwing > 0 ? harvestTool ?? bareHand : HeldItemModel() ?? bareHand;
        if (sparringWeapon.Content is not null)
        {
            var swing = harvestSwing > 0 ? Math.Sin(harvestSwing / 0.48 * Math.PI)
                : Math.Sin(sparringSwing / 0.46 * Math.PI);
            var remaining = harvestSwing > 0 ? harvestSwing * MeleeSwingDuration / 0.48 : sparringSwing;
            sparringWeapon.Transform = FirstPersonGrip(sparringWeapon.Content, swing, remaining, worldGrip);
        }

        sparringCast.Content = sparringGlow > 0 ? firebolt : null;
        if (sparringCast.Content is not null)
            sparringCast.Transform = Located(CombatEye() + LookDirection() * 2.3, 0);
    }

    private void CaptureSparringFrame(int frame)
    {
        if (frame < 8)
        {
            View(frame / 8.0);
            return;
        }
        if (frame == 8)
        {
            networked = true;
            StartPlay(false);
            EnterNetwork(ReadFromCapture(BuildAction.Read, default));
            CraftCaptureWoodenSword();
            starterGuideEnabled = false;
            Thread.Sleep(2600);
            position = new Point3D(2.5, GroundAt(2.5, 9.5), 9.5);
            yaw = Math.PI;
            pitch = -0.16;
        }

        var rival = new PlayerPose(capturePlayerId, 2.5f, (float)GroundAt(2.5, 8.12), 8.12f,
            0, 0, 3546, -0.16f, (byte)(frame >= 32 ? 16 : 0));
        var rivalIntent = frame == 8 ? CombatIntent.ToggleSparring
            : frame == 32 ? CombatIntent.Punch : CombatIntent.None;
        Task.Run(() => PresenceWire.ExchangeAsync(rival, rivalIntent)).GetAwaiter().GetResult();
        switch (frame)
        {
            case 8:
                QueueCombat(CombatIntent.ToggleSparring);
                break;
            case 18:
                SetHotbarSlot(8);
                QueueCombat(CombatIntent.Punch);
                break;
            case 25:
                Thread.Sleep(450);
                SetHotbarSlot(0);
                QueueCombat(CombatIntent.Sword, SelectedTool.ToString());
                break;
            case 40:
                ToggleCamera();
                break;
            case 56:
                ToggleInventory();
                OpenSkills();
                break;
            case 70:
                HandleEscape();
                break;
        }

        var update = ExchangeCaptureAction();
        if (frame == 18 && (update.Combat.Brawling != 1 || update.Combat.Notice != CombatNotice.FistHit) ||
            frame == 25 && (update.Combat.Swordsmanship != 1 || update.Combat.Notice != CombatNotice.SwordHit) ||
            frame == 32 && (update.Combat.Health == 100 || update.Players.All(pose => pose.Strike != 1)))
            throw new InvalidOperationException($"Sparring did not show the expected strike at frame {frame} ({update.Combat.Notice}).");

        SetRemotePlayers(update.Players);
        animationTime += 0.125;
        AnimateRemotePlayers(0.125);
        DrawSparring(0.125);
        ViewPlayer();
    }
}
