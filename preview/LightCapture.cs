using System.IO;
using System.Text.Json;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureLight(string directory)
    {
        var testDirectory = Path.Combine(Path.GetTempPath(), "lostshard-light-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(testDirectory);
        var save = Path.Combine(testDirectory, "world.json");
        File.WriteAllText(save, JsonSerializer.Serialize(new
        {
            Blocks = Array.Empty<WorldBlock>(), Plots = Array.Empty<LandPlot>(),
            Travel = new[]
            {
                new
                {
                    Player = PlayerIdentity.PublicId(localPlayerId), Marks = new TravelPoint?[3], RuneDust = 0,
                    BankGold = 0, LightScrolls = 1, Survival = new { Branches = 2, Tools = ToolsOwned.WoodenPick }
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
            const int seam = 29;
            var coal = SurvivalRules.Nodes[seam];
            position = new Point3D(coal.X + 1.48, GroundAt(coal.X + 1.48, coal.Z), coal.Z);
            long litAt = 0;
            Capture(directory, frame =>
            {
                if (frame == 0)
                {
                    HandleCommand("/cast light");
                    ExchangeCaptureAction(CombatNotice.LightLocked);
                }
                if (frame == 3)
                {
                    spellbookSelection = 2;
                    HandleCommand("/spellbook");
                    FindCaptureButton(inventoryPanel, "Learn Light scroll");
                }
                if (frame == 4)
                    ToggleInventory();
                if (frame == 5)
                {
                    AssignSlot(1, Item.LightScroll);
                    SetHotbarSlot(1);
                    if (!TryUseHeldItem(MouseButton.Right))
                        throw new InvalidOperationException("The equipped Light scroll could not be opened.");
                    var learned = ExchangeCaptureAction(CombatNotice.LightLearned);
                    if (!learned.Combat.Hunt.KnowsLight || learned.Combat.Hunt.LightScrolls != 0)
                        throw new InvalidOperationException("Learning Light did not consume the scroll.");
                }
                if (frame == 8)
                {
                    HandleCommand("/cast light");
                    ExchangeCaptureAction(CombatNotice.NeedCoal);
                }
                if (frame is 10 or 14 or 18)
                {
                    Thread.Sleep(465);
                    AssignSlot(2, Item.WoodenPick);
                    SetHotbarSlot(2);
                    LookAtResource(seam);
                    QueueHarvest();
                    var mined = ExchangeCaptureAction(frame == 18 ? CombatNotice.Gathered : CombatNotice.MiningChipped);
                    if (mined.Combat.Survival.Coal != (frame == 18 ? 2 : 0))
                        throw new InvalidOperationException("Coal mining yielded an unexpected amount.");
                }
                if (frame == 21)
                {
                    AssignSlot(3, Item.Stick);
                    SetHotbarSlot(3);
                    HandleCommand("/spells");
                    PressCaptureButton("Bind to slot 4");
                    if (quickSlots[3].Spell != "Light")
                        throw new InvalidOperationException("The stick did not bind Light.");
                }
                if (frame == 23)
                    ToggleInventory();
                if (frame == 24)
                {
                    using var host = SignalSoloHost() ?? throw new InvalidOperationException("No Light test host.");
                    if (!host.WaitForExit(6000) || host.ExitCode != 0)
                        throw new InvalidOperationException("The Light test host did not close cleanly.");
                    sessionServer = OpenSoloHost(save).GetAwaiter().GetResult();
                    var entry = ChaosCavern.Back.Surface;
                    position = new Point3D(entry.X, entry.Y, entry.Z);
                    QueueCombat(CombatIntent.UseChaosStair);
                    var entered = ExchangeCaptureAction(CombatNotice.ChaosHallEntered);
                    if (!entered.Combat.Hunt.KnowsLight || entered.Combat.Survival.Coal != 2)
                        throw new InvalidOperationException("Learned Light or coal did not survive starting the world again.");
                    yaw = 0;
                    pitch = -0.12;
                }
                if (frame == 27)
                {
                    QueueCombat(CombatIntent.Mark1);
                    ExchangeCaptureAction(CombatNotice.Marked);
                }
                if (frame == 32)
                {
                    HandleCommand("/spellbook");
                    FindCaptureButton(inventoryPanel, "Cast Light");
                }
                if (frame == 33)
                {
                    ToggleInventory();
                    HandleCommand("/cast light");
                    var lit = ExchangeCaptureAction(CombatNotice.LightCast);
                    litAt = Environment.TickCount64;
                    if (!lit.Combat.HasLight || lit.Combat.Survival.Coal != 1 ||
                        lit.Combat.Mana != 65 || lit.Combat.Magery != 1)
                        throw new InvalidOperationException("Light did not charge one coal and five mana.");
                }
                if (frame == 38)
                {
                    HandleCommand("/cast light");
                    if (ExchangeCaptureAction(CombatNotice.LightCooldown).Combat.Survival.Coal != 1)
                        throw new InvalidOperationException("A refused recast spent coal.");
                }
                if (frame is > 40 and < 56)
                {
                    yaw = -Math.PI / 2;
                    for (var tick = 0; tick < 8; tick++)
                        Step(1, 0, 2.4, 0.0125);
                }
                if (frame == 57)
                {
                    while (Environment.TickCount64 - litAt < 10_220)
                    {
                        Thread.Sleep(175);
                        ExchangeCaptureAction();
                    }
                    if (ExchangeCaptureAction().Combat.HasLight)
                        throw new InvalidOperationException("The Light aura did not expire.");
                }
                if (frame == 66)
                {
                    if (!TryUseHeldItem(MouseButton.Right))
                        throw new InvalidOperationException("Right clicked a bound stick without invoking Light.");
                    var relit = ExchangeCaptureAction(CombatNotice.LightCast);
                    if (!relit.Combat.HasLight || relit.Combat.Survival.Coal != 0)
                        throw new InvalidOperationException("The bound Light did not turn on and spend one coal.");
                }

                ExchangeCaptureAction();
                animationTime += 0.125;
                ViewPlayer();
            });
        }
        finally
        {
            using var host = SignalSoloHost();
            if (host is not null && !host.WaitForExit(6000))
                throw new InvalidOperationException("The Light test host did not release its save.");
            foreach (var file in new[] { save, save + ".tmp", save + ".lock" })
                File.Delete(file);
            Directory.Delete(testDirectory);
        }
    }
}
