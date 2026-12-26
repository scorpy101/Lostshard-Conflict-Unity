using System.Windows;
using System.Windows.Controls;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private bool starterGuideEnabled = true;
    private bool survivalReady;
    private readonly TextBlock starterGuide = new()
    {
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Bottom,
        Margin = new Thickness(17, 0, 0, 72),
        Padding = new Thickness(8, 5, 8, 5),
        FontSize = 13,
        MaxWidth = 525,
        TextWrapping = TextWrapping.Wrap,
        Background = Brush("#D017262B"),
        Foreground = Brush("#F4E8BB"),
        IsHitTestVisible = false,
        Visibility = Visibility.Collapsed
    };

    private void UpdateStarterGuide()
    {
        if (!playing || !networked || !survivalReady || !starterGuideEnabled ||
            inventoryOpen || paused || commandOpen || settingsOpen ||
            serverPlots.Any(plot => plot.Owner == PlayerIdentity.PublicId(localPlayerId)))
        {
            starterGuide.Visibility = Visibility.Collapsed;
            return;
        }

        starterGuide.Text = GetStarterHint();
        starterGuide.Visibility = Visibility.Visible;
    }

    private string GetStarterHint()
    {
        if (position.Y >= OrderWelcomeHall.UpperFloor - 0.35 && OrderWelcomeHall.Approach(position.X, position.Y, position.Z))
            return "M  Map  |  Take the front stairs down to Order";
        if (huntStatus.Contract == HuntContractStage.ReadyToTurnIn)
            return markedDestination is { } turnIn && HuntRouteWaypoint(turnIn) == HuntReturnWaypoint
                ? "Return through North Gate, then follow the marker to Chuck"
                : "Visit Chuck in Order to turn in your hunt and buy building supplies";
        var pack = survivalStatus;
        if (huntStatus.Contract == HuntContractStage.Hunting)
        {
            if (huntStatus.LootInReach)
                return "E  Pick up the Briarback’s loot";
            if (WorldSites.Within((float)position.X, (float)position.Z, HuntRules.MeadowBriarX, HuntRules.MeadowBriarZ, 8))
                return "Step aside when the Briarback winds up, then strike while it recovers";
            if (markedDestination == BriarbackWaypoint)
                return HuntRouteWaypoint(BriarbackWaypoint) == HuntExitWaypoint
                    ? "Follow the hunting grounds marker through North Gate. Equip a weapon if you have one"
                    : "Follow the hunting grounds marker. Equip a weapon if you have one";
            return "Ask Chuck to mark the hunting grounds on your map";
        }
        if (pack.TimberBlocks + pack.StoneBlocks + pack.TerracottaBlocks >= 8)
        {
            var cell = CellAt(position);
            return WorldSites.PlotSiteReserved(cell.X, cell.Z, position.X, position.Z, wilderness) ||
                serverPlots.Any(plot => plot.Intersects(new LandPlot(cell.X, cell.Z, Guid.Empty, Guid.Empty)))
                ? "Find a clear plot away from town limits, ruins, and other claims"
                : "I  Claim land here, then put building materials on your hotbar";
        }
        if (bankStatus.CarriedGold >= HuntRules.BuilderBundleGold)
            return "Buy building supplies from Chuck in Order or Marvin in Chaos";
        if (TownLayout.InBlue(position.X, position.Z))
            return "Visit Chuck at Order’s market to accept a hunt";
        if (TimberInReach)
            return "E  Collect the fallen timber";
        if ((pack.Tools & SurvivalRules.Picks) == 0)
        {
            if (pack.TimberBlocks < 3 && pack.Timber > 0)
                return "I  Craft wooden planks";
            if (pack.Branches < 2 && pack.TimberBlocks >= 2)
                return "I  Craft sticks from planks";
            if (pack.TimberBlocks >= 3 && pack.Branches >= 2)
                return "I  Craft a wooden pickaxe";
            if (NearChaosInterior)
                return "M  Mark an exit on the Chaos map to reach the wilderness";
            if (TownLayout.InBlue(position.X, position.Z))
                return "M  Mark an Order gate to find trees outside town";
            return "Hold left click near the base of a tree to punch it";
        }
        if ((pack.Tools & (ToolsOwned.StonePick | ToolsOwned.CopperPick)) == 0)
            return pack.Stone < 3 ? "Hold left click on stone with your wooden pickaxe"
                : pack.Branches < 2 ? "I  Craft sticks for a stone pickaxe" : "I  Craft a stone pickaxe";
        return "Place planks on unclaimed land or claim a plot with I";
    }
}
