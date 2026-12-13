using System.IO;
using System.Text.Json;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureScreech(string directory)
    {
        var test = Path.Combine(Path.GetTempPath(), "lostshard-screech-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(test);
        var save = Path.Combine(test, "world.json");
        File.WriteAllText(save, JsonSerializer.Serialize(new
        {
            Blocks = Array.Empty<WorldBlock>(), Plots = Array.Empty<LandPlot>(),
            Travel = new[]
            {
                new
                {
                    Player = PlayerIdentity.PublicId(localPlayerId), Marks = new TravelPoint?[3], RuneDust = 2,
                    BankGold = 0, ScreechScrolls = 1, Embers = 2, Survival = new { Branches = 1 }
                }
            }
        }));
        try
        {
            sessionServer = OpenSoloHost(save).GetAwaiter().GetResult();
            networked = captureServer = true;
            StartPlay(false);
            EnterNetwork(ReadFromCapture(BuildAction.Read, default));
            starterGuideEnabled = false;
            var x = HuntRules.MeadowBriarX - 1.95;
            var z = HuntRules.MeadowBriarZ;
            position = new Point3D(x, GroundAt(x, z), z);
            yaw = Math.PI * 0.5;
            pitch = -0.14;
            var castDistance = 0.0;
            var woken = false;
            Capture(directory, frame =>
            {
                if (frame == 0)
                {
                    HandleCommand("/cast screech");
                    ExchangeCaptureAction(CombatNotice.ScreechLocked);
                }
                if (frame == 5)
                {
                    spellbookSelection = 4;
                    HandleCommand("/spellbook");
                    FindCaptureButton(inventoryPanel, "Learn Screech scroll");
                }
                if (frame == 10)
                {
                    PressCaptureButton("Learn Screech scroll");
                    var status = ExchangeCaptureAction(CombatNotice.ScreechLearned).Combat;
                    if (!status.Hunt.KnowsScreech || status.Hunt.ScreechScrolls != 0)
                        throw new InvalidOperationException("The Screech scroll was not consumed on learning.");
                    ToggleInventory();
                    AssignSlot(2, Item.Stick);
                    SetHotbarSlot(2);
                    HandleCommand("/bind Fearius Mobicus");
                    if (quickSlots[2].Spell != "Screech")
                        throw new InvalidOperationException("Screech did not bind to a stick.");
                }
                if (frame == 18)
                {
                    using var host = SignalSoloHost() ?? throw new InvalidOperationException("No Screech test host.");
                    if (!host.WaitForExit(6000) || host.ExitCode != 0)
                        throw new InvalidOperationException("The Screech test host did not close.");
                    sessionServer = OpenSoloHost(save).GetAwaiter().GetResult();
                    var actors = ExchangeCaptureAction();
                    if (!actors.Combat.Hunt.KnowsScreech)
                        throw new InvalidOperationException("The learned spell did not persist.");
                    SetWildlife(actors.Creatures);
                }
                if (frame == 21)
                {
                    Thread.Sleep(115);
                    var pose = ExchangeCaptureAction().Creatures.Single(mob => mob.Id == 0);
                    castDistance = DistanceTo(pose);
                    if (!TryUseHeldItem(MouseButton.Right))
                        throw new InvalidOperationException("The bound stick could not trigger Screech.");
                    var active = ExchangeCaptureAction(CombatNotice.ScreechCast);
                    if (!active.Combat.HasScreech || active.Combat.Embers != 1 || active.Combat.Travel.RuneDust != 1 ||
                        active.Combat.Mana > 81)
                        throw new InvalidOperationException("Screech did not spend its costs or start its aura.");
                }
                if (frame is >= 22 and <= 64)
                {
                    Thread.Sleep(57);
                    if (frame == 24)
                        HandleCommand("/cast screech");
                    var seen = ExchangeCaptureAction(frame == 24 ? CombatNotice.ScreechCooldown : CombatNotice.None);
                    SetWildlife(seen.Creatures);
                    var boar = seen.Creatures.Single(mob => mob.Id == 0);
                    if (frame < 38 && seen.Combat.Health != 100)
                        throw new InvalidOperationException("The frightened Briarback struck before the aura expired.");
                    woken |= DistanceTo(boar) >= castDistance + 0.7;
                }
                if (frame == 65 && !woken)
                    throw new InvalidOperationException("Screech did not drive the attacking Briarback away.");
                animationTime += 0.125;
                AnimateWildlife(0.125);
                ViewPlayer();
            });
        }
        finally
        {
            using var host = SignalSoloHost();
            if (host is not null && !host.WaitForExit(6000))
                throw new InvalidOperationException("The Screech test host did not release its save.");
            File.Delete(save);
            File.Delete(save + ".tmp");
            File.Delete(save + ".lock");
            Directory.Delete(test);
        }

        double DistanceTo(CreaturePose mob) =>
            new Vector3D(mob.X - position.X, 0, mob.Z - position.Z).Length;
    }
}
