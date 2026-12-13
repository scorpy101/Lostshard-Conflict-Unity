using System.IO;
using System.Text.Json;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureHuntContract(string directory, bool firstShelter = false)
    {
        var test = Path.Combine(Path.GetTempPath(), "lostshard-contract-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(test);
        var save = Path.Combine(test, "world.json");
        if (!firstShelter)
            File.WriteAllText(save, JsonSerializer.Serialize(new
            {
                Blocks = Array.Empty<WorldBlock>(),
                Plots = Array.Empty<LandPlot>(),
                Travel = new[]
                {
                    new { Player = PlayerIdentity.PublicId(localPlayerId), Marks = new TravelPoint?[3], RuneDust = 0, BankGold = 5 }
                }
            }));
        try
        {
            using var host = new IsolatedPlaytestHost(save);
            sessionServer = host.Target;
            networked = captureServer = true;
            StartPlay(false);
            EnterNetwork(ReadFromCapture(BuildAction.Read, default));
            var chuck = OrderVendors.All.ToArray().Single(vendor => vendor.Trade == OrderTrade.Equipment);
            var target = default(CreaturePose);
            var swingAt = 0L;
            var sawFall = false;

            Capture(directory, frame =>
            {
                if (frame == 0)
                {
                    if (firstShelter)
                    {
                        if (ExchangeCaptureAction().Combat is not { Survival.Tools: ToolsOwned.None, Bank.CarriedGold: 0, Travel.BankGold: 0 })
                            throw new InvalidOperationException("The first shelter check did not start with an empty fighter.");
                        Thread.Sleep(2600);
                        CraftCaptureWoodenSword();
                    }
                    Visit(chuck);
                    ToggleMarketMenu();
                    QueueCombat(CombatIntent.TurnInBriarbackContract);
                    ExchangeCaptureAction(CombatNotice.ContractNeedsLoot);
                    PressCaptureButton("Accept hunt");
                    if (ExchangeCaptureAction(CombatNotice.ContractAccepted).Combat.Hunt.Contract != HuntContractStage.Hunting ||
                        markedDestination != BriarbackWaypoint || !GetStarterHint().Contains("hunting grounds marker", StringComparison.Ordinal))
                        throw new InvalidOperationException("Accepting the contract did not set the hunting objective in the HUD.");
                    if (!firstShelter)
                    {
                        PressCaptureButton("Stone sword");
                        ExchangeCaptureAction(CombatNotice.TownPurchase);
                    }
                    PressCaptureButton("Mark hunting grounds");
                    if (!firstShelter)
                    {
                        AssignSlot(0, Item.Sword);
                        SetHotbarSlot(0);
                    }
                }
                if (frame == 8)
                {
                    Thread.Sleep(2600);
                    position = GroundPoint(HuntRules.MeadowBriarX, HuntRules.MeadowBriarZ + 2.45);
                    yaw = Math.PI;
                    ObserveWildlife();
                }
                if (frame is > 8 and <= 52)
                {
                    for (var tick = 0; tick < 3 && target.Health > 0; tick++)
                        Fight();
                    if (target.Health == 0)
                        MoveTowardBriarback();
                }
                if (frame == 53)
                {
                    if (target.Mode != CreatureMode.Dropped || !sawFall ||
                        !wildActors.TryGetValue(target.Id, out var fallen) || !fallen.ShowingLoot)
                        throw new InvalidOperationException("The Briarback did not visibly fall and leave a loot pile.");
                    QueueCombat(CombatIntent.LootCreature);
                    var pickup = ExchangeCaptureAction(CombatNotice.ContractReady);
                    SetWildlife(pickup.Creatures);
                    var earned = pickup.Combat;
                    if (earned.Hunt.Contract != HuntContractStage.ReadyToTurnIn || earned.Bank.CarriedGold != 8 ||
                        markedDestination?.Name != "Chuck · contract turn-in")
                        throw new InvalidOperationException("Recovering the Briarback did not credit gold and the contract.");
                    QueueCombat(CombatIntent.LootCreature);
                    ExchangeCaptureAction(CombatNotice.CreatureLootMissing);
                }
                if (frame == 60)
                {
                    host.Restart();
                    sessionServer = host.Target;
                    Visit(chuck);
                    if (huntStatus.Contract != HuntContractStage.ReadyToTurnIn)
                        throw new InvalidOperationException("The contract did not survive a server restart.");
                    ToggleMarketMenu();
                    PressCaptureButton("Turn in contract");
                    if (ExchangeCaptureAction(CombatNotice.ContractPaid).Combat.Bank.CarriedGold != 8 + HuntRules.BriarbackContractGold)
                        throw new InvalidOperationException("The contract did not pay carried gold.");
                    QueueCombat(CombatIntent.TurnInBriarbackContract);
                    ExchangeCaptureAction(CombatNotice.ContractNeedsLoot);
                    if (firstShelter)
                    {
                        var planks = survivalStatus.TimberBlocks;
                        PressCaptureButton("First shelter");
                        var purchase = ExchangeCaptureAction(CombatNotice.FirstShelterBought).Combat;
                        if (purchase.Survival.TimberBlocks != planks + BuilderMarket.FirstShelterPlanks || purchase.Survival.Doors != 1 ||
                            purchase.Bank.CarriedGold != 8 + HuntRules.BriarbackContractGold - BuilderMarket.FirstShelterGold ||
                            purchase.Market.FirstShelterAvailable)
                            throw new InvalidOperationException("The first shelter purchase did not grant the planned materials.");
                        QueueCombat(CombatIntent.BuyFirstShelter);
                        ExchangeCaptureAction(CombatNotice.FirstShelterAlreadyBought);
                    }
                    else
                        BuyCommonMaterials();
                }
                if (frame == 70)
                {
                    ToggleMarketMenu();
                    Thread.Sleep(2600);
                    position = GroundPoint(-11.2, 5.4);
                    if (firstShelter)
                    {
                        var (foundation, approach) = FindFirstShelterSite();
                        position = approach;
                        ExchangeCaptureAction();
                        BuildFirstShelter(host, foundation);
                    }
                    else
                    {
                        ExchangeCaptureAction();
                        PlaceGlassWall(CellAt(GroundPoint(-10.875, 3.375)));
                    }
                    yaw = Math.PI;
                }
                animationTime += 0.125;
                AnimateWildlife(0.125);
                if (wildActors.TryGetValue(target.Id, out var animal))
                    sawFall |= animal.Falling;
                ViewPlayer();
            });

            void ObserveWildlife()
            {
                var update = ExchangeCaptureAction();
                SetWildlife(update.Creatures);
                target = update.Creatures.Single(creature => creature.Id == 0);
            }

            void Fight()
            {
                Thread.Sleep(85);
                ObserveWildlife();
                if (target.Health == 0)
                    return;
                if (target.Mode is CreatureMode.Windup or CreatureMode.Strike)
                {
                    var side = new Vector3D(-Math.Cos(target.Yaw), 0, Math.Sin(target.Yaw));
                    var offset = position - new Point3D(target.X, position.Y, target.Z);
                    if (Vector3D.DotProduct(side, offset) < -0.02)
                        side = -side;
                    MoveBy(side * 0.39);
                }
                else
                    MoveTowardBriarback();
                CaptureAim(target);
                var now = Environment.TickCount64;
                if (now >= swingAt && DistanceToCreature(target) <= 2.37)
                {
                    QueueCombat(CombatIntent.Sword, SelectedTool.ToString());
                    swingAt = now + 485;
                }
                ObserveWildlife();
            }

            void MoveTowardBriarback()
            {
                var toward = new Vector3D(target.X - position.X, 0, target.Z - position.Z);
                var distance = toward.Length;
                var desired = target.Health == 0 ? 1.17 : 1.82;
                if (distance > 0.01)
                    MoveBy(toward / distance * Math.Clamp(distance - desired, -0.30, 0.38));
            }

            void MoveBy(Vector3D movement)
            {
                TryWalk(position.X + movement.X, position.Z);
                TryWalk(position.X, position.Z + movement.Z);
                position.Y = GroundAt(position.X, position.Z);
            }

            void BuyCommonMaterials()
            {
                PressCaptureButton("Buy 12 planks");
                var purchased = ExchangeCaptureAction(CombatNotice.BuilderBundleBought).Combat;
                if (purchased.Survival.TimberBlocks != HuntRules.BuilderBundlePieces ||
                    purchased.Bank.CarriedGold != 8 + HuntRules.BriarbackContractGold - HuntRules.BuilderBundleGold)
                    throw new InvalidOperationException("The builder's bundle did not trade carried gold for planks.");
                PressCaptureButton("Buy 12 stone blocks");
                if (ExchangeCaptureAction(CombatNotice.BuilderBundleBought).Combat.Survival.StoneBlocks != 12)
                    throw new InvalidOperationException("The Order vendor did not deliver stone blocks.");
                PressCaptureButton("Buy 8 glass blocks");
                var glassPurchase = ExchangeCaptureAction(CombatNotice.BuilderBundleBought).Combat;
                if (glassPurchase.Survival.GlassBlocks != 8 || glassPurchase.Bank.CarriedGold != 0)
                    throw new InvalidOperationException("The Order vendor did not deliver glass or charge the right carried gold.");
                PressCaptureButton("Accept hunt");
                ExchangeCaptureAction(CombatNotice.ContractAccepted);
            }

            void PlaceGlassWall(Cell foundation)
            {
                var plank = new WorldBlock(foundation.X, foundation.Y, foundation.Z, 0);
                var window = plank with { Y = plank.Y + 1, Material = WorldBlock.GlassMaterial };
                if (ReadFromCapture(BuildAction.Claim, default).Notice != BuildNotice.Changed ||
                    ReadFromCapture(BuildAction.Place, plank).Notice != BuildNotice.Changed)
                    throw new InvalidOperationException("The purchased planks could not be placed on a claimed plot.");
                var installed = ReadFromCapture(BuildAction.Place, window);
                AcceptSnapshot(installed);
                if (installed.Notice != BuildNotice.Changed ||
                    !SolidPlacedBlock(new Cell(window.X, window.Y, window.Z)) ||
                    ExchangeCaptureAction().Combat.Survival is not { TimberBlocks: HuntRules.BuilderBundlePieces - 1, GlassBlocks: 7 })
                    throw new InvalidOperationException("The purchased planks and glass could not be placed on a claimed plot.");
            }
        }
        finally
        {
            File.Delete(save);
            File.Delete(save + ".tmp");
            File.Delete(save + ".lock");
            Directory.Delete(test);
        }

        void Visit(OrderVendor vendor)
        {
            Thread.Sleep(2600);
            position = new Point3D(vendor.X, vendor.Floor, vendor.CounterZ - 1.15);
            yaw = 0;
            var market = ExchangeCaptureAction().Combat.Market;
            if (market.Kind != MarketKind.Hub || market.X != vendor.X || market.Z != vendor.Z)
                throw new InvalidOperationException("Chuck's counter was unreachable.");
        }
    }

    private (Cell Foundation, Point3D Approach) FindFirstShelterSite()
    {
        for (var z = 8; z >= -48; z--)
        for (var x = -36; x <= 20; x++)
        {
            var size = WorldBlock.CellSize;
            var east = (x + 1.5) * size;
            var front = (z + 1) * size;
            var approach = GroundPoint(east, front + 1.25);
            var claim = CellAt(approach);
            if (WorldSites.PlotSiteReserved(claim.X, claim.Z, approach.X, approach.Z, wilderness) ||
                ForestRules.Near(east, front - 0.65, 2.9).Any())
                continue;
            var lowest = double.PositiveInfinity;
            var highest = double.NegativeInfinity;
            for (var column = 0; column < 4; column++)
            for (var row = 0; row < 4; row++)
            {
                var px = (x + column + 0.5) * size;
                var pz = (z - row + 0.5) * size;
                var level = GroundAt(px, pz);
                if (WorldSites.HasPublicClaim(px, pz) || wilderness.Reserved(px, pz))
                    level = double.PositiveInfinity;
                lowest = Math.Min(lowest, level);
                highest = Math.Max(highest, level);
            }
            if (!double.IsFinite(highest) || highest - lowest > 0.30)
                continue;
            var baseY = (int)Math.Floor(highest / size);
            if ((baseY + 1) * size - GroundAt(east, front + 0.24) > 0.46)
                continue;
            return (new Cell(x, baseY, z), approach);
        }
        throw new InvalidOperationException("Could not find a flat, clear plot for the first-shelter check.");
    }

    private void BuildFirstShelter(IsolatedPlaytestHost host, Cell nearCorner)
    {
        var claim = ReadFromCapture(BuildAction.Claim, default);
        if (claim.Notice != BuildNotice.Changed)
            throw new InvalidOperationException($"Could not claim a first plot at {position}: {claim.Notice}.");
        var wood = ExchangeCaptureAction().Combat.Survival.TimberBlocks;
        var boardCount = 0;
        for (var y = 0; y <= 4; y++)
        for (var x = 0; x < 4; x++)
        for (var z = 0; z < 4; z++)
        {
            var exterior = x is 0 or 3 || z is 0 or 3;
            var doorway = x == 1 && z == 0 && y is 1 or 2;
            if (y is not (0 or 4) && (!exterior || doorway))
                continue;
            var block = new WorldBlock(nearCorner.X + x, nearCorner.Y + y, nearCorner.Z - z, 0);
            Place(block);
            boardCount++;
        }
        var door = new WorldBlock(nearCorner.X + 1, nearCorner.Y + 1, nearCorner.Z, DoorBlock.FirstMaterial);
        Place(door);
        var pack = ExchangeCaptureAction().Combat.Survival;
        if (pack.TimberBlocks != wood - boardCount || pack.Doors != 0 || pack.Mining != 0)
            throw new InvalidOperationException("The shelter could not be built using the purchased materials without mining.");

        host.Restart();
        sessionServer = host.Target;
        var reopened = ReadFromCapture(BuildAction.Read, default);
        AcceptSnapshot(reopened);
        var entry = new Cell(door.X, door.Y, door.Z);
        if (reopened.Blocks?.Length != boardCount + 2 ||
            reopened.Plots?.SingleOrDefault().Owner != PlayerIdentity.PublicId(localPlayerId) ||
            !SolidPlacedBlock(entry))
            throw new InvalidOperationException("The shelter, claim or closed door did not survive restarting the world.");
        ExchangeCaptureAction();
        if (ReadFromCapture(BuildAction.ToggleDoor, door) is not { Notice: BuildNotice.Changed } opened)
            throw new InvalidOperationException("The saved shelter door did not open.");
        AcceptSnapshot(opened);
        if (SolidPlacedBlock(entry))
            throw new InvalidOperationException("The opened door blocks the way inside.");

        var xDoor = entry.Corner.X + WorldBlock.CellSize / 2;
        var zDoor = entry.Corner.Z + WorldBlock.CellSize;
        position = new Point3D(xDoor, GroundAt(xDoor, zDoor + 0.45), zDoor + 0.45);
        lastFooting = position;
        yaw = Math.PI;
        grounded = true;
        for (var tick = 0; tick < 85; tick++)
            Step(1, 0, 1.7, 0.0125);
        if (position.Z > entry.Corner.Z - 0.25 || Math.Abs(position.Y - entry.Corner.Y) > 0.08)
            throw new InvalidOperationException($"The player could not walk into the saved shelter from the approach: {position}.");

        void Place(WorldBlock block)
        {
            var result = ReadFromCapture(BuildAction.Place, block);
            if (result.Notice != BuildNotice.Changed)
                throw new InvalidOperationException($"Could not place shelter block {block}: {result.Notice}.");
        }
    }
}
