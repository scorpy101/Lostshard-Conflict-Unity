using Lostshard.Protocol;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly Border commandPanel = new()
    {
        VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center,
        Margin = new Thickness(0, 0, 0, 120), Padding = new Thickness(12),
        Width = 510, CornerRadius = new CornerRadius(5),
        Background = Brush("#F017262B"), Visibility = Visibility.Collapsed
    };
    private bool commandOpen;
    private readonly TextBlock chatHistory = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock chatToast = new()
    {
        HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom,
        Margin = new Thickness(18, 0, 0, 145), MaxWidth = 460, Padding = new Thickness(10, 5, 10, 5),
        Background = Brush("#E017262B"), Foreground = Brush("#E8F3EF"),
        Visibility = Visibility.Collapsed, TextWrapping = TextWrapping.Wrap, IsHitTestVisible = false
    };
    private ClanLine[] publicLines = [];
    private Task<ClanSocialSnapshot>? publicRequest;
    private string? publicDraft;
    private long publicAfter, toastUntil;

    private void OpenCommand(bool slash)
    {
        commandOpen = true;
        commandPanel.Visibility = Visibility.Visible;
        mouseCentered = false;
        Cursor = Cursors.Arrow;
        var content = new StackPanel();
        if (chatHistory.Parent is Panel old)
            old.Children.Remove(chatHistory);
        chatHistory.Foreground = Brush("#E8F3EF");
        content.Children.Add(chatHistory);
        RefreshPublicHistory();
        content.Children.Add(Label(slash ? "/cast <spell>   •   /bind <spell>   •   /spells" :
            "Enter to send  ·  / for a command", 13, "#E8F3EF"));
        var input = new TextBox { Text = slash ? "/" : "", Padding = new Thickness(6), MaxLength = ClanSocialWire.MessageLimit };
        input.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter)
                return;
            var text = input.Text.Trim();
            CloseCommand();
            if (text.StartsWith('/'))
                HandleCommand(text);
            else if (networked && text.Length > 0)
                publicDraft = text;
            e.Handled = true;
        };
        content.Children.Add(input);
        commandPanel.Child = content;
        publicAfter = 0;
        chatToast.Visibility = Visibility.Collapsed;
        input.Focus();
        input.CaretIndex = input.Text.Length;
    }

    private void CloseCommand()
    {
        if (!commandOpen)
            return;
        commandOpen = false;
        commandPanel.Visibility = Visibility.Collapsed;
        mouseCentered = false;
        Cursor = playing ? Cursors.None : Cursors.Arrow;
        Keyboard.Focus(this);
    }

    private void RefreshPublicHistory() =>
        chatHistory.Text = string.Join(Environment.NewLine, publicLines.TakeLast(5).Select(line => $"{line.Speaker}: {line.Text}"));

    private void ClearPublicChat()
    {
        publicRequest = null;
        publicDraft = null;
        publicLines = [];
        publicAfter = toastUntil = 0;
        chatToast.Visibility = Visibility.Collapsed;
    }

    private void PollPublicChat()
    {
        var now = Environment.TickCount64;
        if (now >= toastUntil)
            chatToast.Visibility = Visibility.Collapsed;
        if (!networked)
            return;
        if (publicRequest is { } request)
        {
            if (!request.IsCompleted)
                return;
            publicRequest = null;
            if (!request.IsCompletedSuccessfully)
            {
                _ = request.Exception;
                return;
            }
            var result = request.Result;
            var latest = result.Messages.LastOrDefault();
            if (latest is not null && latest.Sequence != publicLines.LastOrDefault()?.Sequence)
            {
                chatToast.Text = $"{latest.Speaker}: {latest.Text}";
                toastUntil = now + 6200;
                chatToast.Visibility = commandOpen ? Visibility.Collapsed : Visibility.Visible;
            }
            publicLines = result.Messages;
            if (commandOpen)
                RefreshPublicHistory();
            if (result.Result == ClanSocialResult.TooFast)
                ShowCommandNotice("Wait a moment before sending another chat message.");
        }
        if (publicDraft is null && now < publicAfter)
            return;
        var text = publicDraft;
        publicDraft = null;
        publicAfter = now + 1800;
        publicRequest = ClanSocialWire.RequestAsync(new ClanSocialQuery(localPlayerId,
            text is null ? ClanSocialAction.ReadPublic : ClanSocialAction.SpeakPublic, clanAlias, text), sessionServer);
    }

    private void HandleCommand(string text)
    {
        var split = text.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (split.Length == 0)
            return;
        if (networked && split[0].Equals("/bank", StringComparison.OrdinalIgnoreCase) && split.Length == 1)
        {
            ToggleBank();
            return;
        }
        if (networked && split[0].Equals("/vendor", StringComparison.OrdinalIgnoreCase) &&
            (split.Length == 1 || split[1].Equals("list", StringComparison.OrdinalIgnoreCase)))
        {
            ToggleMarketMenu();
            return;
        }
        if (split.Length == 1 && networked && split[0].TrimStart('/').ToLowerInvariant() is "guard" or "guards")
        {
            QueueCombat(CombatIntent.CallGuards);
            return;
        }
        if (split[0].Equals("/chest", StringComparison.OrdinalIgnoreCase) && networked)
        {
            _ = ChangeChest(ChestBlock.BankVault);
            return;
        }
        if (networked && split[0].Equals("/track", StringComparison.OrdinalIgnoreCase))
        {
            QueueCombat(CombatIntent.Track, split.Length == 2 ? split[1] : "creatures");
            return;
        }
        if (networked && (split[0].Equals("/salvage", StringComparison.OrdinalIgnoreCase) ||
            split[0].Equals("/smelt", StringComparison.OrdinalIgnoreCase)))
        {
            if (split.Length == 2 && !split[1].Equals("armor", StringComparison.OrdinalIgnoreCase))
            {
                ShowCommandNotice("Equip the tool and type /salvage, or type /salvage armor.");
                return;
            }
            var tool = HeldAppearance() switch
            {
                EquipmentLook.Bow => ToolsOwned.Bow,
                EquipmentLook.FishingRod => ToolsOwned.FishingRod,
                _ => SelectedTool
            };
            QueueCombat(CombatIntent.Salvage, split.Length == 2 ? "armor" : tool.ToString());
            return;
        }
        if (split[0] is "/gamemode" or "/give" or "/tp" or "/players")
        {
            if (networked)
                QueueCombat(CombatIntent.Operator, text.Trim());
            else
                ShowCommandNotice("Join a server to run operator commands.");
            return;
        }
        if (split[0].Equals("/spells", StringComparison.OrdinalIgnoreCase) ||
            split[0].Equals("/spellbook", StringComparison.OrdinalIgnoreCase))
        {
            if (networked)
                OpenSpellbook();
            else
                ShowCommandNotice("Firebolt and Mend. Open a world to access the full spellbook.");
            return;
        }
        if (split.Length != 2 || ResolveSpell(split[1]) is not { } spell)
        {
            ShowCommandNotice("Use /cast <spell> or /bind <spell>. Try /spells for the list.");
            return;
        }
        if (split[0].Equals("/cast", StringComparison.OrdinalIgnoreCase))
            RunSpell(spell.Name);
        else if (split[0].Equals("/bind", StringComparison.OrdinalIgnoreCase))
            BindSpell(spell.Name, spell.Intent);
    }

    private bool HasSelectedStick => quickSlots[activeSlot].Item == Item.Stick && ItemCount(Item.Stick) > 0;

    private bool KnowsSpell(CombatIntent intent) => intent switch
    {
        CombatIntent.Mend => networked ? huntStatus.KnowsMend : mendLearned,
        CombatIntent.Light => huntStatus.KnowsLight,
        CombatIntent.Screech => huntStatus.KnowsScreech,
        CombatIntent.Gate1 or CombatIntent.Gate2 or CombatIntent.Gate3 => huntStatus.KnowsGate,
        _ => true
    };

    private void BindSpell(string name, CombatIntent intent)
    {
        if (!HasSelectedStick)
        {
            ShowCommandNotice("Select a stick in your hotbar first.");
            return;
        }
        if (!KnowsSpell(intent))
        {
            ShowCommandNotice($"Learn {name} from a scroll before binding it.");
            return;
        }
        quickSlots[activeSlot] = new Slot(Item.Stick, name);
        SavePreferences();
        RefreshHotbar();
        ShowCommandNotice($"{name} bound to stick in slot {activeSlot + 1}.");
    }

    private void RunSpell(string name)
    {
        if (ResolveSpell(name) is not { } spell)
            return;
        if (networked)
        {
            QueueCombat(spell.Intent);
            return;
        }
        if (spell.Intent == CombatIntent.Firebolt || spell.Intent == CombatIntent.Mend && mendLearned)
        {
            SelectSpell(spell.Intent == CombatIntent.Mend ? Spell.Mend : Spell.Firebolt);
            BeginCast();
        }
        else
            ShowCommandNotice("Join a server for this spell.");
    }

    private void ShowCommandNotice(string message)
    {
        if (networked)
            sparringNotice = message;
        else
        {
            combatMessage = message;
            UpdateCombatHud();
        }
    }

    private static (string Name, CombatIntent Intent)? ResolveSpell(string input)
    {
        var value = input.Trim().ToLowerInvariant();
        return value switch
        {
            "firebolt" or "fireball" or "charmanderous ballicus" => ("Firebolt", CombatIntent.Firebolt),
            "mend" or "heal" or "heal self" or "self heal" or "selfishius healicus" => ("Mend", CombatIntent.Mend),
            "light" or "lightus emiticus" => ("Light", CombatIntent.Light),
            "screech" or "fearius mobicus" => ("Screech", CombatIntent.Screech),
            "teleport" or "tp" or "nearius porticus" => ("Teleport", CombatIntent.Teleport),
            "moon jump" or "moonjump" or "jump" or "leapius soarius" => ("Moon Jump", CombatIntent.MoonJump),
            "gate travel" or "gate" or "gt" or "gatius teleportus" or "gate 1" or "gate travel 1" or "gt 1" or "gatius teleportus 1" => ("Gate 1", CombatIntent.Gate1),
            "gate 2" or "gate travel 2" or "gt 2" or "gatius teleportus 2" => ("Gate 2", CombatIntent.Gate2),
            "gate 3" or "gate travel 3" or "gt 3" or "gatius teleportus 3" => ("Gate 3", CombatIntent.Gate3),
            "mark" or "runus markius" or "mark 1" or "runus markius 1" => ("Mark 1", CombatIntent.Mark1),
            "mark 2" or "runus markius 2" => ("Mark 2", CombatIntent.Mark2),
            "mark 3" or "runus markius 3" => ("Mark 3", CombatIntent.Mark3),
            "recall" or "runus teleporticus" or "recall 1" or "runus teleporticus 1" => ("Recall 1", CombatIntent.Recall1),
            "recall 2" or "runus teleporticus 2" => ("Recall 2", CombatIntent.Recall2),
            "recall 3" or "runus teleporticus 3" => ("Recall 3", CombatIntent.Recall3),
            _ => null
        };
    }
}
