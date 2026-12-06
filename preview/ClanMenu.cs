using System.Windows;

using System.Windows.Controls;

using System.Windows.Media.Media3D;

using Lostshard.Protocol;



namespace Lostshard.Preview;



internal sealed partial class Preview

{

    private readonly TextBlock hillHud = new()

    {

        HorizontalAlignment = HorizontalAlignment.Right,

        VerticalAlignment = VerticalAlignment.Top,

        Margin = new Thickness(17, 178, 17, 0),

        Padding = new Thickness(8, 5, 8, 5),

        Background = Brush("#E017262B"),

        Foreground = Brush("#F2E2B4"),

        TextAlignment = TextAlignment.Right,

        Visibility = Visibility.Collapsed,

        IsHitTestVisible = false

    };

    private ClanStatus clanStatus;

    private bool clanMenu;

    private string clanNotice = "";

    private string typedClanName = "";

    private Guid captainCapture;

    private readonly Guid visitorCapture = Guid.NewGuid();



    private void ClearClan()

    {

        clanStatus = default;

        clanMenu = false;

        clanNotice = "";

        typedClanName = "";

        hillHud.Visibility = Visibility.Collapsed;

    }



    private void ToggleClan()

    {

        if (inventoryOpen && clanMenu)

        {

            ToggleInventory();

            return;

        }

        if (!inventoryOpen)

            ToggleInventory();

        OpenClanFromInventory();

    }



    private void OpenClanFromInventory()

    {

        travelMenu = marketMenu = craftingMenu = bankMenu = false;

        clanSocialOpen = false;

        inventoryPanel.Width = 308;

        clanMenu = true;

        DrawClanMenu();

    }



    private void DrawClanMenu()

    {

        var controls = new StackPanel();

        controls.Children.Add(Label(clanStatus.Role == ClanRole.None ? "Clans" : clanStatus.Name, 23, "#F2E2B4"));

        controls.Children.Add(Label("J Clan chat and Rally  •  F Claim Westwatch Hill", 12, "#CDE4D9"));
        if (clanStatus.Role == ClanRole.None)

        {

            controls.Children.Add(Label("Name a new clan", 13, "#CDE4D9"));

            var entry = new TextBox { Text = typedClanName, MaxLength = ClanRules.NameBytes, Padding = new Thickness(6) };

            entry.TextChanged += (_, _) => typedClanName = entry.Text;

            controls.Children.Add(entry);

            AddInventoryAction(controls, "Found clan", () =>

            {

                if (ClanRules.ValidName(typedClanName))

                    QueueCombat(CombatIntent.ClanFound, typedClanName);

                else

                {

                    clanNotice = "Use 3–16 letters, digits, spaces, or hyphens.";

                    DrawClanMenu();

                }

            });

            if (!string.IsNullOrEmpty(clanStatus.Invite))

            {

                controls.Children.Add(Label($"Invitation from {clanStatus.Invite}", 14, "#E8F3EF"));

                AddInventoryAction(controls, "Accept invitation", () => QueueCombat(CombatIntent.ClanAccept));

                AddInventoryAction(controls, "Decline", () => QueueCombat(CombatIntent.ClanDecline));

            }

        }

        else

        {

            controls.Children.Add(Label($"{clanStatus.Role}  •  {clanStatus.Members} members", 14, "#CDE4D9"));

            controls.Children.Add(Label(clanStatus.HeadquartersOwner != Guid.Empty ? "Headquarters established" :

                "No headquarters", 13, "#E8F3EF"));

            if (clanStatus.BonusSeconds > 0)

                controls.Children.Add(Label("Hill prize active: extra hunt gold", 13, "#FFD597"));

            if (clanStatus.Role == ClanRole.Leader)

            {

                AddInventoryAction(controls, "Invite nearest unaffiliated player", () => QueueCombat(CombatIntent.ClanInvite));

                AddInventoryAction(controls, "Make current plot headquarters", () => QueueCombat(CombatIntent.ClanMakeHeadquarters));

            }

            AddInventoryAction(controls, "Clan chat and Rally (J)", OpenClanSocial);

            AddInventoryAction(controls, "Leave clan", () =>

            {

                var prompt = new StackPanel();

                prompt.Children.Add(Label($"Leave {clanStatus.Name}?", 17, "#F2E2B4"));

                AddInventoryAction(prompt, "Stay", DrawClanMenu);

                AddInventoryAction(prompt, "Leave", () => QueueCombat(CombatIntent.ClanLeave));

                inventoryPanel.Child = prompt;

            });

        }

        if (clanNotice.Length > 0)

        {

            var notice = Label(clanNotice, 13, "#FFD597");

            notice.TextWrapping = TextWrapping.Wrap;

            controls.Children.Add(notice);

        }

        AddInventoryAction(controls, "Back to inventory", () =>

        {

            clanMenu = false;

            UpdateInventory();

        });

        inventoryPanel.Child = controls;

    }



