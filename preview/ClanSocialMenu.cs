using System.IO;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly TextBlock clanChatHud = new()
    {
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Bottom,
        Margin = new Thickness(17, 0, 0, 60),
        Padding = new Thickness(10, 5, 10, 5),
        MaxWidth = 390,
        TextWrapping = TextWrapping.Wrap,
        Background = Brush("#E017262B"),
        Foreground = Brush("#C4E8CD"),
        Visibility = Visibility.Collapsed,
        IsHitTestVisible = false
    };
    private ClanSocialSnapshot? clanSocial;
    private bool clanSocialOpen;
    private bool clanSocialBusy;
    private ClanSocialQuery? queuedClanSocial;
    private string clanAlias = "Adventurer";
    private string clanDraft = "";
    private string clanSocialNotice = "";
    private Guid chosenClanMate;
    private long nextClanSocial;
    private long hideClanChat;
    private long seenChatSequence;
    private TextBox? clanChatInput;

    private void ClearClanSocial()
    {
        clanSocial = null;
        clanSocialOpen = clanSocialBusy = false;
        clanDraft = clanSocialNotice = "";
        chosenClanMate = Guid.Empty;
        nextClanSocial = hideClanChat = seenChatSequence = 0;
        queuedClanSocial = null;
        clanChatInput = null;
        clanChatHud.Visibility = Visibility.Collapsed;
    }

    private void ToggleClanSocial()
    {
        if (inventoryOpen && clanSocialOpen)
        {
            ToggleInventory();
            return;
        }
        if (!inventoryOpen)
            ToggleInventory();
        OpenClanSocial();
    }

    private void OpenClanSocial()
    {
        travelMenu = marketMenu = craftingMenu = bankMenu = clanMenu = false;
        clanSocialOpen = true;
        inventoryPanel.Width = 412;
        nextClanSocial = 0;
        DrawClanSocial();
    }

    private void DrawClanSocial()
    {
        var restoreFocus = clanChatInput?.IsKeyboardFocusWithin == true;
        var caret = clanChatInput?.CaretIndex ?? clanDraft.Length;
        var controls = new StackPanel();
        controls.Children.Add(Label("Clan chat and Rally", 22, "#F2E2B4"));
        if (clanStatus.Role == ClanRole.None)
        {
            controls.Children.Add(Label("Join a clan to use its private channel.", 13, "#CDE4D9"));
        }
        else
        {
            var log = new StackPanel { MinHeight = 77 };
            var messages = (clanSocial?.Messages ?? []).Reverse().ToArray();
            var pager = new MenuPager("clan messages");
            pager.PageChanged += FillLog;
            controls.Children.Add(log);
            controls.Children.Add(pager);
            FillLog();
            var entry = new TextBox { Text = clanDraft, MaxLength = ClanSocialWire.MessageLimit,
                Padding = new Thickness(6), Margin = new Thickness(0, 5, 0, 0) };
            clanChatInput = entry;
            entry.TextChanged += (_, _) => clanDraft = entry.Text;
            entry.KeyDown += (_, e) =>
            {
                if (e.Key != Key.Enter)
                    return;
                QueueSocial(ClanSocialAction.Speak, clanDraft);
                e.Handled = true;
            };
            controls.Children.Add(entry);
            AddInventoryAction(controls, "Send to clan", () => QueueSocial(ClanSocialAction.Speak, clanDraft));
            controls.Children.Add(Label("Rally costs 35 mana and two rune dust.", 13, "#CDE4D9"));
            var mates = (clanSocial?.Mates ?? []).Where(mate => mate.AcceptsRally).ToArray();
            if (mates.Length > 0)
            {
                var names = new ComboBox
                {
                    ItemsSource = mates,
                    DisplayMemberPath = nameof(ClanMate.Name),
                    SelectedIndex = Math.Max(0, Array.FindIndex(mates, mate => mate.Id == chosenClanMate)),
                    Margin = new Thickness(0, 3, 0, 0)
                };
                names.SelectionChanged += (_, _) =>
                {
                    if (names.SelectedItem is ClanMate member)
                        chosenClanMate = member.Id;
                };
                controls.Children.Add(names);
                AddInventoryAction(controls, "Rally to selected clanmate", () =>
                {
                    if (names.SelectedItem is ClanMate member)
                        QueueSocial(ClanSocialAction.Rally, target: member.Id);
                });
            }
            else
            {
                controls.Children.Add(Label("No clanmates are available to rally to.", 13, "#E8F3EF"));
            }
            if (clanSocial is { } social)
                AddInventoryAction(controls, social.AcceptsRally ? "Allow incoming Rally: On" : "Allow incoming Rally: Off",
                    () => QueueSocial(ClanSocialAction.ToggleRally));

            void FillLog()
            {
                const int pageSize = 3;
                var start = pager.Start(messages.Length, pageSize);
                log.Children.Clear();
                foreach (var line in messages.Skip(start).Take(pageSize).Reverse())
                {
                    var message = Label($"{line.Speaker}: {line.Text}", 13, "#E8F3EF");
                    message.TextWrapping = TextWrapping.Wrap;
                    log.Children.Add(message);
                }
                if (log.Children.Count == 0)
                    log.Children.Add(Label("No messages yet.", 13, "#CDE4D9"));
            }
        }
        if (clanSocialNotice.Length > 0)
        {
            var status = Label(clanSocialNotice, 13, "#FFD597");
            status.TextWrapping = TextWrapping.Wrap;
            controls.Children.Add(status);
        }
        AddInventoryAction(controls, "Back to clan", OpenClanFromInventory);
        inventoryPanel.Child = controls;
        if (restoreFocus && clanChatInput is { } input)
        {
            input.Loaded += (_, _) =>
            {
                input.Focus();
                input.CaretIndex = Math.Min(caret, input.Text.Length);
            };
        }
    }

    private void QueueSocial(ClanSocialAction action, string? message = null, Guid target = default)
    {
        if (!networked || queuedClanSocial is not null)
            return;
        queuedClanSocial = new ClanSocialQuery(localPlayerId, action, clanAlias, message, target);
        nextClanSocial = 0;
        PollClanSocial();
    }

    private void PollClanSocial()
    {
        if (Environment.TickCount64 > hideClanChat)
            clanChatHud.Visibility = Visibility.Collapsed;
        if (!networked || clanSocialBusy || clanStatus.Role == ClanRole.None ||
            Environment.TickCount64 < nextClanSocial)
            return;
        var query = queuedClanSocial ?? new ClanSocialQuery(localPlayerId, ClanSocialAction.Read, clanAlias);
        queuedClanSocial = null;
        _ = ReadClanSocial(query);
    }

    private async Task ReadClanSocial(ClanSocialQuery query)
    {
        var epoch = networkEpoch;
        clanSocialBusy = true;
        try
        {
            var revision = await ClanSocialWire.RequestAsync(query, sessionServer);
            if (epoch == networkEpoch)
                PresentClanSocial(revision);
        }
        catch (Exception error) when (error is IOException or SocketException or OperationCanceledException)
        {
            if (epoch == networkEpoch && clanSocialOpen)
            {
                clanSocialNotice = "Clan channel unavailable.";
                DrawClanSocial();
            }
        }
        finally
        {
            if (epoch == networkEpoch)
            {
                clanSocialBusy = false;
                nextClanSocial = queuedClanSocial is null ? Environment.TickCount64 + 850 : 0;
            }
        }
    }

    private void PresentClanSocial(ClanSocialSnapshot status)
    {
        var previous = clanSocial;
        var changed = previous is null || previous.ClanId != status.ClanId ||
            previous.AcceptsRally != status.AcceptsRally || !previous.Mates.AsSpan().SequenceEqual(status.Mates) ||
            !previous.Messages.AsSpan().SequenceEqual(status.Messages);
        clanSocial = status;
        var recent = status.Messages.LastOrDefault();
        if (recent is not null && (previous?.ClanId != status.ClanId || recent.Sequence > seenChatSequence))
        {
            seenChatSequence = recent.Sequence;
            clanChatHud.Text = $"Clan · {recent.Speaker}: {recent.Text}";
            hideClanChat = Environment.TickCount64 + 9_000;
            clanChatHud.Visibility = Visibility.Visible;
        }
        var message = status.Result switch
        {
            ClanSocialResult.Sent => "Sent to your clan.",
            ClanSocialResult.InvalidText => "Enter a message between 1 and 120 characters.",
            ClanSocialResult.TooFast => "Wait before sending another message.",
            ClanSocialResult.Unavailable => "That clanmate is unavailable.",
            ClanSocialResult.Busy => "Wait for the current action or travel cooldown.",
            ClanSocialResult.NoMana => "Rally requires 35 mana.",
            ClanSocialResult.NoDust => "Rally requires two rune dust.",
            ClanSocialResult.Blocked => "There is no permitted landing near your clanmate.",
            ClanSocialResult.Casting => "Casting Rally. Hold still.",
            ClanSocialResult.RallyEnabled => "Clanmates can now rally to you.",
            ClanSocialResult.RallyDisabled => "Clanmates can no longer rally to you.",
            ClanSocialResult.NoSession => "Wait for the server connection.",
            ClanSocialResult.NoClan => "Join a clan to use its private channel.",
            _ => ""
        };
        if (status.Result == ClanSocialResult.Sent)
            clanDraft = "";
        if (message.Length > 0)
            clanSocialNotice = message;
        if (status.Result == ClanSocialResult.Casting)
        {
            if (inventoryOpen && clanSocialOpen)
                ToggleInventory();
            sparringNotice = message;
            sparringGlow = 2.35;
        }
        if (clanSocialOpen && (changed || message.Length > 0))
            DrawClanSocial();
    }

    private void CaptureRallyFrame(int frame)
    {
        if (frame == 6)
        {
            StartPlay(false);
            EnterNetwork(ReadFromCapture(BuildAction.Read, default));
            position = new Point3D(2.6, GroundAt(2.6, 24.9), 24.9);
            yaw = 0;
            pitch = -0.11;
            ToggleCamera();
        }
        if (!playing)
        {
            View(frame / 8.0);
            return;
        }

        var local = LocalPose();
        var t = Math.Clamp((frame - 20) / 21f, 0, 1);
        var x = 1.8f - 17.7f * t;
        var z = 24.1f - 6.4f * t;
        var friend = local with { Id = capturePlayerId, X = x, Z = z, Y = (float)GroundAt(x, z), Outfit = 3211 };
        if (frame == 17)
            ToggleClanSocial();
        var reply = Task.Run(async () =>
        {
            var action = frame == 8 ? CombatIntent.ClanFound
                : frame == 12 ? CombatIntent.ClanInvite : CombatIntent.None;
            await PresenceWire.ExchangeAsync(friend, frame == 14 ? CombatIntent.ClanAccept : CombatIntent.None);
            var current = await PresenceWire.ExchangeAsync(local, action, frame == 8 ? "Silver Fern" : "");
            if (frame is 17 or 43)
                await ClanSocialWire.RequestAsync(new ClanSocialQuery(friend.Id, ClanSocialAction.Read, "Scout"));
            if (frame == 20)
                await ClanSocialWire.RequestAsync(new ClanSocialQuery(friend.Id,
                    ClanSocialAction.Speak, "Scout", "I am west of Blue Gate. Rally to me."));
            if (frame == 32)
                await ClanSocialWire.RequestAsync(new ClanSocialQuery(local.Id,
                    ClanSocialAction.Speak, "Captain", "On my way."));
            var social = await ClanSocialWire.RequestAsync(new ClanSocialQuery(local.Id,
                frame == 47 ? ClanSocialAction.Rally : ClanSocialAction.Read, "Captain",
                Target: PlayerIdentity.PublicId(friend.Id)));
            if (frame == 65 && current.Combat.Travel.RuneDust == 4)
            {
                await Task.Delay(1250);
                await PresenceWire.ExchangeAsync(friend);
                await PresenceWire.ExchangeAsync(local);
                await Task.Delay(1250);
                await PresenceWire.ExchangeAsync(friend);
                current = await PresenceWire.ExchangeAsync(local);
            }
            return (current, social);
        }).GetAwaiter().GetResult();

        if (frame == 26 && reply.social.Messages.All(line => !line.Text.Contains("Rally to me.", StringComparison.Ordinal)) ||
            frame == 47 && reply.social.Result != ClanSocialResult.Casting ||
            frame == 65 && (reply.current.Combat.Travel.RuneDust != 2 || position.X > -10 &&
                reply.current.Combat.Travel.Relocation is null))
            throw new InvalidOperationException($"Clan Rally capture failed at {frame}: {reply.social.Result}.");

        PresentSparring(reply.current.Combat);
        PresentClanSocial(reply.social);
        SetRemotePlayers(reply.current.Players);
        if (frame == 66)
        {
            var toward = new Vector3D(friend.X - position.X, 0, friend.Z - position.Z);
            yaw = Math.Atan2(toward.X, toward.Z);
            pitch = -0.15;
        }
        AnimateRemotePlayers(0.125);
        DrawSparring(0.125);
        ViewPlayer();
    }
}
