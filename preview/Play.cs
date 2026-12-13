using System.Runtime.InteropServices;
using Lostshard.Protocol;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly Border playControls = new()
    {
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Bottom,
        Margin = new Thickness(0, 0, 0, 17),
        Padding = new Thickness(12, 5, 12, 5),
        CornerRadius = new CornerRadius(4),
        Background = Brush("#E017262B"),
        IsHitTestVisible = false,
        Child = Label("WASD Move  Space Jump  Shift Sprint  Ctrl Crouch  I Inventory  Enter Chat  / Commands  F5 Camera  Esc Menu", 14, "#E8F3EF")
    };

    private Point3D position;
    private double yaw;
    private double pitch;
    private double verticalSpeed;
    private bool playing;
    private bool thirdPerson;
    private bool frontCamera;
    private bool crouching;
    private bool swimming;
    private bool grounded;
    private Point3D? lastFooting;
    private bool mouseCentered;
    private CharacterRig? playerRig;
    private CharacterRig CreatePlayerRig() => Character(species, vividEffects: true, speciesParticles: true);
    private double animationTime;
    private double stridePhase;
    private Vector3D strideDirection = new(0, 0, 1);
    private double gait;
    private readonly ScaleTransform3D playerScale = new(PlayerPose.AvatarScale, PlayerPose.AvatarScale, PlayerPose.AvatarScale);
    private readonly AxisAngleRotation3D playerFacing = new(new Vector3D(0, 1, 0), 0);
    private readonly TranslateTransform3D playerTranslation = new();
    private Transform3DGroup? playerTransform;

    private void StartPlay(bool interactive)
    {
        playing = true;
        homeArtwork.Visibility = orbitHint.Visibility = Visibility.Collapsed;
        activeChunk = null;
        lastWorldHud = 0;
        viewport.Margin = new Thickness(0);
        RenderOptions.SetEdgeMode(viewport, options.SmoothEdges ? EdgeMode.Unspecified : EdgeMode.Aliased);
        renderedDaylight = -1;
        nextLightUpdate = 0;
        HidePause();
        thirdPerson = frontCamera = false;
        crouching = swimming = false;
        ClearCombatFeedback();
        grounded = true;
        lastFooting = null;
        mouseCentered = false;
        verticalSpeed = 0;
        position = new Point3D(2.5, TerrainHeight(2.5, 9.5), 9.5);
        if (networked)
            position = SpawnPoint(RespawnSite.Blue);
        yaw = networked ? 0 : Math.PI + 0.035;
        pitch = -0.04;
        playerRig = CreatePlayerRig();
        repeatingChop = repeatingMining = repeatingBreak = false;
        ClearBreakProgress();
        bareHand = HandMesh(species);
        animationTime = 0;
        inventoryOpen = false;
        openChest = null;
        chestBusy = false;
        inventoryPanel.Visibility = Visibility.Collapsed;
        aimMarker.Visibility = Visibility.Visible;
        saveConstruction = interactive && !networked;
        LoadConstruction();
        StartEncounter(interactive || captureEncounter);
        networkInfo.Visibility = networked ? Visibility.Visible : Visibility.Collapsed;
        stridePhase = 0;
        strideDirection = new Vector3D(0, 0, 1);
        gait = 0;
        scenery.Content = landscape;
        sidebar.Visibility = Visibility.Collapsed;
        playControls.Visibility = options.ShowControls ? Visibility.Visible : Visibility.Collapsed;
        SetHotbarSlot(activeSlot);
        if (interactive)
        {
            Cursor = Cursors.None;
            Keyboard.Focus(this);
        }
        ViewPlayer();
    }

    private void PlayKey(object sender, KeyEventArgs e)
    {
        if (e.IsRepeat)
            return;
        if (e.Key == Key.Escape)
        {
            e.Handled = HandleEscape();
            return;
        }
        if (commandOpen || settingsOpen || paused || !playing ||
            (inventoryOpen && Keyboard.FocusedElement is TextBox))
            return;

        if (inventoryOpen && (skillsOpen || operatorMenuOpen) && e.Key != Key.I)
            return;

        if (!inventoryOpen && e.Key >= Key.D1 && e.Key <= Key.D9)
        {
            SetHotbarSlot(e.Key - Key.D1);
            e.Handled = true;
            return;
        }

        switch (e.Key)
        {
            case Key.Enter when !inventoryOpen:
            case Key.Oem2 when !inventoryOpen:
                OpenCommand(e.Key == Key.Oem2);
                e.Handled = true;
                break;
            case Key.J when networked:
                ToggleClanSocial();
                break;
            case Key.N when networked:
                ToggleClan();
                break;
            case Key.F when networked && !inventoryOpen:
                QueueCombat(CombatIntent.HillClaim);
                break;
            case Key.K when networked:
                ToggleBank();
                break;
            case Key.C when networked:
                ToggleCrafting();
                break;
            case Key.G when !inventoryOpen && networked:
                QueueHarvest();
                break;
            case Key.H when !inventoryOpen && networked:
                QueueCombat(CombatIntent.EatBerries);
                break;
            case Key.V when networked:
                ToggleMarketMenu();
                break;
            case Key.T when networked:
                ToggleTravelMenu();
                break;
            case Key.L when networked && !inventoryOpen:
                ShowPlotBoundaries();
                break;
            case Key.M:
                ToggleWorldMap();
                break;
            case Key.I:
                ToggleInventory();
                break;
            case Key.F2 when networked && !inventoryOpen:
                starterGuideEnabled = !starterGuideEnabled;
                UpdateStarterGuide();
                SavePreferences();
                break;
            case Key.F3 when !inventoryOpen:
                ToggleCoordinates();
                e.Handled = true;
                break;
            case Key.Q when networked:
                DropCarriedItem(inventoryOpen ? pickedItem : quickSlots[activeSlot].Item,
                    stack: (Keyboard.Modifiers & ModifierKeys.Control) != 0);
                e.Handled = true;
                break;
            case Key.F5 when !inventoryOpen:
                ToggleCamera();
                break;
            case Key.B when !inventoryOpen:
                buildMode = !buildMode;
                if (CombatEnabled)
                    UpdateCombatHud();
                break;
            case Key.E when !inventoryOpen && networked:
                if (GateWithinReach)
                {
                    QueueCombat(CombatIntent.UseGate);
                    break;
                }
                if (PublicCrossing.At(HallPosition()).HasValue)
                {
                    QueueCombat(CombatIntent.UsePublicCrossing);
                    break;
                }
                if (UseAimedDoor() || UseAimedChest())
                    break;
                if (CanOfferBerries())
                {
                    QueueCombat(CombatIntent.TameAnimal);
                    break;
                }
                if (survivalStatus.NearCampfire && AimCampfire())
                {
                    ToggleCrafting();
                    break;
                }
                if (ChaosStairPrompt() is not null)
                {
                    QueueCombat(CombatIntent.UseChaosStair);
                    break;
                }
                var here = HallPosition();
                if (ChaosHall.Near(here, ChaosHall.MagicShop, 1.6f))
                {
                    ToggleMarketMenu();
                    break;
                }
                if (ChaosHall.Near(here, ChaosHall.Smith, 1.6f))
                {
                    ToggleCrafting();
                    break;
                }
                if (!huntStatus.LootInReach && !TimberInReach && bankStatus.Purse is null)
                {
                    if (bankStatus.AtBank)
                    {
                        ToggleBank();
                        break;
                    }
                    if (marketStatus.Kind is MarketKind.Hub or MarketKind.PlayerPlot ||
                        marketStatus.Kind == MarketKind.OwnPlot && (marketStatus.Stock > 0 || marketStatus.Shelf.HasStock) &&
                        WorldSites.Within((float)position.X, (float)position.Z, marketStatus.X, marketStatus.Z, 2.1f))
                    {
                        ToggleMarketMenu();
                        break;
                    }
                    if (survivalStatus.NearWorkbench &&
                        TownLayout.Near(position.X, position.Y, position.Z, TownLayout.AshBenchX, TownLayout.AshBenchZ, 2.8))
                    {
                        ToggleCrafting();
                        break;
                    }
                }
                QueueCombat(TownLayout.Near(position.X, position.Y, position.Z,
                    TownLayout.ShrineX, TownLayout.ShrineZ, 3.05)
                    ? CombatIntent.Atone : huntStatus.LootInReach ? CombatIntent.LootCreature
                    : TimberInReach ? CombatIntent.LootTree
                    : bankStatus.Purse is null && NearbyRuinRelic.HasValue ? CombatIntent.RecoverRuinRelic
                    : CombatIntent.RecoverGold);
                break;
            case Key.E when !inventoryOpen && CombatEnabled:
                InteractEncounter();
                break;
            case Key.P when !inventoryOpen && networked:
                QueueCombat(Lostshard.Protocol.CombatIntent.ToggleSparring);
                break;
            case Key.R when !inventoryOpen && networked:
                QueueCombat(Lostshard.Protocol.CombatIntent.Dodge);
                break;
            case Key.R when !inventoryOpen && CombatEnabled:
                Dodge();
                break;
            case Key.Space when !inventoryOpen && !creativeMode:
                Jump();
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    private void Jump()
    {
        if (grounded && !crouching && !swimming)
        {
            PlayCue(AudioCue.Jump);
            verticalSpeed = hasMoonJump ? MoonJumpRules.JumpSpeed : 5.2;
            grounded = false;
        }
    }

    private void ToggleCamera()
    {
        if (!thirdPerson)
            thirdPerson = true;
        else if (!frontCamera)
            frontCamera = true;
        else
            thirdPerson = frontCamera = false;
        ViewPlayer();
    }

    private void UpdatePlay(double seconds)
    {
        PollServer();
        PollPresence();
        PollClanSocial();
        PollPublicChat();
        AnimateCombatFeedback(seconds);
        if (!IsActive || inventoryOpen || commandOpen || settingsOpen || paused)
        {
            mouseCentered = false;
            repeatingChop = repeatingMining = repeatingBreak = false;
            return;
        }

        AnimateRemotePlayers(seconds);
        AnimateWildlife(seconds);
        RepeatChop();
        RepeatMining();
        RepeatBlockBreak();
        var center = root.PointToScreen(new Point(root.ActualWidth / 2, root.ActualHeight / 2));
        var centerX = (int)Math.Round(center.X);
        var centerY = (int)Math.Round(center.Y);
        if (!GetCursorPosition(out var pointer))
        {
            mouseCentered = false;
            return;
        }
        if (mouseCentered)
        {
            var dx = Math.Clamp(pointer.X - centerX, -250, 250);
            var dy = Math.Clamp(pointer.Y - centerY, -250, 250);
            yaw = Math.IEEERemainder(yaw - dx * 0.0028 * options.Sensitivity, Math.PI * 2);
            pitch = Math.Clamp(pitch - dy * 0.0028 * options.Sensitivity * (options.InvertY ? -1 : 1), -1.32, 1.32);
        }
        mouseCentered = pointer.X == centerX && pointer.Y == centerY || SetCursorPosition(centerX, centerY);

        var forward = Held(Key.W) - Held(Key.S);
        var strafe = Held(Key.D) - Held(Key.A);
        crouching = !creativeMode && !swimming && (Keyboard.IsKeyDown(options.Crouch) || crouching &&
            (BlockIntersectsPlayer(position.X, position.Y, position.Z, standing: true) ||
             TerrainBodyBlocked(position.X, position.Y, position.Z, standing: true)));
        var speed = crouching ? 1.75 : Keyboard.IsKeyDown(options.Sprint) ? 6.0 : 3.7;
        if (dodgeTime > 0)
        {
            if (forward == 0 && strafe == 0)
                strafe = 1;
            speed = 10.5;
        }
        var ticks = Math.Max(1, (int)Math.Ceiling(seconds / 0.0125));
        for (var i = 0; i < ticks; i++)
            Step(forward, strafe, speed, seconds / ticks, Keyboard.IsKeyDown(Key.Space));
        SimulateEncounter(seconds);
        if (networked)
        {
            dodgeTime = Math.Max(0, dodgeTime - seconds);
            DrawSparring(seconds);
        }
        ViewPlayer();
    }

    private static int Held(Key key) => Keyboard.IsKeyDown(key) ? 1 : 0;

    private void Step(double forward, double strafe, double speed, double seconds, bool swimUp = false)
    {
        var before = position;
        if (swimming)
            speed = Math.Min(speed, 2.55);
        var distance = speed * seconds / Math.Max(1, Math.Sqrt(forward * forward + strafe * strafe));
        TryWalk(position.X + distance * (forward * Math.Sin(yaw) - strafe * Math.Cos(yaw)), position.Z);
        TryWalk(position.X, position.Z + distance * (forward * Math.Cos(yaw) + strafe * Math.Sin(yaw)));

        var travelled = new Vector(position.X - before.X, position.Z - before.Z).Length;
        var targetGait = Math.Clamp(travelled / (Math.Max(seconds, 0.001) * 3.7), 0, 1.6);
        gait += (targetGait - gait) * (1 - Math.Exp(-12 * seconds));
        stridePhase += travelled * CharacterRig.StrideRate(crouching);
        if (travelled > 0.001)
        {
            var dx = position.X - before.X;
            var dz = position.Z - before.Z;
            strideDirection = new Vector3D((dx * Math.Cos(yaw) - dz * Math.Sin(yaw)) / travelled, 0,
                (dx * Math.Sin(yaw) + dz * Math.Cos(yaw)) / travelled);
        }
        animationTime += seconds;

        if (creativeMode)
        {
            var altitude = (Keyboard.IsKeyDown(Key.Space) ? 1 : 0) - (Keyboard.IsKeyDown(options.Crouch) ? 1 : 0);
            var next = Math.Clamp(position.Y + altitude * 5.5 * seconds, GroundAt(position.X, position.Z), 29);
            if (!BlockIntersectsPlayer(position.X, next, position.Z) && !TerrainBodyBlocked(position.X, next, position.Z))
                position.Y = next;
            verticalSpeed = 0;
            grounded = altitude == 0 && position.Y <= GroundAt(position.X, position.Z) + 0.01;
            return;
        }

        var ground = WalkingSurface(position.X, position.Z, position.Y + 0.06);
        if (!double.IsFinite(ground) && NaturalSolid(position.X, position.Y + 0.025, position.Z))
        {
            var nearby = WalkingSurface(position.X, position.Z, position.Y + 0.51);
            if (double.IsFinite(nearby) && !TerrainBodyBlocked(position.X, nearby, position.Z) &&
                !BlockIntersectsPlayer(position.X, nearby, position.Z))
                ground = nearby;
        }
        var wet = !NearChaosInterior && WorldTerrain.InRiver(position.X, position.Z) && position.Y < WorldTerrain.WaterLevel;
        var wasSwimming = swimming;
        swimming = wet && (swimming || position.Y <= WorldTerrain.WaterLevel - 0.50);
        if (swimming && !wasSwimming)
            PlayCue(AudioCue.Splash);
        if (swimming)
        {
            crouching = false;
            var floatHeight = WorldTerrain.WaterLevel - (swimUp ? 0.47 : 0.86);
            var rise = Math.Min(0.09, Math.Max(0, floatHeight - position.Y));
            var surface = WalkingSurface(position.X, position.Z, position.Y + rise + 0.06);
            var next = Math.Max(surface, position.Y + Math.Clamp((floatHeight - position.Y) * 6, -2.3, 3.7) * seconds);
            if (!BlockIntersectsPlayer(position.X, next, position.Z) && !TerrainBodyBlocked(position.X, next, position.Z))
                position.Y = next;
            verticalSpeed = 0;
            grounded = false;
            return;
        }

        verticalSpeed = Math.Max(-18, verticalSpeed - 15 * seconds);
        var proposedHeight = position.Y + verticalSpeed * seconds;
        grounded = verticalSpeed <= 0 && proposedHeight <= ground;
        if (verticalSpeed > 0 && (TerrainBodyBlocked(position.X, proposedHeight, position.Z) ||
            BlockIntersectsPlayer(position.X, proposedHeight, position.Z)))
        {
            verticalSpeed = 0;
            proposedHeight = position.Y;
        }
        if (grounded)
        {
            position.Y = ground;
            verticalSpeed = 0;
            lastFooting = position;
            return;
        }

        position.Y = proposedHeight;
        if (position.Y < ExcavationRules.Floor - 0.35)
            RecoverFooting();
    }

    private void RecoverFooting()
    {
        var candidate = lastFooting;
        if (candidate is not { } prior ||
            Math.Abs(WalkingSurface(prior.X, prior.Z, prior.Y + 0.06) - prior.Y) > 0.10 ||
            BlockIntersectsPlayer(prior.X, prior.Y, prior.Z) || TerrainBodyBlocked(prior.X, prior.Y, prior.Z))
            candidate = SpawnPoint(NearChaosInterior ? RespawnSite.Outlaw : RespawnSite.Blue);
        position = candidate.Value;
        verticalSpeed = 0;
        grounded = true;
        mouseCentered = false;
    }

    private void TryWalk(double x, double z)
    {
        if (x == position.X && z == position.Z)
            return;
        if (Math.Abs(x) >= WorldEdge - 0.5 || Math.Abs(z) >= WorldEdge - 0.5 ||
            TownLayout.SolidStructure(x, position.Y + 0.88, z, 0.19) ||
            wilderness.Solid(x, position.Y + 0.88, z, 0.19) ||
            ForestRules.BlocksBody(x, position.Y, z, treeStates))
            return;

        if (creativeMode && position.Y > GroundAt(x, z) + 0.25)
        {
            if (!BlockIntersectsPlayer(x, position.Y, z) && !TerrainBodyBlocked(x, position.Y, z))
            {
                position.X = x;
                position.Z = z;
            }
            return;
        }
        var stepHeight = grounded || swimming ? 0.51 : 0.01;
        var ceiling = position.Y + stepHeight;
        var ground = WalkingSurface(x, z, ceiling);
        if (NearChaosInterior && !double.IsFinite(ground) && grounded)
            return;
        if (!NearChaosInterior && (grounded || swimming) && Math.Abs(z - WorldTerrain.River(x)) <= WorldTerrain.RiverHalfWidth + 0.65)
        {
            // Lead the feet up a bank before the collision samples reach its slope.
            var advance = new Vector(x - position.X, z - position.Z);
            if (advance.LengthSquared > 0.000001)
            {
                advance.Normalize();
                var bank = GroundAt(x + 0.21 * advance.X, z + 0.21 * advance.Y);
                ground = Math.Max(ground, Math.Min(bank, ceiling));
            }
        }
        var nextFoot = Math.Max(position.Y, ground);
        if (NaturalSolid(x, nextFoot + 0.025, z) ||
            BlockIntersectsPlayer(x, nextFoot, z) || TerrainBodyBlocked(x, nextFoot, z))
            return;
        if (ground - position.Y <= stepHeight)
        {
            position.X = x;
            position.Z = z;
            position.Y = Math.Max(position.Y, ground);
        }
    }

    private static bool InShelter(double x, double z) =>
        x is > 3.8 and < 9.2 && z is > 0.8 and < 5.2;

    private static double GroundAt(double x, double z) => WorldTerrain.GroundAt(x, z);

    private void ViewPlayer()
    {
        UpdateLandscape();
        PresentWilderness();
        PresentSkullLava(animationTime);
        DrawGuards();
        PresentOrderFountain();
        PresentRiverFlow();
        AnimateFallingTrees();
        DrawSwimWake();
        DrawFishing();
        AnimateCampfire();
        DrawSpellLight();
        DrawScreechPulse();
        DrawTravelGate();
        DrawPublicCrossing();
        UpdateTownLighting();
        RefreshWorldHud();
        UpdateBuildingTarget();
        UpdateBreakVisual();
        var eye = CombatEye();
        var look = LookDirection();
        aimMarker.Visibility = thirdPerson || inventoryOpen || commandOpen || settingsOpen || paused ? Visibility.Collapsed : Visibility.Visible;
        avatar.Content = thirdPerson ? playerRig?.Model : null;
        if (thirdPerson)
        {
            playerRig?.Hold(HeldItemModel());
            var swing = harvestSwing > 0 ? Math.Sin(harvestSwing / 0.48 * Math.PI)
                : Math.Sin((networked ? sparringSwing : attackTime) / 0.46 * Math.PI);
            var swordTime = networked ? sparringSwing : attackTime;
            var held = HeldAppearance();
            var swordPose = harvestSwing <= 0 && (networked ? IsSword(held) : !buildMode);
            var punching = harvestSwing > 0 ? harvestTool == bareHand : held == EquipmentLook.Empty && !swordPose;
            var remaining = harvestSwing > 0 ? harvestSwing * MeleeSwingDuration / 0.48 : swordTime;
            StrikePose? strike = (punching || swordPose) && remaining > 0
                ? StrikePose.Sample(1 - remaining / MeleeSwingDuration, swordPose) : null;
            if (held == EquipmentLook.Bow)
                swing *= 0.13;
            playerRig?.Pose(animationTime, gait, !grounded, stridePhase, swing, swimming,
                strike, strideDirection, crouching, LocalFootSupport, HurtFlinch);
        }

        if (thirdPerson)
        {
            playerTransform ??= new Transform3DGroup
            {
                Children = { playerScale, new RotateTransform3D(playerFacing), playerTranslation }
            };
            playerScale.ScaleY = crouching ? PlayerPose.CrouchingAvatarScale : PlayerPose.AvatarScale;
            playerFacing.Angle = yaw * 180 / Math.PI;
            playerTranslation.OffsetX = position.X;
            playerTranslation.OffsetY = position.Y;
            playerTranslation.OffsetZ = position.Z;
            avatar.Transform = playerTransform;

            var camera = eye;
            var offset = frontCamera
                ? new Vector3D(Math.Sin(yaw) * 4.5, 0.68, Math.Cos(yaw) * 4.5)
                : -look * 6.5 + new Vector3D(0, 1.6, 0);
            for (var step = 1; step <= 12; step++)
            {
                var candidate = eye + offset * (step / 12.0);
                if (NaturalSolid(candidate.X, candidate.Y - 0.18, candidate.Z) ||
                    SolidPlacedBlock(CellAt(candidate)) ||
                    ForestRules.BlocksBody(candidate.X, candidate.Y - 0.65, candidate.Z, treeStates) ||
                    WorldSites.InWillowbankShelter(candidate.X, candidate.Y, candidate.Z) ||
                    TownLayout.SolidStructure(candidate.X, candidate.Y, candidate.Z))
                    break;
                camera = candidate;
            }
            look = frontCamera
                ? position + new Vector3D(0, 0.85, 0) - camera
                : eye + look * 4 - new Vector3D(0, 0.40, 0) - camera;
            eye = camera;
        }

        SetCamera(eye, look, options.FieldOfView);
        PresentTargetLaw();
    }

    private double LocalFootSupport(Vector3D ankle)
    {
        var scale = PlayerPose.AvatarScale;
        var x = position.X + (ankle.X * Math.Cos(yaw) + ankle.Z * Math.Sin(yaw)) * scale;
        var z = position.Z + (ankle.Z * Math.Cos(yaw) - ankle.X * Math.Sin(yaw)) * scale;
        var ground = WalkingSurface(x, z, position.Y + 0.27);
        if (!double.IsFinite(ground))
            return 0;
        var heightScale = crouching ? PlayerPose.CrouchingAvatarScale : scale;
        return Math.Clamp((ground - position.Y) / heightScale, -0.18, 0.18);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ScreenPoint { public int X, Y; }

    [DllImport("user32.dll", EntryPoint = "GetCursorPos")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPosition(out ScreenPoint point);

    [DllImport("user32.dll", EntryPoint = "SetCursorPos")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetCursorPosition(int x, int y);
}
