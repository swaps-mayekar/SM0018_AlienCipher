using System;
using System.Collections.Generic;
using UnityEngine;

public static class MetaProgressionService
{
    private const string SaveKey = "alien_cipher_progress_v1";
    private const int MaxLevel = 50;

    private static readonly Dictionary<string, int> AbilityUnlockLevels = new Dictionary<string, int>
    {
        { "RevealEcho", 2 },
        { "StabilizeSignal", 4 },
        { "PurgeNoise", 6 },
        { "FreezeDrift", 5 }
    };

    [Serializable]
    private class SaveModel
    {
        public int xp;
        public int level;
        public List<string> unlockedAbilities = new List<string>();
    }

    public sealed class ProgressData
    {
        public int Xp { get; set; }
        public int Level { get; set; }
        public int NextLevelXp { get; set; }
        public HashSet<string> UnlockedAbilities { get; set; } = new HashSet<string>();
    }

    public sealed class ProgressDelta
    {
        public int XpGained { get; set; }
        public bool LeveledUp { get; set; }
        public int PreviousLevel { get; set; }
        public int NewLevel { get; set; }
        public List<string> NewlyUnlockedAbilities { get; set; } = new List<string>();
    }

    public static ProgressData GetProgress()
    {
        var model = LoadModel();
        return BuildProgressData(model);
    }

    public static ProgressDelta AddXp(int xpToAdd)
    {
        var model = LoadModel();
        var beforeLevel = model.level;

        model.xp += Mathf.Max(0, xpToAdd);
        model.level = CalculateLevelFromXp(model.xp);
        EnsureUnlocksFromLevel(model);
            PersistModel(model);

        var delta = new ProgressDelta
        {
            XpGained = Mathf.Max(0, xpToAdd),
            PreviousLevel = beforeLevel,
            NewLevel = model.level,
            LeveledUp = model.level > beforeLevel
        };

        foreach (var unlockRule in AbilityUnlockLevels)
        {
            if (unlockRule.Value > beforeLevel && unlockRule.Value <= model.level)
            {
                delta.NewlyUnlockedAbilities.Add(unlockRule.Key);
            }
        }

        return delta;
    }

    public static bool IsAbilityUnlocked(string abilityId)
    {
        var model = LoadModel();
        return model.unlockedAbilities.Contains(abilityId);
    }

    private static SaveModel LoadModel()
    {
        if (!PlayerPrefs.HasKey(SaveKey))
        {
            var fresh = new SaveModel { xp = 0, level = 1 };
            EnsureUnlocksFromLevel(fresh);
            PersistModel(fresh);
            return fresh;
        }

        var raw = PlayerPrefs.GetString(SaveKey, string.Empty);
        if (string.IsNullOrEmpty(raw))
        {
            var fallback = new SaveModel { xp = 0, level = 1 };
            EnsureUnlocksFromLevel(fallback);
            PersistModel(fallback);
            return fallback;
        }

        var loaded = JsonUtility.FromJson<SaveModel>(raw) ?? new SaveModel();
        loaded.xp = Mathf.Max(0, loaded.xp);
        loaded.level = Mathf.Max(1, CalculateLevelFromXp(loaded.xp));
        if (loaded.unlockedAbilities == null)
        {
            loaded.unlockedAbilities = new List<string>();
        }

        EnsureUnlocksFromLevel(loaded);
        return loaded;
    }

    private static void PersistModel(SaveModel model)
    {
        var payload = JsonUtility.ToJson(model);
        PlayerPrefs.SetString(SaveKey, payload);
        PlayerPrefs.Save();
    }

    private static ProgressData BuildProgressData(SaveModel model)
    {
        return new ProgressData
        {
            Xp = model.xp,
            Level = model.level,
            NextLevelXp = GetXpRequiredForLevel(model.level + 1),
            UnlockedAbilities = new HashSet<string>(model.unlockedAbilities)
        };
    }

    private static int CalculateLevelFromXp(int xp)
    {
        var level = 1;
        while (level < MaxLevel && xp >= GetXpRequiredForLevel(level + 1))
        {
            level += 1;
        }

        return level;
    }

    private static int GetXpRequiredForLevel(int level)
    {
        if (level <= 1)
        {
            return 0;
        }

        var levelIndex = level - 1;
        return levelIndex * levelIndex * 120;
    }

    private static void EnsureUnlocksFromLevel(SaveModel model)
    {
        foreach (var unlockRule in AbilityUnlockLevels)
        {
            if (model.level >= unlockRule.Value && !model.unlockedAbilities.Contains(unlockRule.Key))
            {
                model.unlockedAbilities.Add(unlockRule.Key);
            }
        }
    }
}
