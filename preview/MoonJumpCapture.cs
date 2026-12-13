using System.IO;
using System.Text.Json;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureMoonJump(string directory)
    {
        var scratch = Path.Combine(Path.GetTempPath(), "lostshard-moon-jump-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(scratch);
        var save = Path.Combine(scratch, "world.json");
        File.WriteAllText(save, JsonSerializer.Serialize(new
        {
            Blocks = Array.Empty<WorldBlock>(), Plots = Array.Empty<LandPlot>(),
            Travel = new[]
            {
                new { Player = PlayerIdentity.PublicId(localPlayerId), Marks = new TravelPoint?[3],
                    RuneDust = 2, Feathers = 2, Skills = new { Magery = MoonJumpRules.MageryRequired },
                    Survival = new { Branches = 1 } }
            }
        }));
        try
        {
            using var host = new IsolatedPlaytestHost(save);
            sessionServer = host.Target;
            networked = captureServer = true;
            StartPlay(false);
            EnterNetwork(ReadFromCapture(BuildAction.Read, default));
            starterGuideEnabled = false;
            thirdPerson = true;
            var footing = GroundPoint(0.4, 4.5);
            position = footing;
            var peak = footing.Y;
            var castAt = 0L;
            Capture(directory, frame =>
            {
                if (frame == 0)
                {
                    var untrained = LocalPose() with { Id = Guid.NewGuid() };
                    if (PresenceWire.ExchangeAsync(untrained, CombatIntent.MoonJump, server: sessionServer)
                        .GetAwaiter().GetResult().Combat.Notice != CombatNotice.MoonJumpNeedsMagery)
                        throw new InvalidOperationException("An untrained caster was allowed to use Moon Jump.");
                    HandleCommand("/cast moon jump");
                    var cast = ExchangeCaptureAction(CombatNotice.MoonJumpCast).Combat;
                    if (!cast.HasMoonJump || cast.Hunt.Feathers != 1 || cast.Travel.RuneDust != 1 ||
                        cast.Mana > 50 || cast.Magery != MoonJumpRules.MageryRequired + 1)
                        throw new InvalidOperationException("Moon Jump did not charge its costs and activate from chat.");
                    castAt = Environment.TickCount64;
                    AssignSlot(0, Item.Stick);
                    SetHotbarSlot(0);
                    HandleCommand("/bind jump");
                    if (quickSlots[0].Spell != "Moon Jump" || !TryUseHeldItem(MouseButton.Right))
                        throw new InvalidOperationException("Moon Jump could not be bound to the selected stick.");
                    ExchangeCaptureAction(CombatNotice.MoonJumpCooldown);
                    Jump();
                }
                if (frame < 22)
                {
                    for (var step = 0; step < 4; step++)
                        Step(0, 0, 3.7, 0.0125);
                    peak = Math.Max(peak, position.Y);
                }
                if (frame == 22)
                {
                    if (peak - footing.Y < 2.2)
                        throw new InvalidOperationException("The active spell did not increase the playable jump height.");
                    var wait = (int)Math.Max(0, castAt + MoonJumpRules.CooldownMs + 100 - Environment.TickCount64);
                    Thread.Sleep(wait);
                    if (!TryUseHeldItem(MouseButton.Right))
                        throw new InvalidOperationException("The bound stick could not cast Moon Jump.");
                    var recast = ExchangeCaptureAction(CombatNotice.MoonJumpCast).Combat;
                    if (!recast.HasMoonJump || recast.Hunt.Feathers != 0 || recast.Travel.RuneDust != 0)
                        throw new InvalidOperationException("The bound cast did not spend the same reagents as chat.");
                }
                animationTime += 0.075;
                ViewPlayer();
                var focus = footing + new Vector3D(0, 1.55, 0);
                var eye = focus + new Vector3D(2.3, 1.3, -4.2);
                SetCamera(eye, focus - eye, 64);
            });
        }
        finally
        {
            foreach (var file in new[] { save, save + ".tmp", save + ".lock" })
                File.Delete(file);
            Directory.Delete(scratch);
        }
    }
}
