using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class MenuAchievementsOverlay
{
    private const string MenuSceneName = "1_MenuScene";
    private const string AchievementsButtonName = "AchievementsButton";
    private const string OverlayRootName = "AchievementsOverlay";
    private const string OverlayTextName = "AchievementsText";
    private const string CloseButtonName = "AchievementsCloseButton";
    private const string PanelName = "AchievementsPanel";
    private const string TitleName = "AchievementsTitle";
    private const string AchievementsSpritesheetResourcePath = "UI/AchievementsPanel_Spritesheet";
    private const string PanelSpriteName = "AchievementsPanel_Panel";
    private const string HeaderSpriteName = "AchievementsPanel_Header";
    private const string ButtonSpriteName = "AchievementsPanel_Button";
    private const string RowSpriteName = "AchievementsPanel_Row";
    private static bool isListeningToSceneLoaded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        if (!isListeningToSceneLoaded)
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            isListeningToSceneLoaded = true;
        }
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode _)
    {
        SetupMenuAchievements(scene);
    }

    private static void SetupMenuAchievements(Scene scene)
    {
        if (scene.name != MenuSceneName)
        {
            return;
        }

        var achievementsButton = FindButtonByName(AchievementsButtonName);
        if (achievementsButton == null)
        {
            Debug.LogWarning("AchievementsButton was not found in 1_MenuScene.");
            return;
        }

        SetButtonLabel(achievementsButton, "Achievements");

        var overlay = FindRectByName(OverlayRootName);
        if (overlay == null)
        {
            Debug.LogWarning("Authored AchievementsOverlay was not found in 1_MenuScene.");
            return;
        }

        ApplyOverlayTheme(overlay);

        achievementsButton.onClick.RemoveAllListeners();
        achievementsButton.onClick.AddListener(() =>
        {
            overlay.gameObject.SetActive(true);
            RefreshOverlayText(overlay);
        });

        var closeButton = FindOverlayButton(overlay, CloseButtonName);
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(() => overlay.gameObject.SetActive(false));
        }
    }

    private static void RefreshOverlayText(RectTransform overlay)
    {
        var text = FindOverlayText(overlay);
        if (text == null)
        {
            return;
        }

        var progress = MetaProgressionService.GetProgress();
        var starsD1 = MetaProgressionService.GetDesignationStars(1);
        var totalStars = 0;
        for (var i = 1; i <= 12; i++)
        {
            totalStars += MetaProgressionService.GetDesignationStars(i);
        }

        var hasReveal = progress.UnlockedAbilities.Contains("RevealEcho");
        var hasStabilize = progress.UnlockedAbilities.Contains("StabilizeSignal");
        var hasPurge = progress.UnlockedAbilities.Contains("PurgeNoise");
        var hasFreeze = progress.UnlockedAbilities.Contains("FreezeDrift");

        var sb = new StringBuilder();
        sb.AppendLine("<b>Mission Achievements</b>");
        sb.AppendLine();
        sb.AppendLine(FormatAchievement(progress.Level >= 2, "Cadet Promotion", "Reach Level 2"));
        sb.AppendLine(FormatAchievement(progress.Level >= 5, "Signal Veteran", "Reach Level 5"));
        sb.AppendLine(FormatAchievement(starsD1 >= 3, "First Perfect Relay", "Earn 3 stars on Designation 1"));
        sb.AppendLine(FormatAchievement(totalStars >= 12, "Star Collector", "Earn 12 total stars"));
        sb.AppendLine(FormatAchievement(hasReveal && hasStabilize && hasPurge, "Core Toolkit", "Unlock Reveal, Stabilize, Purge"));
        sb.AppendLine(FormatAchievement(hasReveal && hasStabilize && hasPurge && hasFreeze, "Full Toolkit", "Unlock all abilities"));
        sb.AppendLine();
        sb.Append($"<b>Progress:</b> Level {progress.Level}  |  XP {progress.Xp}/{progress.NextLevelXp}");
        text.text = sb.ToString();
    }

    private static TMP_Text FindOverlayText(RectTransform overlay)
    {
        if (overlay == null)
        {
            return null;
        }

        var texts = overlay.GetComponentsInChildren<TMP_Text>(true);
        for (var i = 0; i < texts.Length; i++)
        {
            if (texts[i].gameObject.name == OverlayTextName)
            {
                return texts[i];
            }
        }

        return null;
    }

    private static Button FindOverlayButton(RectTransform overlay, string buttonName)
    {
        if (overlay == null)
        {
            return null;
        }

        var buttons = overlay.GetComponentsInChildren<Button>(true);
        for (var i = 0; i < buttons.Length; i++)
        {
            if (buttons[i].gameObject.name == buttonName)
            {
                return buttons[i];
            }
        }

        return null;
    }

    private static string FormatAchievement(bool unlocked, string title, string requirement)
    {
        return $"{(unlocked ? "<color=#7CFFC4>●</color>" : "<color=#7A8EA3>●</color>")} <b>{title}</b>\n<color=#A6C8DE>    {requirement}</color>";
    }

    private static void ApplyOverlayTheme(RectTransform overlay)
    {
        if (overlay == null)
        {
            return;
        }

        var panelSprite = TryFindSpriteByName(PanelSpriteName);
        var headerSprite = TryFindSpriteByName(HeaderSpriteName);
        var buttonSprite = TryFindSpriteByName(ButtonSpriteName);
        var rowSprite = TryFindSpriteByName(RowSpriteName);

        var overlayImage = overlay.GetComponent<Image>();
        if (overlayImage != null)
        {
            overlayImage.color = new Color(0f, 0f, 0f, 0.78f);
        }

        var panel = FindChildImageByName(overlay, PanelName);
        if (panel != null)
        {
            if (panelSprite != null)
            {
                panel.sprite = panelSprite;
                panel.type = Image.Type.Sliced;
                panel.color = Color.white;
            }
            else
            {
                panel.color = new Color(0.04f, 0.1f, 0.16f, 0.96f);
            }
        }

        var closeButtonImage = FindChildImageByName(overlay, CloseButtonName);
        if (closeButtonImage != null)
        {
            if (buttonSprite != null)
            {
                closeButtonImage.sprite = buttonSprite;
                closeButtonImage.type = Image.Type.Sliced;
                closeButtonImage.color = Color.white;
            }
            else
            {
                closeButtonImage.color = new Color(0.12f, 0.42f, 0.58f, 1f);
            }
        }

        var titleText = FindTextByName(TitleName);
        if (titleText != null)
        {
            titleText.color = new Color(0.86f, 0.97f, 1f, 1f);
            titleText.fontStyle = FontStyles.Bold;
            ApplyHeaderSprite(titleText.rectTransform, headerSprite);
        }

        var bodyText = FindOverlayText(overlay);
        if (bodyText != null)
        {
            bodyText.color = new Color(0.9f, 0.96f, 1f, 1f);
            bodyText.fontSize = 30f;
            bodyText.lineSpacing = 6f;

            if (rowSprite != null)
            {
                bodyText.margin = new Vector4(16f, 12f, 16f, 12f);
            }
        }
    }

    private static Image FindChildImageByName(RectTransform overlay, string objectName)
    {
        var images = overlay.GetComponentsInChildren<Image>(true);
        for (var i = 0; i < images.Length; i++)
        {
            if (images[i].gameObject.name == objectName)
            {
                return images[i];
            }
        }

        return null;
    }

    private static Sprite TryFindSpriteByName(string spriteName)
    {
        var resourceSprites = Resources.LoadAll<Sprite>(AchievementsSpritesheetResourcePath);
        for (var i = 0; i < resourceSprites.Length; i++)
        {
            if (resourceSprites[i] != null && resourceSprites[i].name == spriteName)
            {
                return resourceSprites[i];
            }
        }

        var sprites = Resources.FindObjectsOfTypeAll<Sprite>();
        for (var i = 0; i < sprites.Length; i++)
        {
            if (sprites[i] != null && sprites[i].name == spriteName)
            {
                return sprites[i];
            }
        }

        return null;
    }

    private static void ApplyHeaderSprite(RectTransform titleRect, Sprite headerSprite)
    {
        if (titleRect == null || headerSprite == null)
        {
            return;
        }

        var existing = titleRect.parent != null
            ? titleRect.parent.Find("AchievementsHeaderFrame")
            : null;
        if (existing == null)
        {
            return;
        }

        var header = existing.gameObject;
        var rect = header.GetComponent<RectTransform>();
        rect.anchorMin = titleRect.anchorMin;
        rect.anchorMax = titleRect.anchorMax;
        rect.offsetMin = new Vector2(-24f, -12f);
        rect.offsetMax = new Vector2(24f, 12f);

        var image = header.GetComponent<Image>();
        image.sprite = headerSprite;
        image.type = Image.Type.Sliced;
        image.color = Color.white;
    }

    private static void SetButtonLabel(Button button, string label)
    {
        var labelText = button.GetComponentInChildren<TMP_Text>(true);
        if (labelText != null)
        {
            labelText.text = label;
        }
    }

    private static TMP_Text FindTextByName(string objectName)
    {
        var roots = SceneManager.GetActiveScene().GetRootGameObjects();
        for (var rootIndex = 0; rootIndex < roots.Length; rootIndex++)
        {
            var texts = roots[rootIndex].GetComponentsInChildren<TMP_Text>(true);
            for (var i = 0; i < texts.Length; i++)
            {
                if (texts[i].gameObject.name == objectName)
                {
                    return texts[i];
                }
            }
        }

        return null;
    }

    private static RectTransform FindRectByName(string objectName)
    {
        var roots = SceneManager.GetActiveScene().GetRootGameObjects();
        for (var rootIndex = 0; rootIndex < roots.Length; rootIndex++)
        {
            var transforms = roots[rootIndex].GetComponentsInChildren<RectTransform>(true);
            for (var i = 0; i < transforms.Length; i++)
            {
                if (transforms[i].gameObject.name == objectName)
                {
                    return transforms[i];
                }
            }
        }

        return null;
    }

    private static Button FindButtonByName(string objectName)
    {
        var roots = SceneManager.GetActiveScene().GetRootGameObjects();
        for (var rootIndex = 0; rootIndex < roots.Length; rootIndex++)
        {
            var buttons = roots[rootIndex].GetComponentsInChildren<Button>(true);
            for (var i = 0; i < buttons.Length; i++)
            {
                if (buttons[i].gameObject.name == objectName)
                {
                    return buttons[i];
                }
            }
        }

        return null;
    }
}
