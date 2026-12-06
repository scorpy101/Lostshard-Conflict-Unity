using Lostshard.Protocol;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private enum Spell { Firebolt, Mend }
    private enum EnemyState { Stalking, Windup, Lunge, Recover }

    private readonly Border combatHud = new()
    {
        Background = Brush("#E017262B"),
        Padding = new Thickness(12, 8, 12, 8),
        Margin = new Thickness(16),
        CornerRadius = new CornerRadius(5),
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Top,
        IsHitTestVisible = false,
        Visibility = Visibility.Collapsed
    };
    private readonly ModelVisual3D encounterVisual = new();
    private readonly TextBlock resourceLine = Label("", 15, "#F0E9CC");
    private readonly TextBlock skillLine = Label("", 13, "#A7CFBE");
    private readonly TextBlock fightLine = Label("", 13, "#FFD597");
    private readonly TextBlock hintLine = Label("", 12, "#E8F3EF");
    private readonly ModelVisual3D creatureVisual = new();
    private readonly ModelVisual3D spellVisual = new();
    private readonly ModelVisual3D dropVisual = new();
    private readonly ModelVisual3D weaponVisual = new();
    private readonly Model3D beast = Briarback(false);
    private readonly Model3D chargingBeast = Briarback(true);
    private readonly Model3D firebolt = FireboltModel();
    private readonly Model3D cache = CacheModel();
    private readonly Model3D sword = SwordModel();

    private const double MaxHealth = 100;
    private const double MaxMana = 70;
    private const double MaxStamina = 100;
    private static readonly Point3D Camp = new(2.5, 0.5, 9.5);
    private Point3D creature;
    private Point3D hurtCache;
    private Point3D boltPosition;
    private Vector3D boltVelocity;
    private Vector3D lungeDirection;
    private EnemyState enemyState;
    private Spell selectedSpell;
    private Spell activeSpell;
    private double health, mana, stamina;
    private double creatureHealth, stateTime, creatureClock;
    private double castTime, attackTime, dodgeTime, boltLife;
    private int embers, petals, swordsmanship, magery, gold, cachedGold, bankedGold, mendScrolls;
    private bool combatReady, buildMode, mendLearned, creatureLoot, droppedPack, captureEncounter;
    private string combatMessage = "";
    private bool CombatEnabled => combatReady && !networked;

    private void StartEncounter(bool enabled)
    {
        HideEncounter();
        combatReady = enabled && !networked;
        buildMode = false;
        if (!CombatEnabled)
            return;

        health = MaxHealth;
        mana = MaxMana;
        stamina = MaxStamina;
        embers = 4;
        petals = 1;
        swordsmanship = magery = gold = cachedGold = bankedGold = mendScrolls = 0;
        mendLearned = creatureLoot = droppedPack = false;
        selectedSpell = Spell.Firebolt;
        attackTime = castTime = dodgeTime = boltLife = 0;
        SpawnBriarback();
        LoadProgress();
        if (combatHud.Child is null)
        {
            var lines = new StackPanel();
            foreach (var line in new[] { resourceLine, skillLine, fightLine, hintLine })
                lines.Children.Add(line);
            combatHud.Child = lines;
        }
        combatHud.Visibility = Visibility.Visible;
        encounterVisual.Children.Add(creatureVisual);
        encounterVisual.Children.Add(spellVisual);
        encounterVisual.Children.Add(dropVisual);
        encounterVisual.Children.Add(weaponVisual);
        combatMessage = "Hunt the Briarback in the meadow.";
        DrawEncounter();
        UpdateCombatHud();
    }

    private void HideEncounter()
    {
        SaveProgress();
        combatReady = false;
        buildMode = false;
        dodgeTime = 0;
        combatHud.Visibility = Visibility.Collapsed;
        encounterVisual.Children.Clear();
    }

    private void SpawnBriarback()
    {
        creature = new Point3D(2.5, GroundAt(2.5, 4.25), 4.25);
        creatureHealth = 62;
        enemyState = EnemyState.Stalking;
        creatureClock = stateTime = 0;
    }

    private void SelectSpell(Spell spell)
    {
        if (spell == Spell.Mend && !mendLearned)
        {
            combatMessage = "Find a Mend scroll to learn it.";
        }
        else
        {
            selectedSpell = spell;
            combatMessage = spell == Spell.Firebolt ? "Firebolt selected." : "Mend selected.";
        }
        UpdateCombatHud();
    }

    private void Dodge()
    {
        if (dodgeTime > 0 || stamina < 28)
            return;
        stamina -= 28;
        castTime = 0;
        dodgeTime = 0.25;
        combatMessage = "Dodge";
    }

    private void Swing()
    {
        if (attackTime > 0 || castTime > 0 || stamina < 12)
            return;

        PlayCue(AudioCue.Strike);
        stamina -= 12;
        attackTime = 0.46;
        if (creatureHealth > 0 && CanAimAtCreature(2.45, 0.53))
        {
            TrainSpellOrSword(spell: false);
            DamageCreature(17 + swordsmanship);
            combatMessage = "Sword hit.";
            SaveProgress();
        }
        else
        {
            combatMessage = "Sword swing missed.";
        }
        UpdateCombatHud();
    }

    private Point3D CombatEye() => position + new Vector3D(0, crouching ? PlayerPose.CrouchingEyeHeight : PlayerPose.StandingEyeHeight, 0);

    private bool CanAimAtCreature(double range, double minimumDot)
    {
        var aim = creature + new Vector3D(0, 0.65, 0) - CombatEye();
        if (aim.Length > range || aim.Length < 0.01)
            return false;
        aim.Normalize();
        return Vector3D.DotProduct(aim, LookDirection()) >= minimumDot;
    }

    private void BeginCast()
    {
        if (castTime > 0 || attackTime > 0 || dodgeTime > 0)
            return;

        var fire = selectedSpell == Spell.Firebolt;
        if ((fire ? embers : petals) <= 0 || mana < (fire ? 18 : 23))
        {
            combatMessage = fire ? "Firebolt requires 18 mana and an ember." : "Mend requires 23 mana and a petal.";
            UpdateCombatHud();
            return;
        }

        PlayCue(AudioCue.Spell);
        activeSpell = selectedSpell;
        castTime = fire ? 0.42 : 0.65;
        combatMessage = fire ? "Casting Firebolt..." : "Casting Mend...";
        UpdateCombatHud();
    }

    private void CompleteCast()
    {
        TrainSpellOrSword(spell: true);
        if (activeSpell == Spell.Mend)
        {
            mana -= 23;
            petals--;
            health = Math.Min(MaxHealth, health + 35);
            combatMessage = "Mend restored health.";
            SaveProgress();
            return;
        }

        mana -= 18;
        embers--;
        boltPosition = CombatEye() + LookDirection() * 0.25;
        boltVelocity = LookDirection() * 14;
        boltLife = 0.92;
        combatMessage = "Firebolt cast.";
        SaveProgress();
    }

    private void DamageCreature(double damage)
    {
        creatureHealth = Math.Max(0, creatureHealth - damage);
        ConfirmHit(creatureHealth == 0);
        var retreat = creature - position;
        retreat.Y = 0;
        if (retreat.LengthSquared > 0.001)
        {
            retreat.Normalize();
            MoveCreature(retreat * 0.32);
        }
        if (creatureHealth == 0)
            creatureLoot = true;
    }

    private void InteractEncounter()
    {
        if (creatureLoot && (creature - position).Length < 2.6)
        {
            creatureLoot = false;
            embers += 2;
            petals++;
            gold += 8;
            if (!mendLearned)
            {
                mendScrolls++;
                combatMessage = "Briarback loot: 8 gold, reagents, and a Mend scroll. Press I to learn it.";
            }
            else
            {
                combatMessage = "Briarback loot: 8 gold and reagents.";
            }
            stateTime = 6;
        }
        else if (droppedPack && (hurtCache - position).Length < 2.3)
        {
            droppedPack = false;
            gold += cachedGold;
            cachedGold = 0;
            combatMessage = "Recovered your dropped gold.";
        }
        else if ((Camp - position).Length < 2)
        {
            embers = Math.Max(embers, 4);
            petals = Math.Max(petals, 1);
            combatMessage = "Restocked reagents at camp.";
        }
        else
        {
            combatMessage = "Move closer to the camp or to a dropped cache.";
        }
        SaveProgress();
        UpdateCombatHud();
    }

    private void SimulateEncounter(double dt)
    {
        if (!CombatEnabled)
            return;

        creatureClock += dt;
        attackTime = Math.Max(0, attackTime - dt);
        dodgeTime = Math.Max(0, dodgeTime - dt);
        mana = Math.Min(MaxMana, mana + dt * 5);
        stamina = Math.Min(MaxStamina, stamina + dt * (dodgeTime > 0 ? 0 : 19));
        if (castTime > 0)
        {
            castTime -= dt;
            if (castTime <= 0)
                CompleteCast();
        }

        if (boltLife > 0)
        {
            boltLife -= dt;
            var next = boltPosition + boltVelocity * dt;
            if (creatureHealth > 0 && SegmentDistance(creature + new Vector3D(0, 0.70, 0), boltPosition, next) < 0.82)
            {
                boltLife = 0;
                DamageCreature(24 + magery);
                combatMessage = "Firebolt hit the Briarback.";
            }
            else
            {
                boltPosition = next;
                if (boltPosition.Y <= TerrainHeight(boltPosition.X, boltPosition.Z))
                    boltLife = 0;
            }
        }

        if (creatureHealth > 0)
            UpdateCreature(dt);
        else if (!creatureLoot && (stateTime -= dt) <= 0)
            SpawnBriarback();

        DrawEncounter();
        UpdateCombatHud();
    }

    private static double SegmentDistance(Point3D target, Point3D first, Point3D last)
    {
        var segment = last - first;
        if (segment.LengthSquared < 0.0001)
            return (target - first).Length;
        var parameter = Math.Clamp(Vector3D.DotProduct(target - first, segment) / segment.LengthSquared, 0, 1);
        return (target - (first + segment * parameter)).Length;
    }

    private void UpdateCreature(double dt)
    {
        var toPlayer = new Vector3D(position.X - creature.X, 0, position.Z - creature.Z);
        var distance = toPlayer.Length;
        if (distance > 0.01)
            toPlayer.Normalize();

        stateTime -= dt;
        switch (enemyState)
        {
            case EnemyState.Stalking when distance < 2.25:
                enemyState = EnemyState.Windup;
                stateTime = 0.73;
                lungeDirection = toPlayer;
                break;
            case EnemyState.Stalking when distance < 7.5:
                MoveCreature(toPlayer * dt * 1.50);
                break;
            case EnemyState.Windup when stateTime <= 0:
                enemyState = EnemyState.Lunge;
                stateTime = 0.23;
                break;
            case EnemyState.Lunge:
                MoveCreature(lungeDirection * dt * 6.3);
                if ((creature - position).Length < 1.35)
                {
                    if (dodgeTime <= 0)
                        TakeHit();
                    stateTime = 0;
                }

                if (stateTime <= 0)
                {
                    enemyState = EnemyState.Recover;
                    stateTime = 1.05;
                }
                break;
            case EnemyState.Recover when stateTime <= 0:
                enemyState = EnemyState.Stalking;
                break;
        }
    }

    private void MoveCreature(Vector3D delta)
    {
        var next = creature + delta;
        if (!InShelter(next.X, next.Z))
            creature = new Point3D(next.X, GroundAt(next.X, next.Z), next.Z);
    }

    private void TakeHit()
    {
        if (castTime > 0)
        {
            castTime = 0;
            combatMessage = "Briarback interrupted your spell.";
        }
        else
        {
            combatMessage = "Briarback hit. Watch for the orange windup.";
        }

        ShowHurt();
        health -= 26;
        if (health > 0)
            return;

        if (gold > 0)
        {
            droppedPack = true;
            cachedGold += gold;
            hurtCache = position;
            gold = 0;
        }
        health = MaxHealth;
        mana = MaxMana;
        stamina = MaxStamina;
        attackTime = dodgeTime = boltLife = 0;
        verticalSpeed = 0;
        grounded = true;
        position = new Point3D(Camp.X, GroundAt(Camp.X, Camp.Z), Camp.Z);
        SpawnBriarback();
        SaveProgress();
        combatMessage = droppedPack ? "You fell. Recover your gold cache with E." : "You fell and returned to camp. E restocks supplies.";
    }

    private void DrawEncounter()
    {
        creatureVisual.Content = creatureHealth <= 0 ? null
            : enemyState == EnemyState.Windup ? chargingBeast : beast;
        if (creatureHealth > 0)
        {
            var focus = enemyState is EnemyState.Windup or EnemyState.Lunge
                ? lungeDirection
                : position - creature;
            var angle = Math.Atan2(focus.X, focus.Z) * 180 / Math.PI;
            var bob = enemyState == EnemyState.Stalking ? Math.Abs(Math.Sin(creatureClock * 8)) * 0.09 : 0;
            creatureVisual.Transform = Located(creature + new Vector3D(0, bob, 0), angle);
        }

        spellVisual.Content = boltLife > 0 ? firebolt : null;
        spellVisual.Transform = new TranslateTransform3D(boltPosition.X, boltPosition.Y, boltPosition.Z);
        dropVisual.Content = creatureLoot || droppedPack ? cache : null;
        var drop = creatureLoot ? creature : hurtCache;
        dropVisual.Transform = Located(drop, creatureClock * 38);

        weaponVisual.Content = !buildMode && !thirdPerson ? sword : null;
        if (weaponVisual.Content is not null)
        {
            var swing = attackTime > 0 ? Math.Sin(attackTime / 0.46 * Math.PI) : 0;
            weaponVisual.Transform = FirstPersonGrip(weaponVisual.Content, swing, attackTime, encounterGrip);
        }
    }

    private static Transform3D Located(Point3D location, double yaw, double scale = 1)
    {
        var transform = new Transform3DGroup();
        if (scale != 1)
            transform.Children.Add(new ScaleTransform3D(scale, scale, scale));
        transform.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), yaw)));
        transform.Children.Add(new TranslateTransform3D(location.X, location.Y, location.Z));
        return transform;
    }

    private void UpdateCombatHud()
    {
        resourceLine.Text = $"HP {(int)health}/100   Mana {(int)mana}/70   Stamina {(int)stamina}/100";
        skillLine.Text = $"Swordsmanship {swordsmanship}   Magery {magery}   Gold {gold}";
        fightLine.Text = creatureHealth > 0
            ? $"Briarback {(int)creatureHealth}/62   {combatMessage}"
            : combatMessage + (creatureLoot ? "  E Loot" : "");
        hintLine.Text = buildMode
            ? "BUILD   Left break  •  Right place  •  B Combat"
            : $"1 Firebolt [{embers}]   2 Mend [{(mendLearned ? petals.ToString() : "locked")}]   R Dodge   E Use   B Build";
    }

    private void CaptureCombatFrame(int frame)
    {
        if (frame == 8)
        {
            StartPlay(false);
            yaw = Math.PI;
            pitch = -0.19;
        }
        if (!playing)
        {
            View(frame / 8.0);
            return;
        }

        if (frame is 13 or 30)
        {
            var aim = creature + new Vector3D(0, 0.7, 0) - CombatEye();
            yaw = Math.Atan2(aim.X, aim.Z);
            pitch = Math.Atan2(aim.Y, Math.Sqrt(aim.X * aim.X + aim.Z * aim.Z));
            BeginCast();
        }
        if (frame == 40)
            Dodge();
        if (frame == 53)
            ToggleCamera();
        if (frame is 47 or 55)
        {
            var direction = creature - position;
            if (direction.Length > 2)
            {
                position = creature - new Vector3D(0, 0, -1.42);
                position.Y = GroundAt(position.X, position.Z);
            }
            yaw = Math.Atan2(creature.X - position.X, creature.Z - position.Z);
            Swing();
        }
        if (frame == 59)
        {
            if (!creatureLoot)
                throw new InvalidOperationException("Combat capture did not defeat the Briarback.");
            InteractEncounter();
            LearnMend();
            if (!mendLearned || swordsmanship == 0 || magery == 0)
                throw new InvalidOperationException("Combat capture did not earn its expected progression.");
            SelectSpell(Spell.Mend);
        }
        if (frame == 66)
            BeginCast();

        for (var tick = 0; tick < 5; tick++)
        {
            var moving = frame is >= 34 and <= 39;
            Step(moving ? 1 : 0, frame is >= 40 and <= 42 ? 1 : 0,
                dodgeTime > 0 ? 10.5 : 2.8, 0.025);
            SimulateEncounter(0.025);
        }
        ViewPlayer();
    }
}
