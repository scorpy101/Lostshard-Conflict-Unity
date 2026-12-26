using System.Numerics;
using Lostshard.Protocol;

internal sealed partial class PresenceRoster
{
    private readonly Wildlife[] wildlife = CreateWildlife(construction);
    private static Wildlife[] CreateWildlife(ConstructionStore store)
    {
        List<Wildlife> population =
        [
        new(0, CreatureKind.Briarback, HuntRules.MeadowBriarX, HuntRules.MeadowBriarZ),
        new(1, CreatureKind.Briarback, -85.5f, 24.3f),
        new(2, CreatureKind.Emberwisp, HuntRules.AshWispX, HuntRules.AshWispZ),
        new(3, CreatureKind.Emberwisp, 63.0f, -37.0f),
        new(4, CreatureKind.MeadowHare, -6.5f, 5.6f),
        new(5, CreatureKind.MeadowHare, -19.5f, -3.1f),
        new(6, CreatureKind.MeadowHare, 44.8f, -13.3f),
        new(7, CreatureKind.Fieldhen, -4.5f, 8.7f),
        new(8, CreatureKind.Fieldhen, 12.0f, 15.6f),
        new(9, CreatureKind.Cragwolf, -26.0f, -13.5f),
        new(10, CreatureKind.Cragwolf, 38.5f, -39.5f),
            .. RegionalWildlife(store.Wilderness)
        ];
        population.AddRange(AdditionalWildlife(store, population));
        return [.. population];
    }
    private long lastWildlifeTick;
    private byte skyPhase = Daylight.Noon;

    private static IEnumerable<Wildlife> RegionalWildlife(WildernessLayout layout)
    {
        var random = new Random(unchecked(8024 + layout.Generation.Seed * 197));
        var uncutForest = new Dictionary<ushort, TreeState>();
        byte id = 11;
        foreach (var ruin in layout.Ruins.ToArray())
        {
            var (x, z) = ruin.LocalToWorld(0, 2.65);
            yield return new Wildlife(ruin.GuardianId, ruin.Id % 2 == 0 ? CreatureKind.Cragwolf : CreatureKind.Emberwisp,
                (float)x, (float)z);
        }
        for (var z = -121; z <= 121; z += 34)
        for (var x = -121; x <= 121; x += 34)
        {
            Add(CreatureKind.MeadowHare, CreatureKind.Fieldhen, false, out var animal);
            if (animal is not null)
                yield return animal;
            Add(CreatureKind.Cragwolf, CreatureKind.Emberwisp, true, out var monster);
            if (monster is not null)
                yield return monster;

            void Add(CreatureKind west, CreatureKind east, bool night, out Wildlife? spawn)
            {
                spawn = null;
                for (var attempt = 0; attempt < 12; attempt++)
                {
                    var px = x + random.Next(-13, 14) + 0.5f;
                    var pz = z + random.Next(-13, 14) + 0.5f;
                    var height = WorldTerrain.GroundAt(px, pz);
                    if (height < 0 || TownLayout.Reserved(px, pz, 1.0) ||
                        layout.Reserved(px, pz, 2.0) ||
                        TownLayout.SolidStructure(px, height + 0.65, pz, 0.4) ||
                        ForestRules.BlocksBody(px, height, pz, uncutForest))
                        continue;
                    spawn = new Wildlife(id++, px < 0 ? west : east, px, pz, night);
                    return;
                }
            }
        }
    }

