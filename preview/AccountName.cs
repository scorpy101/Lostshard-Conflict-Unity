using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private sealed record AccountName(string Name, DateTimeOffset SetAt);
    private static readonly TimeSpan RenameWindow = TimeSpan.FromDays(30);
    private readonly TextBox accountNameInput = new() { MaxLength = ClanRules.NameBytes, MinHeight = 28 };
    private AccountName? accountName;
    private string AccountNamePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "LostshardStandalone", "profiles", localPlayerId.ToString("N") + ".name.json");

    private AccountName? ReadAccountName() => File.Exists(AccountNamePath)
        ? JsonSerializer.Deserialize<AccountName>(File.ReadAllText(AccountNamePath))
        : null;

    private void LoadAccountName()
    {
        try
        {
            accountName = ReadAccountName();
            if (accountName is not null)
                clanAlias = accountNameInput.Text = accountName.Name;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            joinStatus.Text = "Your saved player name could not be read.";
        }
    }

    private void AddAccountNameField(StackPanel menu)
    {
        menu.Children.Add(Label("Player name", 13, "#D0E3DA"));
        System.Windows.Automation.AutomationProperties.SetName(accountNameInput, "Player name");
        menu.Children.Add(accountNameInput);
    }

    private bool ConfirmAccountName()
    {
        var name = accountNameInput.Text.Trim();
        if (!ClanRules.ValidName(name))
        {
            joinStatus.Text = "Enter a player name with 3–16 letters, numbers, spaces, or hyphens.";
            if (accountNameInput.IsVisible)
                accountNameInput.Focus();
            return false;
        }

        try
        {
            using var accountLock = new FileStream(AccountNamePath + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite,
                FileShare.None);
            accountName = ReadAccountName();
            if (accountName?.Name == name)
            {
                clanAlias = name;
                return true;
            }

            var now = DateTimeOffset.UtcNow;
            if (accountName is not null && now < accountName.SetAt + RenameWindow)
            {
                joinStatus.Text = $"Your next rename is available {(accountName.SetAt + RenameWindow).ToLocalTime():d}.";
                accountNameInput.Text = accountName.Name;
                return false;
            }

            var next = new AccountName(name, now);
            var temporary = AccountNamePath + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(next));
            File.Move(temporary, AccountNamePath, overwrite: true);
            accountName = next;
            clanAlias = name;
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            joinStatus.Text = "Your player name could not be saved. Close any other copy of this profile and retry.";
            return false;
        }
    }

    private async Task RegisterAccountName(ServerTarget target)
    {
        var start = WorldSites.BlueSpawn;
        var pose = new PlayerPose(localPlayerId, start.X, start.Y, start.Z, 0, 0, SpeciesOutfit(species));
        var result = await PresenceWire.ExchangeAsync(pose, CombatIntent.RegisterName, clanAlias, target);
        if (result.Combat.Notice != CombatNotice.NameRegistered)
            throw new IOException(result.Combat.Notice == CombatNotice.NameRejected
                ? "This world still has your previous name. Names can change once every 30 days."
                : "The world could not save your player name.");
    }
}
