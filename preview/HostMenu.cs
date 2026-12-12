using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Controls;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private Process? managedHost;
    private bool startingManagedHost;
    private ServerTarget? managedTarget;
    private string managedAddresses = "";
    private string managedInvite = "";

    private async Task OpenHostMenu()
    {
        if (networkBusy || soloStarting || startingManagedHost)
            return;
        if (managedHost is { HasExited: false } && managedTarget is not null)
        {
            DrawHostMenu();
            return;
        }

        CloseManagedHost();
        var epoch = networkEpoch;
        startingManagedHost = true;
        joinStatus.Text = "Starting your private LAN server…";
        var error = "";
        try
        {
            await StartManagedHost();
        }
        catch (Exception problem) when (problem is IOException or Win32Exception or SocketException or
            TimeoutException or OperationCanceledException or InvalidOperationException)
        {
            Console.Error.WriteLine($"[{DateTimeOffset.Now:O}] Private server startup failed: {problem}");
            CloseManagedHost();
            error = "The server could not start. Close another standalone server using this world or port and try again.";
        }
        finally
        {
            startingManagedHost = false;
        }

        if (epoch != networkEpoch)
            return;
        if (error.Length == 0)
            DrawHostMenu();
        else
            joinStatus.Text = error;
    }

    private async Task StartManagedHost(string? save = null, int? port = null, bool enableOperator = true)
    {
        if (save is null && SavedPlaytestMode)
            save = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "LostshardStandalone", $"saved-playtest-server-v{Handshake.Version}.json");
        var start = new ProcessStartInfo(ServerExecutable())
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true
        };
        start.ArgumentList.Add("--managed-host");
        start.ArgumentList.Add("--lan");
        if (save is null)
            start.ArgumentList.Add("--generate-world");
        if (enableOperator)
        {
            start.ArgumentList.Add("--operator");
            start.ArgumentList.Add(soloProfileName);
        }
        if (save is not null)
        {
            start.ArgumentList.Add("--save");
            start.ArgumentList.Add(save);
        }
        if (port is { } requested)
            start.Environment["LOSTSHARD_PORT"] = requested.ToString();

        var host = Process.Start(start) ?? throw new IOException("Could not start the multiplayer server.");
        managedHost = host;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        var ready = await host.StandardOutput.ReadLineAsync(timeout.Token);
        if (ready?.StartsWith("Lostshard server listening on ", StringComparison.Ordinal) != true)
            throw new IOException("The multiplayer server did not open its listening port.");
        var addresses = await host.StandardOutput.ReadLineAsync(timeout.Token) ?? "";
        var invite = await host.StandardOutput.ReadLineAsync(timeout.Token) ?? "";
        if (!ServerTarget.TryInvite("127.0.0.1", invite, out var target, port))
            throw new IOException("The multiplayer server did not issue a valid private invitation.");
        await ConstructionWire.RequestAsync(BuildAction.Read, server: target);
        if (managedHost != host)
            throw new OperationCanceledException();

        managedAddresses = addresses;
        managedInvite = invite;
        managedTarget = target;
    }

    private void DrawHostMenu()
    {
        panel.Children.Clear();
        joinStatus.Text = "";
        panel.Children.Add(Label("Private server is running", 23, "#F2E2B4"));
        var help = Label("Share the LAN address and invitation with players on your network.", 13, "#CDE4D9");
        help.TextWrapping = TextWrapping.Wrap;
        panel.Children.Add(help);
        panel.Children.Add(Label("LAN address", 13, "#E8F3EF"));
        panel.Children.Add(new TextBox { Text = managedAddresses, IsReadOnly = true });
        panel.Children.Add(Label("Invitation", 13, "#E8F3EF"));
        panel.Children.Add(new TextBox { Text = managedInvite, IsReadOnly = true });
        AddButton("Join my server", () => _ = JoinServer(managedTarget));
        AddButton("Back to character", ShowCreator);
        AddButton("Stop server", () =>
        {
            CloseManagedHost();
            ShowCreator();
        });
        panel.Children.Add(joinStatus);
    }

    private void CloseManagedHost() => SignalManagedHost()?.Dispose();

    private Process? SignalManagedHost()
    {
        var host = managedHost;
        managedHost = null;
        managedTarget = null;
        managedAddresses = managedInvite = "";
        if (host is not null)
        {
            try { host.StandardInput.Close(); }
            catch (IOException) { }
        }
        return host;
    }
}