    private static IEnumerable<Wildlife> AdditionalWildlife(ConstructionStore store, IReadOnlyList<Wildlife> existing)
    {
        // Preserve every old spawn/guardian ID; 240-255 belong to player companions.
        var random = new Random(unchecked(17024 + store.Wilderness.Generation.Seed * 197));
        var homes = existing.Select(mob => mob.Home).ToList();
        byte id = 184;
        foreach (var kind in new[] { CreatureKind.MeadowHare, CreatureKind.Fieldhen, CreatureKind.MeadowHare,
                     CreatureKind.Fieldhen, CreatureKind.MeadowHare, CreatureKind.Fieldhen })
            if (Place(kind, 19, 19, 12, out var animal)) yield return animal!;
        foreach (var (x, z) in new[] { (2.5f, -18f), (-96f, 44f), (103f, 44f), (2.5f, 132f) })
        foreach (var kind in Enum.GetValues<CreatureKind>())
            if (Place(kind, x, z, 14, out var mob)) yield return mob!;
        CreatureKind[] mix = [CreatureKind.MeadowHare, CreatureKind.Fieldhen, CreatureKind.MeadowHare,
            CreatureKind.Briarback, CreatureKind.Fieldhen, CreatureKind.Cragwolf, CreatureKind.MeadowHare,
            CreatureKind.Emberwisp, CreatureKind.Fieldhen, CreatureKind.Briarback];
        var cells = (from z in Enumerable.Range(0, 13) from x in Enumerable.Range(0, 13)
                     select (X: -126f + x * 21, Z: -126f + z * 21)).OrderBy(_ => random.Next()).ToArray();
        foreach (var cell in cells)
        {
            if (id >= 240) yield break;
            if (Place(mix[(id - 184) % mix.Length], cell.X, cell.Z, 8, out var mob)) yield return mob!;
        }

        bool Place(CreatureKind kind, float x, float z, int jitter, out Wildlife? mob)
        {
            mob = null;
            for (int attempt = 0; attempt < 64; attempt++)
            {
                var px = x + random.Next(-jitter, jitter + 1) + .5f;
                var pz = z + random.Next(-jitter, jitter + 1) + .5f;
                if (Math.Abs(px) > 138 || Math.Abs(pz) > 138 || WorldTerrain.GroundAt(px, pz) < 0 ||
                    (!HuntRules.IsPassive(kind) && TownLayout.Reserved(px, pz, 7)) ||
                    store.Wilderness.Reserved(px, pz, 2) || !store.WildlifeHomeClear(px, pz) ||
                    homes.Any(home => Vector2.DistanceSquared(new(home.X, home.Z), new(px, pz)) < 25)) continue;
                mob = new Wildlife(id++, kind, px, pz); // Added mixed populations stay visible by day too.
                homes.Add(mob.Home);
                return true;
            }
            return false;
        }
    }

    private void ApplyHuntIntent(Fighter fighter, CombatIntent intent, long now)
    {
        if (intent == CombatIntent.RecoverRuinRelic)
        {
            fighter.Notice = RecoverRuinRelic(fighter);
            return;
        }
        if (intent == CombatIntent.LootCreature)
        {
            var fallen = NearbyLoot(fighter);
            if (fallen is null)
            {
                fighter.Notice = CombatNotice.CreatureLootMissing;
                return;
            }

            fighter.Notice = construction.RewardHunt(fighter.PublicId, fallen.Kind, fallen.LightScroll);
            if (fighter.Notice is CombatNotice.LootedCreature or CombatNotice.ContractReady)
            {
                fallen.Mode = CreatureMode.Hidden;
                fallen.TransitionAt = now + 35_000;
            }
            return;
        }
        if (intent == CombatIntent.LearnMend)
        {
            fighter.Notice = construction.LearnMend(fighter.PublicId);
            return;
        }

        var hunt = construction.ReadHunt(fighter.PublicId, false);
        if (!hunt.KnowsMend)
            fighter.Notice = CombatNotice.MendLocked;
        else if (hunt.Petals == 0)
            fighter.Notice = CombatNotice.NeedPetal;
        else if (fighter.Mana < 23)
            fighter.Notice = CombatNotice.NeedMana;
        else
        {
            fighter.Mending = true;
            fighter.CastAt = now + 610;
            fighter.Notice = CombatNotice.MendCast;
        }
    }

    private byte ClearedRuins()
    {
        byte mask = 0;
        foreach (var mob in wildlife)
            if (mob.Id is >= 180 and <= 183 && mob.Health == 0)
                mask |= (byte)(1 << (mob.Id - 180));
        return mask;
    }

