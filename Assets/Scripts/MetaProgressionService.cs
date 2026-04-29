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
        public List<int> designationStars = new List<int>();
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

    public static void ClearAllProgress()
    {
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
    }

    public static int GetDesignationStars(int designationNumber)
    {
        var model = LoadModel();
        return GetDesignationStarsFromModel(model, designationNumber);
    }

    public static void SetDesignationStars(int designationNumber, int stars)
    {
        var model = LoadModel();
        var safeDesignation = Mathf.Max(1, designationNumber);
        var safeStars = Mathf.Clamp(stars, 0, 3);
        EnsureDesignationStarCapacity(model, safeDesignation);

        var index = safeDesignation - 1;
        model.designationStars[index] = Mathf.Max(model.designationStars[index], safeStars);
        PersistModel(model);
    }

    public static int GetNextUnlockedDesignation(int totalDesignations)
    {
        var safeTotal = Mathf.Max(1, totalDesignations);
        var model = LoadModel();

        for (var designation = 1; designation <= safeTotal; designation++)
        {
            var currentStars = GetDesignationStarsFromModel(model, designation);
            if (currentStars < 3)
            {
                return designation;
            }
        }

        return safeTotal;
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

        if (loaded.designationStars == null)
        {
            loaded.designationStars = new List<int>();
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

    private static int GetDesignationStarsFromModel(SaveModel model, int designationNumber)
    {
        if (designationNumber <= 0)
        {
            return 0;
        }

        var index = designationNumber - 1;
        if (model.designationStars == null || index >= model.designationStars.Count)
        {
            return 0;
        }

        return Mathf.Clamp(model.designationStars[index], 0, 3);
    }

    private static void EnsureDesignationStarCapacity(SaveModel model, int designationNumber)
    {
        if (model.designationStars == null)
        {
            model.designationStars = new List<int>();
        }

        var targetSize = Mathf.Max(0, designationNumber);
        while (model.designationStars.Count < targetSize)
        {
            model.designationStars.Add(0);
        }
    }
}
