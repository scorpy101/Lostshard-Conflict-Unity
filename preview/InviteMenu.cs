using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private TextBox? inviteAddress;
    private PasswordBox? inviteCode;

    private void ShowInviteForm()
    {
        if (soloStarting || startingManagedHost)
            return;
        networkEpoch++;
        networkBusy = false;
        panel.Children.Clear();
        joinStatus.Text = "";
        panel.Children.Add(Label("Join private server", 23, "#F2E2B4"));
        var hint = Label("Enter the host's LAN address and the invitation they sent you.", 13, "#CDE4D9");
        hint.TextWrapping = TextWrapping.Wrap;
        panel.Children.Add(hint);
        panel.Children.Add(Label("Host address", 13, "#E8F3EF"));
        inviteAddress = new TextBox { Padding = new Thickness(6), MaxLength = 40 };
        panel.Children.Add(inviteAddress);
        panel.Children.Add(Label("Invitation", 13, "#E8F3EF"));
        inviteCode = new PasswordBox { Padding = new Thickness(6), MaxLength = 94 };
        panel.Children.Add(inviteCode);
        AddButton("Join private server", JoinFromInviteForm);
        AddButton("Back to character", ShowCreator);
        joinStatus.TextWrapping = TextWrapping.Wrap;
        panel.Children.Add(joinStatus);
    }

    private void JoinFromInviteForm()
    {
        if (inviteAddress is null || inviteCode is null ||
            !ServerTarget.TryInvite(inviteAddress.Text, inviteCode.Password, out var target))
        {
            joinStatus.Text = "Enter a private IPv4 address and a complete invitation.";
            return;
        }
        _ = JoinServer(target);
    }

    private static string InviteFailure(Exception error)
    {
        if (error is OperationCanceledException)
            return "The private host didn't respond. Ask the host to check the server and firewall.";
        if (error is System.Net.Sockets.SocketException)
            return "Could not reach the host at that address.";
        return error.Message;
    }

    private void CaptureLanFrame(int frame)
    {
        if (frame == 8)
        {
            ShowInviteForm();
            inviteAddress!.Text = "Private network host";
            inviteCode!.Password = new string('X', 22);
        }
        if (frame == 22)
        {
            var address = Environment.GetEnvironmentVariable("LOSTSHARD_CAPTURE_LAN_ADDRESS") ?? "";
            var invitation = Environment.GetEnvironmentVariable("LOSTSHARD_CAPTURE_LAN_INVITE") ?? "";
            if (!ServerTarget.TryInvite(address, invitation, out var endpoint))
                throw new InvalidOperationException("The LAN capture needs a valid private server.");
            sessionServer = endpoint!;
            var opening = ReadFromCapture(BuildAction.Read, default);
            networked = true;
            StartPlay(false);
            EnterNetwork(opening);
            position = new Point3D(2.25, GroundAt(2.25, 24), 24);
            yaw = 0.15;
            pitch = -0.14;
            ToggleCamera();
        }
        if (!playing)
        {
            View(frame / 8.0);
            return;
        }

        var progress = Math.Clamp((frame - 36) / 35f, 0, 1);
        var friendX = 3.1f - progress * 1.7f;
        var friendZ = 26.8f - progress * 1.1f;
        var actor = LocalPose();
        var friend = actor with { Id = capturePlayerId, X = friendX, Z = friendZ,
            Y = (float)GroundAt(friendX, friendZ), Yaw = (float)Math.PI, Outfit = 3641, Flags = PlayerPose.Walking };
        var update = Task.Run(async () =>
        {
            await PresenceWire.ExchangeAsync(friend, server: sessionServer);
            return await PresenceWire.ExchangeAsync(actor, server: sessionServer);
        }).GetAwaiter().GetResult();
        if (!update.Players.Any(member => member.Id == PlayerIdentity.PublicId(friend.Id)))
            throw new InvalidOperationException("The private LAN server did not share player presence.");
        SetRemotePlayers(update.Players);
        PresentSparring(update.Combat);
        AnimateRemotePlayers(0.125);
        ViewPlayer();
    }
}