    private CombatNotice RecoverRuinRelic(Fighter fighter)
    {
        if (construction.Wilderness.RelicWithinReach(Location(fighter.Pose)) is not { } ruin)
            return CombatNotice.RuinRelicUnreachable;
        var relic = ruin.Relic;
        var eye = CombatAim.Eye(fighter.Pose);
        var delta = new Vector3(relic.X, relic.Y, relic.Z) - eye;
        var distance = delta.Length();
        if (distance > 0.06f && construction.BlocksSight(eye, delta / distance, distance - 0.03f))
            return CombatNotice.RuinRelicUnreachable;
        return construction.RewardRuin(fighter.PublicId, ruin, (ClearedRuins() & (1 << ruin.Id)) == 0);
    }

    private CreaturePose[] VisibleWildlife(Fighter fighter) => wildlife
        .Where(mob => mob.Mode != CreatureMode.Hidden && Vector3.DistanceSquared(mob.Location, Position(fighter.Pose)) <= 64 * 64)
        .Select(mob => new CreaturePose(mob.Id, mob.Kind, mob.Mode, (byte)mob.Health,
            mob.Location.X, mob.Location.Y, mob.Location.Z, mob.Yaw))
        .Concat(players.Values.Where(owner => owner.Companion is not null && owner.Health > 0 &&
                Vector3.DistanceSquared(owner.CompanionPosition, Position(fighter.Pose)) <= 64 * 64)
            .Select(owner => new CreaturePose(owner.CompanionId, owner.Companion!.Value,
                owner.CompanionMoving ? CreatureMode.Following : CreatureMode.Companion,
                HuntRules.MaxHealth(owner.Companion.Value), owner.CompanionPosition.X,
                owner.CompanionPosition.Y, owner.CompanionPosition.Z, owner.CompanionYaw)))
        .OrderBy(pose => Vector3.DistanceSquared(new Vector3(pose.X, pose.Y, pose.Z), Position(fighter.Pose)))
        .Take(HuntRules.MaxCreatures).ToArray();

    private Wildlife? NearbyLoot(Fighter fighter) => wildlife
        .Where(mob => mob.Mode == CreatureMode.Dropped &&
            Vector3.DistanceSquared(mob.Location, Position(fighter.Pose)) <= HuntRules.LootRadius * HuntRules.LootRadius)
        .OrderBy(mob => Vector3.DistanceSquared(mob.Location, Position(fighter.Pose))).FirstOrDefault();

    private bool TryHitWildlife(Fighter fighter, Vector3 origin, Vector3 forward, float distance,
        float tolerance, int damage, long now)
    {
        Wildlife? selected = null;
        foreach (var mob in wildlife)
        {
            if (mob.Health <= 0)
                continue;
            var along = CombatAim.HitWildlife(origin, forward, mob.Location, mob.Kind, tolerance);
            if (along >= distance ||
                construction.BlocksSight(origin, forward, along))
                continue;
            selected = mob;
            distance = along;
        }
        if (selected is null)
            return false;

        selected.Health = Math.Max(0, selected.Health - damage);
        var push = selected.Location - origin;
        push.Y = 0;
        if (push.LengthSquared() < .001f) push = new Vector3(forward.X, 0, forward.Z);
        if (push.LengthSquared() < .001f) push = Vector3.UnitZ;
        if (push.LengthSquared() > 0.001f)
        {
            selected.Recoil = Vector3.Normalize(push) * 4.0f;
            selected.StaggerUntil = now + 320;
            MoveWildlife(selected,selected.Recoil*.10f);
        }
        if (selected.Health == 0)
        {
            selected.Mode = CreatureMode.Dropped;
            selected.LightScroll = selected.Kind == CreatureKind.Fieldhen && Random.Shared.Next(10) < 3;
            selected.TransitionAt = now + 60_000;
            fighter.Notice = CombatNotice.CreatureDefeated;
        }
        else
        {
            selected.AlertUntil = now + 7000;
            fighter.Notice = CombatNotice.CreatureHit;
        }
        return true;
    }

