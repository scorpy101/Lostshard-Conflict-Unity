using System.IO;

using System.Windows;

using System.Windows.Controls;

using System.Windows.Media.Media3D;

using Lostshard.Protocol;



namespace Lostshard.Preview;



internal sealed partial class Preview

{

    private readonly ModelVisual3D plotBorders = new();

    private readonly TextBlock plotHud = new()

    {

        HorizontalAlignment = HorizontalAlignment.Right,

        VerticalAlignment = VerticalAlignment.Bottom,

        Margin = new Thickness(17, 0, 17, 112),

        Padding = new Thickness(8, 5, 8, 5),

        Background = Brush("#E017262B"),

        Foreground = Brush("#E8F3EF"),

        Visibility = Visibility.Collapsed,

        IsHitTestVisible = false

    };

    private LandPlot[] serverPlots = [];

    private bool plotBordersVisible;
    private long plotBordersUntil;

    private bool ownPlotBoundaryOnly;

    private void ShowPlotBoundaries(bool ownOnly = false)
    {
        ownPlotBoundaryOnly = ownOnly;
        plotBordersVisible = true;
        plotBordersUntil = Environment.TickCount64 + 10_000;
        DrawPlotBorders();
    }

    private string plotNotice = "";



    private static Guid LoadProfile(string profile)

    {

        if (profile.Length is < 1 or > 32 || profile.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))

            throw new ArgumentException("Use 1 to 32 ASCII letters, digits, or hyphens in a profile name.");



