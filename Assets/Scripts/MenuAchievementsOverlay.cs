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
    private static bool isListeningToSceneLoaded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        if (!isListeningToSceneLoaded)
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            isListeningToSceneLoaded = true;
        }

        SetupMenuAchievements(SceneManager.GetActiveScene());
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

        var overlay = EnsureOverlay();
        if (overlay == null)
        {
            Debug.LogWarning("Achievements overlay could not be created.");
            return;
        }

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

    private static RectTransform EnsureOverlay()
    {
        var existing = FindRectByName(OverlayRootName);
        if (existing != null)
        {
            return existing;
        }

        var canvas = FindRectByName("Canvas");
        if (canvas == null)
        {
            return null;
        }

        var overlayRoot = new GameObject(OverlayRootName, typeof(RectTransform), typeof(Image));
        overlayRoot.transform.SetParent(canvas, false);
        var overlayRect = overlayRoot.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        var overlayImage = overlayRoot.GetComponent<Image>();
        overlayImage.color = new Color(0f, 0f, 0f, 0.72f);

        var panel = new GameObject("AchievementsPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(overlayRect, false);
        var panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.08f, 0.15f);
        panelRect.anchorMax = new Vector2(0.92f, 0.85f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        var panelImage = panel.GetComponent<Image>();
        panelImage.color = new Color(0.08f, 0.14f, 0.2f, 0.98f);

        var title = new GameObject("AchievementsTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        title.transform.SetParent(panelRect, false);
        var titleRect = title.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.07f, 0.83f);
        titleRect.anchorMax = new Vector2(0.93f, 0.95f);
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;
        var titleText = title.GetComponent<TextMeshProUGUI>();
        titleText.text = "Achievements";
        titleText.fontSize = 42f;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = new Color(0.86f, 0.95f, 1f, 1f);

        var content = new GameObject(OverlayTextName, typeof(RectTransform), typeof(TextMeshProUGUI));
        content.transform.SetParent(panelRect, false);
        var contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0.08f, 0.2f);
        contentRect.anchorMax = new Vector2(0.92f, 0.8f);
        contentRect.offsetMin = Vector2.zero;
        contentRect.offsetMax = Vector2.zero;
        var contentText = content.GetComponent<TextMeshProUGUI>();
        contentText.fontSize = 28f;
        contentText.alignment = TextAlignmentOptions.TopLeft;
        contentText.color = new Color(0.83f, 0.92f, 0.98f, 1f);
        contentText.textWrappingMode = TextWrappingModes.Normal;
        contentText.text = "Loading...";

        var close = new GameObject(CloseButtonName, typeof(RectTransform), typeof(Image), typeof(Button));
        close.transform.SetParent(panelRect, false);
        var closeRect = close.GetComponent<RectTransform>();
        closeRect.anchorMin = new Vector2(0.32f, 0.05f);
        closeRect.anchorMax = new Vector2(0.68f, 0.15f);
        closeRect.offsetMin = Vector2.zero;
        closeRect.offsetMax = Vector2.zero;
        var closeImage = close.GetComponent<Image>();
        closeImage.color = new Color(0.15f, 0.46f, 0.67f, 1f);

        var closeLabel = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        closeLabel.transform.SetParent(closeRect, false);
        var closeLabelRect = closeLabel.GetComponent<RectTransform>();
        closeLabelRect.anchorMin = Vector2.zero;
        closeLabelRect.anchorMax = Vector2.one;
        closeLabelRect.offsetMin = Vector2.zero;
        closeLabelRect.offsetMax = Vector2.zero;
        var closeLabelText = closeLabel.GetComponent<TextMeshProUGUI>();
        closeLabelText.text = "Close";
        closeLabelText.fontSize = 30f;
        closeLabelText.alignment = TextAlignmentOptions.Center;
        closeLabelText.color = Color.white;

        overlayRect.gameObject.SetActive(false);
        return overlayRect;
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
        sb.AppendLine(FormatAchievement(progress.Level >= 2, "Cadet Promotion", "Reach Level 2"));
        sb.AppendLine(FormatAchievement(progress.Level >= 5, "Signal Veteran", "Reach Level 5"));
        sb.AppendLine(FormatAchievement(starsD1 >= 3, "First Perfect Relay", "Earn 3/3 stars on Designation 1"));
        sb.AppendLine(FormatAchievement(totalStars >= 12, "Star Collector", "Earn 12 total stars"));
        sb.AppendLine(FormatAchievement(hasReveal && hasStabilize && hasPurge, "Core Toolkit", "Unlock Reveal, Stabilize, Purge"));
        sb.AppendLine(FormatAchievement(hasReveal && hasStabilize && hasPurge && hasFreeze, "Full Toolkit", "Unlock all abilities"));
        sb.AppendLine();
        sb.Append($"Progress: Level {progress.Level}  |  XP {progress.Xp}/{progress.NextLevelXp}");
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
        return $"{(unlocked ? "[x]" : "[ ]")} {title}\n    {requirement}";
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
        var texts = Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None);
        for (var i = 0; i < texts.Length; i++)
        {
            if (texts[i].gameObject.name == objectName)
            {
                return texts[i];
            }
        }

        return null;
    }

    private static RectTransform FindRectByName(string objectName)
    {
        var transforms = Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None);
        for (var i = 0; i < transforms.Length; i++)
        {
            if (transforms[i].gameObject.name == objectName)
            {
                return transforms[i];
            }
        }

        return null;
    }

    private static Button FindButtonByName(string objectName)
    {
        var buttons = Object.FindObjectsByType<Button>(FindObjectsSortMode.None);
        for (var i = 0; i < buttons.Length; i++)
        {
            if (buttons[i].gameObject.name == objectName)
            {
                return buttons[i];
            }
        }

        return null;
    }
}