    private void TickWildlife(long now)
    {
        var elapsed = Math.Clamp((now - lastWildlifeTick) / 1000f, 0, 0.25f);
        if (elapsed < 0.035f)
            return;
        lastWildlifeTick = now;
        skyPhase = Daylight.Phase(DateTimeOffset.UtcNow);
        var night = Daylight.IsNight(skyPhase);
        Span<Vector3> observers = stackalloc Vector3[PresenceWire.MaxPlayers];
        var observerCount = 0;
        foreach (var fighter in players.Values)
            if (now - fighter.Received <= 2500 && fighter.Health > 0 && observerCount < observers.Length)
                observers[observerCount++] = Position(fighter.Pose);
        foreach (var mob in wildlife)
        {
            if (mob.AtNight && mob.Mode != CreatureMode.Dropped)
            {
                if (!night)
                {
                    mob.Health = 0;
                    mob.Mode = CreatureMode.Hidden;
                    continue;
                }
                if (mob.Mode == CreatureMode.Hidden && now >= mob.TransitionAt)
                    mob.Reset();
            }
            var nearby = NearObserver(mob.Location, observers[..observerCount]);
            if (nearby && now < mob.StaggerUntil)
            {
                MoveWildlife(mob, mob.Recoil * Math.Min(elapsed, 0.10f));
                mob.Recoil *= MathF.Exp(-6 * elapsed);
                continue;
            }
            if (mob.Health <= 0)
            {
                if (now >= mob.TransitionAt)
                    mob.Reset();
                continue;
            }
            if (nearby)
                UpdateWildlife(mob, now, elapsed);
        }
    }

    private static bool NearObserver(Vector3 position, ReadOnlySpan<Vector3> observers)
    {
        foreach (var observer in observers)
            if (Vector3.DistanceSquared(position, observer) <= 70 * 70)
                return true;
        return false;
    }

    private void UpdateWildlife(Wildlife mob, long now, float dt)
    {
        if (RetreatFromScreech(mob, now, dt))
            return;
        if (mob.Mode == CreatureMode.Windup && now < mob.TransitionAt)
            return;
        if (mob.Mode == CreatureMode.Windup)
        {
            mob.Mode = CreatureMode.Strike;
            mob.TransitionAt = now + (mob.Kind == CreatureKind.Emberwisp ? 180 : 260);

        }
        if (mob.Mode == CreatureMode.Strike)
        {
            if (!HuntRules.IsPassive(mob.Kind))
            {
                var wolf = mob.Kind == CreatureKind.Cragwolf;
                MoveWildlife(mob, mob.Aim * ((wolf ? 6.0f : 5.4f) * dt));
                if (ResolveWildStrike(mob, wolf ? 1.49f : 1.36f, wolf ? 0.63f : 0.71f, wolf ? 17 : 24, now))
                    mob.TransitionAt = now;
            }
            if (now >= mob.TransitionAt)
            {
                mob.Mode = CreatureMode.Recover;
                mob.TransitionAt = now + 1100;
            }
            return;
        }
        if (mob.Mode == CreatureMode.Recover && now < mob.TransitionAt)
            return;

        var target = FindWildTarget(mob, now);
        if (target is null)
        {
            var home = mob.Home;
            var angle=now/4700f+mob.Id*2.37f;
            var radius=mob.Kind==CreatureKind.Fieldhen?1.1f:mob.Kind==CreatureKind.MeadowHare?1.7f:2.2f;
            home+=new Vector3(MathF.Cos(angle)*radius,0,MathF.Sin(angle*.79f)*radius*.8f);
            var back = home - mob.Location;
            back.Y = 0;
            mob.Mode = back.LengthSquared() > 0.20f ? CreatureMode.Moving : CreatureMode.Idle;
            if (mob.Mode == CreatureMode.Moving)
                StepWildlife(mob, back, HuntRules.IsPassive(mob.Kind) ? .85f : .95f, dt);
            return;
        }

        var toPlayer = Position(target.Pose) - mob.Location;
        var horizontal = new Vector3(toPlayer.X, 0, toPlayer.Z);
        var distance = horizontal.Length();
        if (distance <= 0.04f)
            horizontal = Vector3.UnitZ;

        if (HuntRules.IsPassive(mob.Kind))
        {
            if ((target.Pose.Flags & PlayerPose.Crouching) != 0 && target.Pose.Held == EquipmentLook.Berries)
            {
                mob.Mode = CreatureMode.Idle;
                mob.Yaw = MathF.Atan2(horizontal.X, horizontal.Z);
                return;
            }
            var retreat = -horizontal;
            if (Vector3.DistanceSquared(mob.Location, mob.Home) > 100)
                retreat = new Vector3(-horizontal.Z, 0, horizontal.X);
            mob.Mode = CreatureMode.Moving;
            StepWildlife(mob, retreat, mob.Kind == CreatureKind.Fieldhen ? 2.35f : 3.6f, dt);
            return;
        }

        var zombie = mob.Kind == CreatureKind.Emberwisp;
        if (distance < 2.25f && HasWildLine(mob, target))
        {
            mob.Mode = CreatureMode.Windup;
            mob.TransitionAt = now + (zombie ? 950 : mob.Kind == CreatureKind.Cragwolf ? 510 : 720);
            mob.Aim = Vector3.Normalize(horizontal);
            mob.Yaw = MathF.Atan2(horizontal.X, horizontal.Z);
            return;
        }
        mob.Mode = CreatureMode.Moving;
        StepWildlife(mob, horizontal, zombie ? 1.05f : mob.Kind == CreatureKind.Cragwolf ? 2.35f : 1.7f, dt);
    }