    private bool ClanCanEdit(LandPlot plot) =>

        clanStatus.HeadquartersOwner != Guid.Empty && clanStatus.HeadquartersOwner == plot.Owner;



    private void PresentClan(ClanStatus clan, HillStatus hill, CombatNotice notice)

    {

        var changed = clan with { BonusSeconds = clan.BonusSeconds > 0 ? 1 : 0 } !=

            (clanStatus with { BonusSeconds = clanStatus.BonusSeconds > 0 ? 1 : 0 });

        var redraw = clanStatus.HeadquartersOwner != clan.HeadquartersOwner;

        var removedFromClan = clanStatus.Role != ClanRole.None && clan.Role == ClanRole.None;
        clanStatus = clan;
        if (removedFromClan)
        {
            var wasOpen = clanSocialOpen;
            ClearClanSocial();
            if (wasOpen)
                OpenClanFromInventory();
        }

        var message = ClanMessage(notice);

        if (message.Length > 0)

            clanNotice = message;

        if (clanMenu && (changed || message.Length > 0))

            DrawClanMenu();

        if (redraw)

            DrawPlotBorders();



        var near = WorldSites.Within((float)position.X, (float)position.Z, ClanRules.HillX, ClanRules.HillZ, 22);

        hillHud.Visibility = near || hill.ClaimSeconds > 0 || clan.BonusSeconds > 0

            ? Visibility.Visible : Visibility.Collapsed;

        if (hillHud.Visibility == Visibility.Collapsed)

            return;

        var line = hill.ClaimSeconds > 0

            ? $"{hill.ActiveClan} claiming • {hill.ClaimSeconds}s"

            : hill.OnHill ? "F Claim the hill" : "Westwatch Hill";

        var streak = hill.Streak > 0 ? $"\n{hill.StreakClan}  {hill.Streak}/{ClanRules.ClaimsToWin}" : "";

        var winner = !string.IsNullOrEmpty(hill.Winner) && hill.ClaimSeconds == 0 ? $"\nLast winner: {hill.Winner}" : "";

        hillHud.Text = line + streak + winner;

    }



    private static string ClanMessage(CombatNotice notice) => notice switch

    {

        CombatNotice.ClanFormed => "Clan founded.",

        CombatNotice.ClanNameInvalid => "Use 3–16 letters, digits, spaces, or hyphens.",

        CombatNotice.ClanNameTaken => "That clan name is taken.",

        CombatNotice.ClanAlreadyMember => "You already belong to a clan.",

        CombatNotice.ClanLeaderOnly => "Only the clan leader can do that.",

        CombatNotice.ClanInviteSent => "Invitation sent. Your recruit can accept with N.",

        CombatNotice.ClanNoGuest => "No unaffiliated player within 5 m.",

        CombatNotice.ClanNoInvite => "No valid clan invitation.",

        CombatNotice.ClanJoined => "You joined the clan.",

        CombatNotice.ClanLeft => "Clan membership or invitation cleared.",

        CombatNotice.ClanFull => "The clan limit was reached.",

        CombatNotice.ClanNeedsPlot => "Stand within your own plot.",

        CombatNotice.ClanHeadquartersSet => "Your clanmates can build at headquarters.",

        CombatNotice.HillStandOnPoint => "Stand on the claim circle at Westwatch Hill.",

        CombatNotice.HillNeedsClan => "Join a clan to claim the hill.",

        CombatNotice.HillOccupied => "A claimant is already holding the hill.",

        CombatNotice.HillClaimStarted => "Hold the circle until the timer ends.",

        CombatNotice.HillClaimBroken => "The claimant left the circle. This claim broke.",

        CombatNotice.HillClaimScored => "Claim secured. A clanmate can take the next turn.",

        CombatNotice.HillWon => "Three claims secured. Your clan earns extra hunt gold.",

        _ => ""

    };



