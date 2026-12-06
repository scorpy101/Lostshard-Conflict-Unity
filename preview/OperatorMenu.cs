using System.Windows.Controls;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private bool isOperator;
    private bool creativeMode;
    private bool operatorMenuOpen;
    private TextBlock? operatorFeedback;

    private void PresentOperator(CombatStatus status)
    {
        var changed = creativeMode != status.Creative;
        isOperator = status.IsOperator;
        creativeMode = status.Creative;
        if (!string.IsNullOrEmpty(status.OperatorReply))
        {
            ShowCommandNotice(status.OperatorReply);
            if (operatorFeedback is not null)
                operatorFeedback.Text = status.OperatorReply;
        }
        if (changed)
            RefreshHotbar();
    }

    private void OpenOperatorMenu()
    {
        if (!isOperator)
            return;
        inventoryPanel.Width = 510;
        var content = new StackPanel();
        operatorMenuOpen = true;
        travelMenu = marketMenu = craftingMenu = bankMenu = clanMenu = clanSocialOpen = false;
        plotManagement = skillsOpen = false;
        content.Children.Add(Label("Operator", 23, "#F2E2B4"));
        var input = new TextBox { Text = "/", MaxLength = 128, Padding = new System.Windows.Thickness(5) };
        content.Children.Add(input);
        void Submit() => HandleCommand(input.Text);
        input.KeyDown += (_, e) =>
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                Submit();
                e.Handled = true;
            }
        };
        AddInventoryAction(content, "Run command", Submit);
        AddInventoryAction(content, "Creative", () => HandleCommand("/gamemode creative"));
        AddInventoryAction(content, "Survival", () => HandleCommand("/gamemode survival"));
        AddInventoryAction(content, "Visit Order", () => HandleCommand("/tp order"));
        AddInventoryAction(content, "Visit Chaos", () => HandleCommand("/tp chaos"));
        AddInventoryAction(content, "Online players", () => HandleCommand("/players"));
        content.Children.Add(Label("/give self planks 20   •   /tp self X Y Z", 12, "#CDE4D9"));
        operatorFeedback = Label("", 13, "#E8F3EF");
        operatorFeedback.TextWrapping = System.Windows.TextWrapping.Wrap;
        content.Children.Add(operatorFeedback);
        AddInventoryAction(content, "Back to inventory", UpdateInventory);
        inventoryPanel.Child = content;
    }
}