    private Fighter? FindWildTarget(Wildlife mob, long now)
    {
        var reach = HuntRules.IsPassive(mob.Kind) ? (mob.Kind == CreatureKind.Fieldhen ? 2.8f : 4.1f) :
            mob.Kind == CreatureKind.Emberwisp ? 10f : mob.AlertUntil > now ? 9.4f : 7f;
        Fighter? chosen = null;
        var nearest = reach * reach;
        foreach (var fighter in players.Values)
        {
            if (fighter.Health <= 0 || fighter.Respawn != RespawnSite.None || fighter.Sparring ||
                TownLayout.InBlue(fighter.Pose.X, fighter.Pose.Z) || TownLayout.InAsh(fighter.Pose.X, fighter.Pose.Z))
                continue;
            var delta = Position(fighter.Pose) - mob.Location;
            if (Math.Abs(delta.Y) > 2.6 || delta.LengthSquared() >= nearest ||
                Vector3.DistanceSquared(Position(fighter.Pose), mob.Home) > 14 * 14 ||
                !HasWildLine(mob, fighter))
                continue;
            chosen = fighter;
            nearest = delta.LengthSquared();
        }
        return chosen;
    }

    private bool HasWildLine(Wildlife mob, Fighter fighter)
    {
        var origin = mob.Location + Vector3.UnitY * mob.AimHeight;
        var delta = Position(fighter.Pose) + Vector3.UnitY * 0.95f - origin;
        var distance = delta.Length();
        return distance > 0.06f && !construction.BlocksSight(origin, delta / distance, distance);
    }

    private bool ResolveWildStrike(Wildlife mob, float reach, float tolerance, int damage, long now)
    {
        Fighter? nearest = null;
        var best = reach;
        var from = mob.Location + Vector3.UnitY * mob.AimHeight;
        foreach (var fighter in players.Values)
        {
            if (fighter.Health <= 0 || fighter.Respawn != RespawnSite.None || fighter.Sparring ||
                fighter.DodgingUntil > now)
                continue;
            var delta = Position(fighter.Pose) + Vector3.UnitY * 0.95f - from;
            var distance = Vector3.Dot(delta, mob.Aim);
            if (distance < -0.35f || distance >= best ||
                (delta - distance * mob.Aim).Length() > tolerance ||
                construction.BlocksSight(from, mob.Aim, Math.Max(0, distance)))
                continue;
            nearest = fighter;
            best = distance;
        }
        if (nearest is null)
            return false;
        if (construction.ReadArmor(nearest.PublicId) == ArmorState.Worn)
            damage = SurvivalRules.MitigatePhysicalDamage(damage);
        Hurt(nearest, now, damage, CombatNotice.CreatureAttack, dropBelongings: true, mob.Location);
        return true;
    }

