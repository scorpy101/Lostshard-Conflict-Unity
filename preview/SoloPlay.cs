using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private Process? soloHost;
    private ServerTarget? soloTarget;
    private string? soloSave;
    private string soloProfileName = "default";
    private bool soloStarting;

    private async Task JoinSolo(string? world = null, bool create = false)
    {
        if (networkBusy || soloStarting || startingManagedHost || !ConfirmAccountName())
            return;
        soloStarting = true;
        joinStatus.Text = "Opening your solo world…";
        var epoch = networkEpoch;
        try
        {
            var save = SoloSavePath(world);
            var target = await OpenSoloHost(save, generate: create);
            var snapshot = await ConstructionWire.RequestAsync(BuildAction.Read, server: target);
            await RegisterAccountName(target);
            if (epoch == networkEpoch && !playing)
                BeginWorld(target, snapshot, world);
            else
                StopSoloHost();
        }
        catch (Exception error) when (error is IOException or Win32Exception or SocketException or
            TimeoutException or OperationCanceledException or InvalidOperationException)
        {
            Console.Error.WriteLine($"[{DateTimeOffset.Now:O}] Solo world startup failed: {error}");
            StopSoloHost();
            if (epoch == networkEpoch && !playing)
                joinStatus.Text = error.Message;
        }
        finally
        {
            soloStarting = false;
        }
    }

    private string SoloSavePath(string? world) => world is null ? Path.Combine(SoloRoot, "world.json") :
        Path.Combine(SoloRoot, "worlds", world, "world.json");

    private async Task<ServerTarget> OpenSoloHost(string save, bool generate = false)
    {
        if (soloHost is { HasExited: false } && soloTarget is not null && soloSave == save)
            return soloTarget;
        using (var previous = SignalSoloHost())
            if (previous is not null)
                await previous.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(8));

        var start = new ProcessStartInfo(ServerExecutable())
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true
        };
        start.ArgumentList.Add("--solo-host");
        start.ArgumentList.Add(PlayerIdentity.PublicId(localPlayerId).ToString());
        start.ArgumentList.Add("--save");
        start.ArgumentList.Add(save);
        if (generate)
            start.ArgumentList.Add("--generate-world");

        soloHost = Process.Start(start) ?? throw new IOException("Could not start the solo host.");
        var ready = await soloHost.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(12));
        if (!int.TryParse(ready, out var port) || port is < 1 or > 65535)
            throw new IOException("The solo world could not open. Close any other copy using this profile and retry.");
        soloSave = save;
        return soloTarget = ServerTarget.Solo(port);
    }

    private static string ServerExecutable()
    {
        var executable = Environment.GetEnvironmentVariable("LOSTSHARD_SOLO_SERVER")
            ?? Path.Combine(AppContext.BaseDirectory, "server", "Lostshard.Server.exe");
        return File.Exists(executable) ? executable :
            throw new FileNotFoundException("Open Lostshard using the desktop shortcut to prepare the server.");
    }

    private void StopSoloHost() => SignalSoloHost()?.Dispose();

    private Process? SignalSoloHost()
    {
        var host = soloHost;
        soloHost = null;
        soloTarget = null;
        soloSave = null;
        if (host is not null)
        {
            try { host.StandardInput.Close(); }
            catch (IOException) { }
        }
        return host;
    }

    private void CaptureSolo(string directory)
    {
        var testDirectory = Path.Combine(Path.GetTempPath(), "lostshard-solo-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(testDirectory);
        var save = Path.Combine(testDirectory, "world.json");
        try
        {
            sessionServer = OpenSoloHost(save).GetAwaiter().GetResult();
            var unauthorized = LocalPose() with { Id = Guid.NewGuid() };
            try
            {
                PresenceWire.ExchangeAsync(unauthorized, server: sessionServer).GetAwaiter().GetResult();
                throw new InvalidOperationException("The solo host admitted another identity.");
            }
            catch (IOException) { }
            clanAlias = "Solo Tester";
            RegisterAccountName(sessionServer).GetAwaiter().GetResult();
            var rename = PresenceWire.ExchangeAsync(LocalPose(), CombatIntent.RegisterName, "Other Name", sessionServer)
                .GetAwaiter().GetResult();
            if (rename.Combat.Notice != CombatNotice.NameRejected)
                throw new InvalidOperationException("The profile allowed an immediate second name.");
            Capture(directory, CaptureControlsFrame);
            Thread.Sleep(2600);
            position = new System.Windows.Media.Media3D.Point3D(-11.2, GroundAt(-11.2, 5.4), 5.4);
            QueueCombat(CombatIntent.CraftTimberBlocks);
            ExchangeCaptureAction(CombatNotice.Crafted);

            var foundation = CellAt(new System.Windows.Media.Media3D.Point3D(-10.875, GroundAt(-10.875, 3.375), 3.375));
            var block = new WorldBlock(foundation.X, foundation.Y, foundation.Z, 0);
            if (ReadFromCapture(BuildAction.Claim, default).Notice != BuildNotice.Changed ||
                ReadFromCapture(BuildAction.Place, block).Notice != BuildNotice.Changed)
                throw new InvalidOperationException("Could not claim and build in the solo world.");

            using (var first = SignalSoloHost() ?? throw new InvalidOperationException("The solo host did not start."))
            {
                if (!first.WaitForExit(6000) || first.ExitCode != 0)
                    throw new InvalidOperationException("The solo host did not shut down cleanly.");
            }
            sessionServer = OpenSoloHost(save).GetAwaiter().GetResult();
            RegisterAccountName(sessionServer).GetAwaiter().GetResult();
            var reopened = ExchangeCaptureAction();
            var world = ConstructionWire.RequestAsync(BuildAction.Read, server: sessionServer).GetAwaiter().GetResult();
            if ((reopened.Combat.Survival.Tools & ToolsOwned.StonePick) == 0 || reopened.Combat.Survival.Mining != 1 ||
                reopened.Combat.TradeSkills.Blacksmithy == 0 ||
                world.Blocks?.Contains(block) != true ||
                world.Plots?.Any(plot => plot.Owner == PlayerIdentity.PublicId(localPlayerId)) != true)
                throw new InvalidOperationException("Solo progression, construction, or claim did not survive restarting the host.");
        }
        finally
        {
            using var host = SignalSoloHost();
            if (host is not null && !host.WaitForExit(6000))
                throw new InvalidOperationException("The solo host did not release its save.");
            foreach (var file in new[] { save, save + ".tmp", save + ".lock" })
                File.Delete(file);
            Directory.Delete(testDirectory);
        }
    }
}
