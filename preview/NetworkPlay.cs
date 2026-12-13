using System.IO;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Controls;
using Lostshard.Protocol;
namespace Lostshard.Preview;
internal sealed partial class Preview
{
    private readonly TextBlock joinStatus = Label("", 12, "#E6BC80");
    private readonly TextBlock networkInfo = new()
    {
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Top,
        Margin = new Thickness(17),
        Padding = new Thickness(8, 5, 8, 5),
        Background = Brush("#E017262B"),
        Foreground = Brush("#E8F3EF"),
        Visibility = Visibility.Collapsed,
        IsHitTestVisible = false
    };
    private bool networked;
    private bool networkBusy;
    private (BuildAction Action, WorldBlock Block)? queuedConstruction;
    private bool captureServer;
    private int networkEpoch;
    private long nextPoll;
    private long constructionRevision;
    private ServerTarget sessionServer = ServerTarget.Local;
    private string ServerLabel => sessionServer.IsSolo ? "Solo world" :
        sessionServer.IsLanInvite ? "Private LAN server" : "Local server";

    private async Task JoinServer(ServerTarget? server = null)
    {
        if (networkBusy || soloStarting || startingManagedHost || !ConfirmAccountName())
            return;
        var selected = server ?? ServerTarget.Local;
        var epoch = networkEpoch;
        networkBusy = true;
        joinStatus.Text = selected.IsLanInvite ? "Verifying private invitation..." : "Connecting to local server...";
        try
        {
            var snapshot = await ConstructionWire.RequestAsync(BuildAction.Read, server: selected);
            if (epoch != networkEpoch || playing)
                return;
            try { await RegisterAccountName(selected); }
            catch (IOException error)
            {
                joinStatus.Text = error.Message;
                return;
            }
            if (epoch != networkEpoch || playing)
                return;
            BeginWorld(selected, snapshot);
        }
        catch (Exception error) when (error is IOException or SocketException or OperationCanceledException)
        {
            if (epoch == networkEpoch && !playing)
                joinStatus.Text = selected.IsLanInvite ? InviteFailure(error) : "No local server responded. Choose Host Server to start one.";
        }
        finally
        {
            if (epoch == networkEpoch)
                networkBusy = false;
        }
    }

    private void BeginWorld(ServerTarget selected, BuildSnapshot snapshot, string? soloWorld = null, bool interactive = true)
    {
        sessionServer = selected;
        SelectWorldHotbar(soloWorld);
        SetWilderness(snapshot.Generation);
        networked = true;
        StartPlay(interactive);
        EnterNetwork(snapshot);
        joinStatus.Text = "";
    }

    private void EnterNetwork(BuildSnapshot snapshot)
    {
        networked = true;
        localOutfitCode = SpeciesOutfit(species);
        constructionRevision = 0;
        plotBordersVisible = false;
        AcceptSnapshot(snapshot);
        networkInfo.Text = ServerLabel + " • Shared construction";
        networkInfo.Visibility = Visibility.Collapsed;
        nextPoll = Environment.TickCount64 + 650;
    }

    private void PollServer()
    {
        if (networked && !networkBusy && Environment.TickCount64 >= nextPoll)
            _ = RefreshServer(BuildAction.Read);
    }

    private bool SubmitConstruction(BuildAction action, WorldBlock block = default)
    {
        if (networkBusy)
        {
            if (queuedConstruction is not null)
                return false;
            queuedConstruction = (action, block);
        }
        else
            _ = RefreshServer(action, block);
        return true;
    }

    private async Task RefreshServer(BuildAction action, WorldBlock block = default)
    {
        var epoch = networkEpoch;
        networkBusy = true;
        try
        {
            var snapshot = await ConstructionWire.RequestAsync(action, block, constructionRevision, localPlayerId, sessionServer);
            if (epoch != networkEpoch)
                return;
            AcceptSnapshot(snapshot);
            PresentBreakProgress(action, block, snapshot);
            ShowBuildNotice(action, snapshot.Notice);
            if (action is BuildAction.Dig or BuildAction.Remove &&
                snapshot.Notice is not (BuildNotice.Breaking or BuildNotice.Changed))
                repeatingBreak = false;
        }
        catch (Exception error) when (error is IOException or SocketException or OperationCanceledException)
        {
            if (epoch == networkEpoch)
                networkInfo.Text = ServerLabel + " offline • Retrying";
        }
        finally
        {
            if (epoch == networkEpoch)
            {
                networkBusy = false;
                nextPoll = Environment.TickCount64 + 650;
                if (queuedConstruction is { } queued)
                {
                    queuedConstruction = null;
                    _ = RefreshServer(queued.Action, queued.Block);
                }
            }
        }
    }

    private void AcceptSnapshot(BuildSnapshot snapshot)
    {
        SetWilderness(snapshot.Generation);
        constructionRevision = snapshot.Revision;
        if (snapshot.Plots is not null)
            ApplyPlots(snapshot.Plots);
        if (snapshot.Excavations is not null)
            ApplyExcavations(snapshot.Excavations);
        if (snapshot.Blocks is null)
            return;
        if (snapshot.Blocks.Length == placed.Count && snapshot.Blocks.All(block =>
            placed.TryGetValue(new Cell(block.X, block.Y, block.Z), out var previous) && previous == block.Material))
            return;
        placed.Clear();
        foreach (var block in snapshot.Blocks)
        {
            var cell = new Cell(block.X, block.Y, block.Z);
            if (block.ValidMaterial && ValidCell(cell))
                placed.TryAdd(cell, block.Material);
        }
        DrawConstruction();
    }

    private BuildSnapshot ReadFromCapture(BuildAction action, WorldBlock block) =>
        RequestFromCapture(action, block, LocalPose(), sessionServer);

    private BuildSnapshot FinishCaptureBreak(BuildAction action, WorldBlock block, PlayerPose actor)
    {
        var result = RequestFromCapture(action, block, actor, sessionServer);
        for (var strike = 1; strike < 8 && result.Notice == BuildNotice.Breaking; strike++)
        {
            Thread.Sleep(BlockStrikeIntervalMs);
            result = RequestFromCapture(action, block, actor, sessionServer);
        }
        return result;
    }

    private static BuildSnapshot RequestFromCapture(BuildAction action, WorldBlock block, PlayerPose pose, ServerTarget? server = null) =>
        Task.Run(async () =>
        {
            if (action != BuildAction.Read)
                await PresenceWire.ExchangeAsync(pose, server: server);
            return await ConstructionWire.RequestAsync(action, block, identity: pose.Id, server: server);
        }).GetAwaiter().GetResult();
}