        var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),

            "LostshardStandalone", "profiles");

        Directory.CreateDirectory(directory);

        var path = Path.Combine(directory, profile + ".id");

        if (!File.Exists(path))

        {

            using var file = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

            if (file.Length == 0)

                file.Write(Guid.NewGuid().ToByteArray());

        }

        var bytes = File.ReadAllBytes(path);

        if (bytes.Length != 16 || new Guid(bytes) == Guid.Empty)

            throw new InvalidDataException("The Lostshard profile identity file is invalid.");

        return new Guid(bytes);

    }



    private void ApplyPlots(LandPlot[] plots)

    {

        if (serverPlots.AsSpan().SequenceEqual(plots))

            return;

        serverPlots = plots;

        DrawPlotBorders();

    }



    private void ClearPlots()

    {

        serverPlots = [];

        plotNotice = "";

        plotBordersVisible = false;

        plotBorders.Content = null;

        plotHud.Visibility = Visibility.Collapsed;

    }



    private void AddPlotInventory(Panel panel)

    {

        panel.Children.Add(Label("Land claim", 16, "#F2E2B4"));
        if (plotNotice.Length > 0)
            panel.Children.Add(Label(plotNotice, 13, "#FFD597"));

        var owned = serverPlots.Any(plot => plot.Owner == PlayerIdentity.PublicId(localPlayerId));

        if (!owned)

        {

            AddInventoryAction(panel, "Claim land here", () => SendPlotAction(BuildAction.Claim));

            return;

        }



        AddInventoryAction(panel, "Trust nearest player (within 4 m)", () => SendPlotAction(BuildAction.TrustNearest));

        AddInventoryAction(panel, "Cleanse outsider marks (20 bank gold)", () => QueueCombat(CombatIntent.Cleanse));

        AddInventoryAction(panel, "Revoke trusted builder", () => SendPlotAction(BuildAction.ClearTrust));

        AddInventoryAction(panel, "Release plot protection", () => inventoryPanel.Child = ReleasePlotPrompt());

    }



    private StackPanel ReleasePlotPrompt()

    {

        var prompt = new StackPanel();

        prompt.Children.Add(Label("Release protection on this plot?", 16, "#F2E2B4"));

        AddInventoryAction(prompt, "Keep plot", UpdateInventory);

        AddInventoryAction(prompt, "Release protection", () => SendPlotAction(BuildAction.Release));

        return prompt;

    }



    private void SendPlotAction(BuildAction action)

    {

        if (!networked)

            return;

        if (action == BuildAction.Claim)

        {

            ShowPlotBoundaries();

        }

        SubmitConstruction(action);

    }



    private void ShowBuildNotice(BuildAction action, BuildNotice notice)

    {

        networkInfo.Text = ServerLabel + " • Shared construction";

        if (action == BuildAction.Read)

            return;

        plotNotice = notice switch

        {

            BuildNotice.Changed => action switch

            {

                BuildAction.Claim => "Plot claimed.",

                BuildAction.Release => "Protection released. Your blocks remain.",

                BuildAction.TrustNearest => "Nearby player can now build here.",

                BuildAction.ClearTrust => "Trusted builder access revoked.",

                BuildAction.Dig => "Mined terrain and gained stone.",

                _ => ""

            },

            BuildNotice.NeedActivePlayer => "An active player is required.",

            BuildNotice.OutOfReach => "That block is out of reach.",

            BuildNotice.Protected => "This plot is protected.",

            BuildNotice.AlreadyOwnPlot => "You already own a plot.",

            BuildNotice.Overlap => "This would overlap another plot.",

            BuildNotice.Reserved => "This location is reserved.",

            BuildNotice.NeedOwnedPlot => "Stand on your own plot to manage access.",

            BuildNotice.NoBuilderNearby => "No other player within 4 m.",

            BuildNotice.LimitReached => "The server's construction limit was reached.",

            BuildNotice.SaveFailed => "The server couldn't save this change.",

            BuildNotice.NeedMaterial => "No blocks of this material. Press C to craft some.",

            BuildNotice.PackFull => "Your pack has no room for this block.",

            BuildNotice.DoorNeedsSpace => "The door needs a flat floor and two clear cells.",
            BuildNotice.DoorwayOccupied => "The doorway is occupied.",
            BuildNotice.ChestNotEmpty => "Empty the chest before removing it.",
            BuildNotice.Breaking => "Hold left click to keep breaking.",
            BuildNotice.NeedPick => "Craft a pick before digging this ground.",

            BuildNotice.AimAtTerrain => "Aim at an exposed patch of ground within 5 m.",

            _ => "That change is no longer available."

        };

        if (inventoryOpen && action is >= BuildAction.Claim and <= BuildAction.ClearTrust)

            OpenPlotManagement();

        UpdatePlotHud();

    }



    private void UpdatePlotHud()

    {

        if (!networked)

            return;

        if (plotBordersUntil > 0 && Environment.TickCount64 >= plotBordersUntil)
        {
            plotBordersUntil = 0;
            plotBordersVisible = false;
            DrawPlotBorders();
        }
        var x = (int)Math.Floor(position.X / BlockSize);

        var z = (int)Math.Floor(position.Z / BlockSize);

        var plot = serverPlots.FirstOrDefault(candidate => candidate.Contains(x, z));

        var id = PlayerIdentity.PublicId(localPlayerId);

        var access = plot.Owner == Guid.Empty
            ? WorldSites.HasPublicClaim(position.X, position.Z) ? "Protected public land" : "Unclaimed land"
            : plot.Owner == id ? "Your plot"

            : ClanCanEdit(plot) ? "Clan headquarters" : plot.CanEdit(id) ? "Trusted builder" : "Other player's plot";

        plotHud.Text = $"{access}  •  L Plot borders  •  I Manage\n{plotNotice}".TrimEnd();

        plotHud.Visibility = plotBordersVisible ? Visibility.Visible : Visibility.Collapsed;

    }



    private void DrawPlotBorders()

    {

        if (!plotBordersVisible)

        {

            plotBorders.Content = null;

            return;

        }



        var model = new Shapes();

        var id = PlayerIdentity.PublicId(localPlayerId);

        foreach (var plot in serverPlots)

        {

            if (ownPlotBoundaryOnly && plot.Owner != id)
                continue;
            var left = (plot.X - LandPlot.Radius) * BlockSize;

            var back = (plot.Z - LandPlot.Radius) * BlockSize;

            var span = (LandPlot.Radius * 2 + 1) * BlockSize;

            var color = plot.Owner == id ? "#77F0CC" : (plot.CanEdit(id) || ClanCanEdit(plot)) ? "#F3CE67" : "#FF7777";

            for (var delta = 0.0; delta < span; delta += BlockSize)

            {

                var next = delta + BlockSize;

                BorderStrip(model, left + delta, back, left + next, back, color);

                BorderStrip(model, left + delta, back + span, left + next, back + span, color);

                BorderStrip(model, left, back + delta, left, back + next, color);

                BorderStrip(model, left + span, back + delta, left + span, back + next, color);

            }

        }

        plotBorders.Content = model.Build();

    }



    private static void BorderStrip(Shapes model, double x1, double z1, double x2, double z2, string color)

    {

        var crossX = x1 == x2 ? 0.085 : 0;

        var crossZ = z1 == z2 ? 0.085 : 0;

        var first = new Point3D(x1, GroundAt(x1, z1) + 0.12, z1);

        var last = new Point3D(x2, GroundAt(x2, z2) + 0.12, z2);

        var a = first - new Vector3D(crossX, 0, crossZ);

        var b = first + new Vector3D(crossX, 0, crossZ);

        var c = last + new Vector3D(crossX, 0, crossZ);

        var d = last - new Vector3D(crossX, 0, crossZ);

        if (x1 == x2)

        {

            model.Triangle(a, c, b, color);

            model.Triangle(a, d, c, color);

        }

        else

        {

            model.Triangle(a, b, c, color);

            model.Triangle(a, c, d, color);

        }

    }



    private void CapturePlotFrame(int frame)
    {
        if (frame == 7)
        {
            localPlayerId = Guid.NewGuid();
            networked = true;
            StartPlay(false);
            EnterNetwork(ReadFromCapture(BuildAction.Read, default));
            GatherCaptureTimber();
            QueueCombat(CombatIntent.CraftTimberBlocks);
            ExchangeCaptureAction(CombatNotice.Crafted);
            AssignSlot(4, Item.TimberBlock);
            Thread.Sleep(1100);
            position = new Point3D(-11.2, GroundAt(-11.2, 5.4), 5.4);
            yaw = Math.PI;
            pitch = -0.59;
            plotBordersVisible = true;
            ExchangeCaptureAction();
        }
        if (!playing)
        {
            View(frame / 8.0);
            return;
        }
        var owner = LocalPose() with { Id = capturePlotOwner };
        var guest = owner with { Id = capturePlayerId, X = owner.X + 1.5f };
        switch (frame)
        {
            case 7:
                capturePlotOwner = localPlayerId;
                SetHotbarSlot(4);
                captureServer = true;
                break;
            case 12:
                if (serverPlots.Any(plot => plot.Contains(CellAt(position).X, CellAt(position).Z)))
                    throw new InvalidOperationException("The first placement was supposed to be on unclaimed land.");
                VerifyHighlightedPlacement(3);
                break;
            case 20:
                VerifyPlotAction(BuildAction.Remove, capturePlotBlock, guest, BuildNotice.Changed);
                break;
            case 26:
                VerifyPlotAction(BuildAction.Claim, default, owner, BuildNotice.Changed);
                break;
            case 34:
                VerifyHighlightedPlacement(2);
                ToggleCamera();
                break;
            case 43:
                localPlayerId = guest.Id;
                VerifyPlotAction(BuildAction.Remove, capturePlotBlock, guest, BuildNotice.Protected);
                break;
            case 53:
                Task.Run(() => PresenceWire.ExchangeAsync(guest)).GetAwaiter().GetResult();
                VerifyPlotAction(BuildAction.TrustNearest, default, owner, BuildNotice.Changed);
                break;
            case 69:
                VerifyPlotAction(BuildAction.Remove, capturePlotBlock, guest, BuildNotice.Changed);
                break;
            case 75:
                var x = 13.5f;
                var z = 23.0f;
                var y = (float)GroundAt(x, z);
                var visitor = new PlayerPose(Guid.NewGuid(), x, y, z, 0, 0, 0);
                var reserved = CellAt(new Point3D(x, y + BlockSize, z + BlockSize));
                var result = RequestFromCapture(BuildAction.Place,
                    new WorldBlock(reserved.X, reserved.Y, reserved.Z, 0), visitor);
                if (result.Notice != BuildNotice.Protected)
                    throw new InvalidOperationException("Construction was accepted in a public claim.");
                break;
        }
        ViewPlayer();
    }

    private void VerifyHighlightedPlacement(int remaining)
    {
        ViewPlayer();
        if (outlinedBuildCell is not { Allowed: true } outline)
            throw new InvalidOperationException("The client did not show an allowed placement.");
        capturePlotBlock = new WorldBlock(outline.Cell.X, outline.Cell.Y, outline.Cell.Z, 0);
        if (!EditBlock(place: true) || !placed.ContainsKey(outline.Cell))
            throw new InvalidOperationException("The highlighted position did not receive the block.");
        ExchangeCaptureAction();
        if (survivalStatus.TimberBlocks != remaining)
            throw new InvalidOperationException("Placement did not spend exactly one timber block.");
    }

    private void VerifyPlotAction(BuildAction action, WorldBlock block, PlayerPose actor, BuildNotice expected)
    {
        var response = action == BuildAction.Remove && expected == BuildNotice.Changed
            ? FinishCaptureBreak(action, block, actor)
            : RequestFromCapture(action, block, actor);
        if (response.Notice != expected)
            throw new InvalidOperationException($"{action}: expected {expected}, got {response.Notice}.");
        AcceptSnapshot(response);
        ShowBuildNotice(action, response.Notice);
        DrawPlotBorders();
    }

    private Guid capturePlotOwner;
    private WorldBlock capturePlotBlock;
}
