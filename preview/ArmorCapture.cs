using System.IO;
using System.Text.Json;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureArmor(string directory)
    {
        var testDirectory = Path.Combine(Path.GetTempPath(), "lostshard-armor-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(testDirectory);
        var save = Path.Combine(testDirectory, "world.json");
        File.WriteAllText(save, JsonSerializer.Serialize(new
        {
            Blocks = Array.Empty<WorldBlock>(), Plots = Array.Empty<LandPlot>(),
            Travel = new[]
            {
                new
                {
                    Player = PlayerIdentity.PublicId(localPlayerId), Marks = new TravelPoint?[3],
                    RuneDust = 0, BankGold = 0, Survival = new { Iron = 4, TimberBlocks = 2 }
                }
            }
        }));

        try
        {
            sessionServer = OpenSoloHost(save).GetAwaiter().GetResult();
            networked = true;
            StartPlay(false);
            EnterNetwork(ReadFromCapture(BuildAction.Read, default));
            starterGuideEnabled = false;
            var x = SurvivalRules.WorkbenchX;
            var z = SurvivalRules.WorkbenchZ - 1.10;
            position = new Point3D(x, GroundAt(x, z), z);
            thirdPerson = true;
            ExchangeCaptureAction();

            var sawAttack = false;
            Capture(directory, frame =>
            {
                var hitThisFrame = false;
                if (frame == 4)
                {
                    recipeSearch = "iron brigandine";
                    ToggleInventory();
                }
                if (frame == 13)
                {
                    PressCaptureRecipe("Iron brigandine");
                    var crafted = ExchangeCaptureAction(CombatNotice.Crafted).Combat.Survival;
                    if (crafted.Armor != ArmorState.Packed || crafted.Iron != 0 || crafted.TimberBlocks != 0)
                        throw new InvalidOperationException("Crafting did not consume the materials and pack one suit.");
                }
                if (frame == 22)
                {
                    PressCaptureButton("Equip iron brigandine");
                    if (ExchangeCaptureAction(CombatNotice.ArmorEquipped).Combat.Survival.Armor != ArmorState.Worn)
                        throw new InvalidOperationException("The brigandine did not equip.");
                    ToggleInventory();
                }
                if (frame == 39)
                {
                    using var host = SignalSoloHost() ?? throw new InvalidOperationException("No armor test host.");
                    if (!host.WaitForExit(6000) || host.ExitCode != 0)
                        throw new InvalidOperationException("The armor test host did not close cleanly.");
                    sessionServer = OpenSoloHost(save).GetAwaiter().GetResult();
                    var huntX = HuntRules.MeadowBriarX;
                    var huntZ = HuntRules.MeadowBriarZ + 2.45;
                    position = new Point3D(huntX, GroundAt(huntX, huntZ), huntZ);
                    if (ExchangeCaptureAction().Combat.Survival.Armor != ArmorState.Worn)
                        throw new InvalidOperationException("Equipped armor did not survive the restart.");
                    thirdPerson = false;
                    yaw = Math.PI;
                    pitch = -0.16;
                }
                if (frame is >= 40 and <= 71 && !sawAttack)
                {
                    Thread.Sleep(82);
                    var encounter = ExchangeCaptureAction();
                    SetWildlife(encounter.Creatures);
                    if (encounter.Combat.Health < 100)
                    {
                        sawAttack = true;
                        hitThisFrame = true;
                        if (encounter.Combat.Health != 81 || encounter.Combat.Notice != CombatNotice.CreatureAttack)
                            throw new InvalidOperationException($"Armored Briarback hit left health {encounter.Combat.Health}.");
                    }
                }
                if (frame == 73)
                {
                    if (!sawAttack)
                        throw new InvalidOperationException("The Briarback did not attack during the armor test.");
                    QueueCombat(CombatIntent.ToggleArmor);
                    if (ExchangeCaptureAction(CombatNotice.ArmorRemoved).Combat.Survival.Armor != ArmorState.Packed)
                        throw new InvalidOperationException("Taking the armor off did not return it to the pack.");
                }
                animationTime += 0.125;
                AnimateWildlife(0.125);
                AnimateCombatFeedback(0.125);
                ViewPlayer();
                if (hitThisFrame && (Math.Abs(gameCamera.UpDirection.X) < 0.005 ||
                    (gameCamera.LookDirection - LookDirection()).Length > 0.001 ||
                    hurtOverlay.Visibility != System.Windows.Visibility.Visible))
                    throw new InvalidOperationException("The incoming hit must roll the view and flash damage feedback without moving aim.");
                if (frame < 39 && frame > 22)
                {
                    var orbit = (frame - 22) * 0.13;
                    var focus = position + new Vector3D(0, 0.7, 0);
                    var eye = focus + new Vector3D(Math.Sin(orbit) * 2.55, 0.66, Math.Cos(orbit) * 2.55);
                    SetCamera(eye, focus - eye, 55);
                }
            });
        }
        finally
        {
            using var closed = SignalSoloHost();
            if (closed is not null && !closed.WaitForExit(6000))
                throw new InvalidOperationException("The armor test host did not release the save.");
            foreach (var file in new[] { save, save + ".tmp", save + ".lock" })
                File.Delete(file);
            Directory.Delete(testDirectory);
        }
    }

    private void PressCaptureButton(string label)
    {
        var button = FindCaptureButton(inventoryPanel, label);
        var automation = new ButtonAutomationPeer(button);
        ((IInvokeProvider)automation.GetPattern(PatternInterface.Invoke)).Invoke();
        Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Background);
    }

    private void PressCaptureRecipe(string name)
    {
        if (recipeSearchInput is not { } input)
            throw new InvalidOperationException("The recipe search is unavailable.");
        input.Text = name;
        PressCaptureButton(name);
    }
}
