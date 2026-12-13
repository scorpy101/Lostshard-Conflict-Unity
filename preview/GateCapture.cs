using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureTravelGate(string directory)
    {
        var origin = Ground(0, 2.5f);
        var mark = Ground(0, 8.5f);
        var guest = Guid.NewGuid();
        var save = Path.Combine(Path.GetTempPath(), $"lostshard-gate-{Guid.NewGuid():N}.json");
        File.WriteAllText(save, JsonSerializer.Serialize(new
        {
            Blocks = Array.Empty<WorldBlock>(), Plots = Array.Empty<LandPlot>(),
            Travel = new[]
            {
                new { Player = PlayerIdentity.PublicId(localPlayerId), Marks = new TravelPoint?[] { mark, null, null },
                    RuneDust = 2, GateScrolls = 1, Skills = new CombatSkills(0, GateRules.MageryPoints),
                    Survival = new { Branches = 2 } }
            }
        }));
        try
        {
            using var host = new IsolatedPlaytestHost(save);
            sessionServer = host.Target;
            var opened = 0L;
            CombatStatus? openedStatus = null;
            Capture(directory, frame =>
            {
                switch (frame)
                {
                    case 7:
                        networked = true;
                        StartPlay(false);
                        EnterNetwork(ReadFromCapture(BuildAction.Read, default));
                        position = PositionAt(origin);
                        ExchangeCaptureAction();
                        AssignSlot(0, Item.Stick);
                        OpenSpellbook();
                        Press("Gate Travel");
                        break;
                    case 14:
                        Press("Learn Gate Travel scroll");
                        var learned = ExchangeCaptureAction(CombatNotice.GateLearned).Combat.Hunt;
                        if (!learned.KnowsGate || learned.GateScrolls != 0)
                            throw new InvalidOperationException("Learning Gate Travel did not consume the scroll.");
                        break;
                    case 22:
                        ToggleInventory();
                        HandleCommand("/cast Gatius Teleportus");
                        ExchangeCaptureAction(CombatNotice.GateCasting);
                        position.Z += 0.85;
                        var cancelled = ExchangeCaptureAction(CombatNotice.RecallInterrupted).Combat;
                        if (cancelled.Travel.RuneDust != 2 || cancelled.Survival.Branches != 2)
                            throw new InvalidOperationException("An interrupted Gate Travel cast cost reagents.");
                        position = PositionAt(origin);
                        ExchangeCaptureAction();
                        HandleCommand("/bind GT 1");
                        if (quickSlots[0].Spell != "Gate 1" || !TryUseHeldItem(System.Windows.Input.MouseButton.Right))
                            throw new InvalidOperationException("A stick did not cast the bound gate spell.");
                        ExchangeCaptureAction(CombatNotice.GateCasting);
                        break;
                    case >= 23 and <= 28:
                        PollGate();
                        break;
                    case 29:
                        for (var attempt = 0; attempt < 12 && !openedStatus.HasValue; attempt++)
                        {
                            Thread.Sleep(230);
                            PollGate();
                        }
                        var portal = openedStatus ?? throw new InvalidOperationException("The gate cast did not finish.");
                        if (portal.Travel.Gate != origin || portal.Travel.RuneDust != 1 || portal.Survival.Branches != 1)
                            throw new InvalidOperationException("The gate failed to open at the origin or consume its reagents.");
                        var guestOrigin = new PlayerPose(guest, origin.X, origin.Y, origin.Z, 0, 0, 0);
                        var crossed = Enter(guestOrigin, CombatIntent.UseGate);
                        if (crossed.Notice != CombatNotice.GateTraversed || crossed.Travel.Relocation != mark ||
                            crossed.Travel.Gate != mark)
                            throw new InvalidOperationException("A guest could not use the other player's gate.");
                        var guestMark = guestOrigin with { X = mark.X, Y = mark.Y, Z = mark.Z };
                        Thread.Sleep(510);
                        if (Enter(guestMark, CombatIntent.UseGate).Travel.Relocation != origin)
                            throw new InvalidOperationException("The gate was not usable in both directions.");
                        break;
                    case 73:
                        var wait = opened + GateRules.OpenMilliseconds - Environment.TickCount64 + 75;
                        if (wait > 0)
                            Thread.Sleep((int)wait);
                        QueueCombat(CombatIntent.UseGate);
                        if (ExchangeCaptureAction(CombatNotice.GateMissing).Combat.Travel.Gate.HasValue)
                            throw new InvalidOperationException("The gate remained usable after expiring.");
                        break;
                }

                if (playing)
                {
                    ViewPlayer();
                    if (frame >= 29)
                    {
                        var center = PositionAt(origin) + new Vector3D(0, 1.08, 0);
                        var eye = center + new Vector3D(Math.Sin(frame * 0.10) * 1.0, 0.34, -4.7);
                        gateFacing.Angle = Math.Atan2(eye.X - origin.X, eye.Z - origin.Z) * 180 / Math.PI;
                        SetCamera(eye, center - eye, 59);
                    }
                }
                else
                    View(frame / 8.0);
            });

            void PollGate()
            {
                var state = ExchangeCaptureAction().Combat;
                if (state.Notice != CombatNotice.GateOpened)
                    return;
                openedStatus = state;
                opened = Environment.TickCount64;
            }
        }
        finally
        {
            File.Delete(save);
            File.Delete(save + ".tmp");
            File.Delete(save + ".lock");
        }

        void Press(string caption) => FindCaptureButton(inventoryPanel, caption)
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        CombatStatus Enter(PlayerPose pose, CombatIntent intent) =>
            PresenceWire.ExchangeAsync(pose, intent, server: sessionServer).GetAwaiter().GetResult().Combat;
        static TravelPoint Ground(float x, float z) => new(x, (float)WorldTerrain.GroundAt(x, z), z);
        static Point3D PositionAt(TravelPoint point) => new(point.X, point.Y, point.Z);
    }
}
