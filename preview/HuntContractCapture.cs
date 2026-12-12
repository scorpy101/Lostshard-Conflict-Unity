using System.IO;
using System.Text.Json;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureHuntContract(string directory)
    {
        var test = Path.Combine(Path.GetTempPath(), "lostshard-contract-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(test);
        var save = Path.Combine(test, "world.json");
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

            Capture(directory, frame =>
            {
                if (frame == 0)
                {
                    Visit(chuck);
                    ToggleMarketMenu();
                    QueueCombat(CombatIntent.TurnInBriarbackContract);
                    ExchangeCaptureAction(CombatNotice.ContractNeedsLoot);
                    PressCaptureButton("Accept hunt");
                    if (ExchangeCaptureAction(CombatNotice.ContractAccepted).Combat.Hunt.Contract != HuntContractStage.Hunting ||
                        markedDestination != BriarbackWaypoint || !GetStarterHint().Contains("hunting grounds marker", StringComparison.Ordinal))
                        throw new InvalidOperationException("Accepting the contract did not set the hunting objective in the HUD.");
                    PressCaptureButton("Stone sword");
                    ExchangeCaptureAction(CombatNotice.TownPurchase);
                    PressCaptureButton("Mark hunting grounds");
                    AssignSlot(0, Item.Sword);
                    SetHotbarSlot(0);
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
                    var x = position.X + Math.Clamp(target.X - position.X, -0.75, 0.75);
                    var distance = target.Health == 0 ? 1.20 : 1.75;
                    var z = position.Z + Math.Clamp(target.Z + distance - position.Z, -0.75, 0.75);
                    TryWalk(x, z);
                    position.Y = GroundAt(position.X, position.Z);
                    CaptureAim(target);
                    if (target.Health > 0 && frame >= 13 && (frame - 13) % 5 == 0)
                    {
                        Thread.Sleep(465);
                        QueueCombat(CombatIntent.Sword, SelectedTool.ToString());
                    }
                    ObserveWildlife();
                }
                if (frame == 53)
                {
                    if (target.Mode != CreatureMode.Dropped)
                        throw new InvalidOperationException("The equipment vendor's sword could not defeat the Briarback.");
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
                if (frame == 70)
                {
                    ToggleMarketMenu();
                    Thread.Sleep(2600);
                    position = GroundPoint(-11.2, 5.4);
                    ExchangeCaptureAction();
                    var foundation = CellAt(GroundPoint(-10.875, 3.375));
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
                    yaw = Math.PI;
                }
                animationTime += 0.125;
                AnimateWildlife(0.125);
                ViewPlayer();
            });

            void ObserveWildlife()
            {
                var update = ExchangeCaptureAction();
                SetWildlife(update.Creatures);
                target = update.Creatures.Single(creature => creature.Id == 0);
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
}
