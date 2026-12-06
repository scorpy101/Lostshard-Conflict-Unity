using System.IO;
using Lostshard.Protocol;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private const int SkillCap = CombatSkills.TotalCap;
    private const int SkillMaximum = CombatSkills.PerSkillCap;
    private static readonly string ProgressPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "LostshardStandalone", "willowbank-adventurer.json");

    private bool NearCamp => (Camp - position).Length < 2;

    private void TrainSpellOrSword(bool spell)
    {
        if (swordsmanship + magery >= SkillCap)
            return;
        if (spell)
            magery = Math.Min(SkillMaximum, magery + 1);
        else
            swordsmanship = Math.Min(SkillMaximum, swordsmanship + 1);
    }

    private void LowerSkill(bool spell)
    {
        if (spell)
            magery = Math.Max(0, magery - 1);
        else
            swordsmanship = Math.Max(0, swordsmanship - 1);
        AfterProgressChange();
    }

    private void LearnMend()
    {
        if (mendLearned || mendScrolls <= 0)
            return;

        mendScrolls--;
        mendLearned = true;
        combatMessage = "You learned Mend. Press 2 to select it.";
        AfterProgressChange();
    }

    private void BankGold()
    {
        if (!NearCamp || gold <= 0)
            return;
        bankedGold += gold;
        gold = 0;
        combatMessage = "Gold deposited at Willowbank camp.";
        AfterProgressChange();
    }

    private void AfterProgressChange()
    {
        SaveProgress();
        if (inventoryOpen)
            UpdateInventory();
        UpdateCombatHud();
    }

    private static void AddInventoryAction(Panel panel, string text, Action action)
    {
        var button = GameButton(text);
        button.Click += (_, _) => action();
        panel.Children.Add(button);
    }

    private void LoadProgress()
    {
        if (!saveConstruction || !File.Exists(ProgressPath))
            return;

        try
        {
            var data = JsonSerializer.Deserialize<AdventurerProgress>(File.ReadAllText(ProgressPath));
            if (data is null)
                return;
            swordsmanship = Math.Clamp(data.Swordsmanship, 0, SkillMaximum);
            magery = Math.Clamp(data.Magery, 0, Math.Min(SkillMaximum, SkillCap - swordsmanship));
            gold = Math.Max(0, data.Gold);
            bankedGold = Math.Max(0, data.BankedGold);
            embers = Math.Max(0, data.Embers);
            petals = Math.Max(0, data.Petals);
            mendScrolls = Math.Max(0, data.MendScrolls);
            mendLearned = data.MendLearned;
            cachedGold = Math.Max(0, data.CachedGold);
            droppedPack = cachedGold > 0;
            hurtCache = new Point3D(data.CacheX, data.CacheY, data.CacheZ);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            Title = "Lostshard (local progress could not load)";
        }
    }

    private void SaveProgress()
    {
        if (!saveConstruction || !CombatEnabled)
            return;

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ProgressPath)!);
            var current = new AdventurerProgress(swordsmanship, magery, gold, bankedGold,
                embers, petals, mendScrolls, mendLearned, cachedGold, hurtCache.X, hurtCache.Y, hurtCache.Z);
            File.WriteAllText(ProgressPath + ".tmp", JsonSerializer.Serialize(current));
            File.Move(ProgressPath + ".tmp", ProgressPath, overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Title = "Lostshard (local progress could not save)";
        }
    }

    private sealed record AdventurerProgress(int Swordsmanship, int Magery, int Gold, int BankedGold,
        int Embers, int Petals, int MendScrolls, bool MendLearned, int CachedGold, double CacheX,
        double CacheY, double CacheZ);
}