    private void Hurt(Fighter fighter, long now, int damage, CombatNotice notice, bool dropBelongings, Vector3? source = null)
    {
        if (fighter.Creative)
            return;
        fighter.ImpactSequence = (byte)((fighter.ImpactSequence + 1) & 31);
        fighter.Health = Math.Max(0, fighter.Health - damage);
        fighter.Notice = fighter.Recall is not null || fighter.Rally is not null ? CombatNotice.RecallInterrupted
            : fighter.CastAt > 0 ? CombatNotice.Interrupted : notice;
        fighter.CastAt = 0;
        fighter.Mending = false;
        fighter.Recall = null;
        fighter.Rally = null;
        if (fighter.Health <= 0)
            Defeat(fighter, now, CombatNotice.Down, dropBelongings);
        else if (source is { } origin && fighter.Relocation is null)
        {
            var direction = Position(fighter.Pose) - origin;
            if (direction.X * direction.X + direction.Z * direction.Z < .001f)
                direction = new Vector3(-MathF.Sin(fighter.Pose.Yaw), 0, -MathF.Cos(fighter.Pose.Yaw));
            if (construction.KnockbackLanding(fighter.Pose, direction, .65f) is { } pushed)
            {
                fighter.Relocation = pushed;
                fighter.Pose = fighter.Pose with { X = pushed.X, Y = pushed.Y, Z = pushed.Z };
                fighter.DamageKnockback = true;
                fighter.KnockbackDelivered = false;
            }
        }
    }

    private void StepWildlife(Wildlife mob, Vector3 direction, float speed, float dt)
    {
        var length = direction.Length();
        if (length <= 0.001f)
            return;
        mob.Yaw = MathF.Atan2(direction.X, direction.Z);
        MoveWildlife(mob, direction * Math.Min(1, dt * speed / length));
    }

    private void MoveWildlife(Wildlife mob, Vector3 movement)
    {
        if(TryStep(movement))return;
        // Slide and steer around trunks/rocks instead of repeatedly pushing into the same obstacle.
        if(TryStep(new Vector3(movement.X,0,0))||TryStep(new Vector3(0,0,movement.Z)))return;
        var side=new Vector3(-movement.Z,0,movement.X);
        TryStep(movement*.35f+side*.9f);
        bool TryStep(Vector3 delta)
        {
            if(delta.LengthSquared()<.000001f)return false;
            var next=mob.Location+delta;next.Y=(float)WorldTerrain.GroundAt(next.X,next.Z);
            if(next.Y<-.15f||Math.Abs(next.Y-mob.Location.Y)>.76f)return false;
            if(!HuntRules.IsPassive(mob.Kind)&&(TownLayout.InBlue(next.X,next.Z)||TownLayout.InAsh(next.X,next.Z)))return false;
            var currentEye=mob.Location+Vector3.UnitY*.55f;var line=next+Vector3.UnitY*.55f-currentEye;var distance=line.Length();
            if(construction.BlocksSight(currentEye,line/distance,distance+.25f))return false;
            mob.Location=next;return true;
        }
    }

    private sealed class Wildlife(byte id, CreatureKind kind, float x, float z, bool atNight = false)
    {
        public byte Id { get; } = id;
        public CreatureKind Kind { get; } = kind;
        public bool AtNight { get; } = atNight;
        public Vector3 Home { get; } = new(x, (float)WorldTerrain.GroundAt(x, z), z);
        public Vector3 Location = new(x, (float)WorldTerrain.GroundAt(x, z), z);
        public CreatureMode Mode;
        public bool LightScroll;
        public int Health = HuntRules.MaxHealth(kind);
        public long TransitionAt, AlertUntil, StaggerUntil;
        public Vector3 Recoil;
        public float Yaw;
        public Vector3 Aim = Vector3.UnitZ;
        public float AimHeight => HuntRules.AimHeight(Kind);

        public void Reset()
        {
            Location = Home;
            Health = HuntRules.MaxHealth(Kind);
            Mode = CreatureMode.Idle;
            TransitionAt = AlertUntil = StaggerUntil = 0;
            Recoil = Vector3.Zero;
            LightScroll = false;
        }
    }
}
