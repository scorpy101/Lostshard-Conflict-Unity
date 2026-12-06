using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private void CaptureHostMenu(string directory)
    {
        var adventurer = new PlayerPose(Guid.NewGuid(), 0, 0, 1.5f, 0, 0, 0);
        var eye = new System.Numerics.Vector3(0, PlayerPose.StandingEyeHeight, 0);
        var distance = CombatAim.HitAdventurer(eye, System.Numerics.Vector3.UnitZ, adventurer, 0.2f);
        for (var species = 0; species < 4; species++)
        {
            var appearance = new Wardrobe();
            appearance.Species.Selected = species;
            var other = adventurer with { Outfit = appearance.Encode(), Dyes = species };
            if (CombatAim.HitAdventurer(eye, System.Numerics.Vector3.UnitZ, other, 0.2f) != distance)
                throw new InvalidOperationException("Species cosmetics changed the common player hitbox.");
        }
        var test = Path.Combine(Path.GetTempPath(), "lostshard-host-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(test);
        var save = Path.Combine(test, "server.json");
        soloProfileName = "host-qa-" + Guid.NewGuid().ToString("N")[..12];
        localPlayerId = LoadProfile(soloProfileName);
        var profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "LostshardStandalone", "profiles", soloProfileName + ".id");
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();

        try
        {
            Capture(directory, frame =>
            {
                switch (frame)
                {
                    case 0:
                        FindCaptureButton(panel, "Host Server");
                        break;
                    case 12:
                        StartManagedHost(save, port).GetAwaiter().GetResult();
                        var invitation = managedInvite;
                        if (!ServerTarget.TryInvite("127.0.0.1", invitation, out var guestTarget, port))
                            throw new InvalidOperationException("A guest could not use the host invitation.");
                        var guestLook = new Wardrobe();
                        guestLook.Species.Selected = 3;
                        guestLook.Shirt.Dye = 5;
                        guestLook.Pants.Dye = 2;
                        guestLook.Pack.Selected = 2;
                        guestLook.Pack.Dye = 6;
                        var guest = LocalPose() with { Id = Guid.NewGuid(), Outfit = guestLook.Encode(), Dyes = guestLook.Dyes };
                        using (var channel = PresenceWire.OpenChannelAsync(guestTarget).GetAwaiter().GetResult())
                        {
                            var firstPoll = channel.ExchangeAsync(guest).GetAwaiter().GetResult();
                            var joined = channel.ExchangeAsync(guest, CombatIntent.Operator, "/tp chaos").GetAwaiter().GetResult();
                            if (firstPoll.Combat.Health == 0 || joined.Combat.IsOperator ||
                                joined.Combat.OperatorReply != "Operator permission required.")
                                throw new InvalidOperationException("The persistent guest session did not preserve player permissions.");
                            var witness = guest with { Id = Guid.NewGuid(), Outfit = 0, Dyes = 0 };
                            var visible = PresenceWire.ExchangeAsync(witness, server: guestTarget).GetAwaiter().GetResult();
                            var sent = visible.Players.Single(other => other.Id == PlayerIdentity.PublicId(guest.Id));
                            var received = Wardrobe.Decode(sent.Outfit, sent.Dyes);
                            if (received.Species.Selected != 3 || received.Shirt.Dye != 5 || received.Pants.Dye != 2 ||
                                received.Pack.Selected != 2 || received.Pack.Dye != 6 || received.Scarf.Selected != 1)
                                throw new InvalidOperationException("The guest's appearance did not survive the protocol round trip.");
                            var world = ConstructionWire.RequestAsync(BuildAction.Read, server: guestTarget).GetAwaiter().GetResult();
                            if (world.Blocks is null || channel.ExchangeAsync(guest).GetAwaiter().GetResult().Combat.Health == 0)
                                throw new InvalidOperationException("A guest could not read construction while connected to presence.");
                        }
                        // Render a placeholder instead of publishing the test invitation.
                        managedInvite = "Private invitation";
                        DrawHostMenu();
                        FindCaptureButton(panel, "Join my server");
                        managedInvite = invitation;
                        break;
                    case 30:
                        sessionServer = managedTarget!;
                        networked = true;
                        StartPlay(false);
                        EnterNetwork(ReadFromCapture(BuildAction.Read, default));
                        starterGuideEnabled = false;
                        QueueCombat(CombatIntent.Operator, "/tp chaos");
                        var chaos = ExchangeCaptureAction();
                        if (!chaos.Combat.IsOperator || chaos.Combat.Travel.Relocation is not { } destination ||
                            destination != ChaosCavern.Spawn)
                            throw new InvalidOperationException($"The host could not teleport to Chaos: {chaos.Combat.OperatorReply}");
                        yaw = Math.PI;
                        pitch = 0.01;
                        break;
                    case 38:
                        ToggleCamera();
                        if (!thirdPerson || frontCamera)
                            throw new InvalidOperationException("The first F5 did not select the rear camera.");
                        break;
                    case 47:
                        ToggleCamera();
                        if (!thirdPerson || !frontCamera)
                            throw new InvalidOperationException("The second F5 did not select the front camera.");
                        break;
                    case 56:
                        ToggleCamera();
                        if (thirdPerson)
                            throw new InvalidOperationException("The third F5 did not restore first person.");
                        break;
                    case 59:
                        if (!Visit(TownLayout.AshBankX, TownLayout.AshBankZ).Bank.AtBank)
                            throw new InvalidOperationException("The Chaos banker was unreachable.");
                        break;
                    case 62:
                        QueueCombat(CombatIntent.Operator, "/tp order");
                        if (ExchangeCaptureAction().Combat.Travel.Relocation?.X != WorldSites.BlueX)
                            throw new InvalidOperationException("The host could not return to Order.");
                        break;
                    case 65:
                        if (!Visit(TownLayout.BlueBankX, TownLayout.BlueBankZ).Bank.AtBank)
                            throw new InvalidOperationException("The Order banker was unreachable.");
                        break;
                    case 68:
                        if (Visit(TownLayout.OrderMarketX, TownLayout.OrderMarketZ).Market.X != TownLayout.OrderMarketX)
                            throw new InvalidOperationException("The Order market did not recognize the visitor.");
                        break;
                    case 72:
                        ShowCreator();
                        using (var host = SignalManagedHost() ?? throw new InvalidOperationException("Expected a running test host."))
                            if (!host.WaitForExit(6000) || host.ExitCode != 0)
                                throw new InvalidOperationException("Stopping the host did not release the test world.");
                        break;
                }

                if (playing)
                {
                    ExchangeCaptureAction();
                    animationTime += 0.125;
                    ViewPlayer();
                }
                else
                    View(frame * 0.125);
            });
        }
        finally
        {
            using var remaining = SignalManagedHost();
            remaining?.WaitForExit(6000);
            File.Delete(profile);
            File.Delete(save);
            File.Delete(save + ".tmp");
            File.Delete(save + ".lock");
            Directory.Delete(test);
        }
        CombatStatus Visit(float x, float z)
        {
            var floor = x == TownLayout.AshBankX ? ChaosCavern.Floor : GroundAt(x, z);
            QueueCombat(CombatIntent.Operator, FormattableString.Invariant($"/tp self {x} {floor:F4} {z}"));
            var status = ExchangeCaptureAction().Combat;
            if (status.Travel.Relocation is null)
                throw new InvalidOperationException(status.OperatorReply);
            return status;
        }
    }
}