    private static Model3D HillLandmark()

    {

        var stone = new Shapes();

        var x = (double)ClanRules.HillX;

        var z = (double)ClanRules.HillZ;

        var y = GroundAt(x, z);

        stone.Form(x, y - 0.06, z, 1.77, 0.13, 1.77, "#AD9970", 12);

        stone.Form(x, y + 0.01, z, 0.93, 0.11, 0.93, "#7E8984", 12);

        for (var i = 0; i < 6; i++)

        {

            var angle = i * Math.PI / 3;

            var sx = x + Math.Cos(angle) * 2.28;

            var sz = z + Math.Sin(angle) * 2.28;

            var floor = GroundAt(sx, sz);

            stone.Form(sx, floor - 0.22, sz, 0.35, i % 2 == 0 ? 1.65 : 1.10, 0.35, "#8B8880", 6);

            if (i % 2 == 0)

                stone.Form(sx, floor + 1.44, sz, 0.15, 0.27, 0.15, "#E4BD65", 5);

        }

        return stone.Build();

    }



    private void CaptureClanFrame(int frame)

    {

        if (frame == 6)

        {

            StartPlay(false);

            EnterNetwork(ReadFromCapture(BuildAction.Read, default));

            captainCapture = localPlayerId;

            position = new Point3D(ClanRules.HillX, GroundAt(ClanRules.HillX, ClanRules.HillZ), ClanRules.HillZ);

            yaw = Math.PI;

            pitch = -0.23;

            ToggleCamera();

        }

        if (!playing)

        {

            View(frame / 8.0);

            return;

        }

        if (frame is 8 or 20)

            ToggleClan();

        if (frame == 42)

            localPlayerId = capturePlayerId;

        if (frame == 61)

            localPlayerId = captainCapture;



        var actor = LocalPose();

        var captain = actor with { Id = captainCapture };

        var ally = actor with { Id = capturePlayerId, X = actor.X + 1.0f };

        var rival = actor with { Id = visitorCapture, X = actor.X - 0.85f };

        var reply = Task.Run(async () =>

        {

            if (frame == 9)

                await PresenceWire.ExchangeAsync(captain, CombatIntent.ClanFound, "Silver Fern");

            if (frame == 11)

                await PresenceWire.ExchangeAsync(ally);

            if (frame == 12)

                await PresenceWire.ExchangeAsync(captain, CombatIntent.ClanInvite);

            if (frame == 15)

                await PresenceWire.ExchangeAsync(ally, CombatIntent.ClanAccept);

            if (frame == 22)

                await PresenceWire.ExchangeAsync(rival, CombatIntent.ClanFound, "Iron Oak");

            if (frame == 31)

            {

                var blocked = await PresenceWire.ExchangeAsync(rival, CombatIntent.HillClaim);

                if (blocked.Combat.Notice != CombatNotice.HillOccupied)

                    throw new InvalidOperationException("A rival took an occupied claim.");

            }

            var intent = frame is 30 or 44 or 63 ? CombatIntent.HillClaim : CombatIntent.None;

            if (frame is 34 or 48 or 67)

                await Task.Delay(1060);

            await PresenceWire.ExchangeAsync(actor.Id == captain.Id ? ally : captain);

            return await PresenceWire.ExchangeAsync(actor, intent);

        }).GetAwaiter().GetResult();

        if ((frame == 34 && reply.Combat.Hill.Streak != 1) ||

            (frame == 48 && reply.Combat.Hill.Streak != 2) ||

            (frame >= 67 && (reply.Combat.Hill.Winner != "Silver Fern" || reply.Combat.Clan.BonusSeconds <= 0)))

            throw new InvalidOperationException($"Clan capture did not complete expected claim at {frame}: {reply.Combat.Notice}.");



        SetRemotePlayers(reply.Players);

        PresentSparring(reply.Combat);

        AnimateRemotePlayers(0.125);

        ViewPlayer();

    }

}
