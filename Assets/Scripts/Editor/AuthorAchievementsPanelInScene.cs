using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class AuthorAchievementsPanelInScene
{
    private const string MenuScenePath = "Assets/Scenes/1_MenuScene.unity";
    private const string OverlayRootName = "AchievementsOverlay";
    private const string PanelName = "AchievementsPanel";
    private const string HeaderName = "AchievementsHeaderFrame";
    private const string TitleName = "AchievementsTitle";
    private const string ContentName = "AchievementsText";
    private const string CloseButtonName = "AchievementsCloseButton";

    [MenuItem("Tools/Alien Cipher/UI/Build Authored Achievements Panel")]
    public static void BuildPanel()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        var scene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
        var canvas = FindRectByName("Canvas");
        if (canvas == null)
        {
            Debug.LogError("AuthorAchievementsPanelInScene: Canvas was not found in 1_MenuScene.");
            return;
        }

        var existing = FindRectByName(OverlayRootName);
        if (existing != null)
        {
            Object.DestroyImmediate(existing.gameObject);
        }

        var overlay = CreateImage(OverlayRootName, canvas, new Color(0f, 0f, 0f, 0.78f));
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        overlay.offsetMin = Vector2.zero;
        overlay.offsetMax = Vector2.zero;

        var panel = CreateImage(PanelName, overlay, new Color(0.04f, 0.1f, 0.16f, 0.96f));
        panel.anchorMin = new Vector2(0.08f, 0.15f);
        panel.anchorMax = new Vector2(0.92f, 0.85f);
        panel.offsetMin = Vector2.zero;
        panel.offsetMax = Vector2.zero;

        var header = CreateImage(HeaderName, panel, new Color(0.05f, 0.18f, 0.25f, 0.98f));
        header.anchorMin = new Vector2(0.08f, 0.84f);
        header.anchorMax = new Vector2(0.92f, 0.95f);
        header.offsetMin = Vector2.zero;
        header.offsetMax = Vector2.zero;

        var title = CreateText(TitleName, panel, "Achievements", 42f, TextAlignmentOptions.Center, new Color(0.86f, 0.97f, 1f, 1f));
        title.anchorMin = new Vector2(0.08f, 0.84f);
        title.anchorMax = new Vector2(0.92f, 0.95f);
        title.offsetMin = Vector2.zero;
        title.offsetMax = Vector2.zero;

        var content = CreateText(ContentName, panel, string.Empty, 30f, TextAlignmentOptions.TopLeft, new Color(0.9f, 0.96f, 1f, 1f));
        content.anchorMin = new Vector2(0.11f, 0.2f);
        content.anchorMax = new Vector2(0.89f, 0.78f);
        content.offsetMin = Vector2.zero;
        content.offsetMax = Vector2.zero;
        var contentText = content.GetComponent<TMP_Text>();
        contentText.textWrappingMode = TextWrappingModes.Normal;
        contentText.lineSpacing = 6f;
        contentText.richText = true;

        var close = CreateImage(CloseButtonName, panel, new Color(0.12f, 0.42f, 0.58f, 1f));
        close.gameObject.AddComponent<Button>();
        close.anchorMin = new Vector2(0.32f, 0.05f);
        close.anchorMax = new Vector2(0.68f, 0.14f);
        close.offsetMin = Vector2.zero;
        close.offsetMax = Vector2.zero;

        var closeLabel = CreateText("Text", close, "Close", 30f, TextAlignmentOptions.Center, Color.white);
        closeLabel.anchorMin = Vector2.zero;
        closeLabel.anchorMax = Vector2.one;
        closeLabel.offsetMin = Vector2.zero;
        closeLabel.offsetMax = Vector2.zero;

        overlay.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("AuthorAchievementsPanelInScene: Authored AchievementsOverlay in 1_MenuScene.");
    }

    private static RectTransform CreateImage(string name, RectTransform parent, Color color)
    {
        var gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
        gameObject.transform.SetParent(parent, false);
        var image = gameObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = true;
        return gameObject.GetComponent<RectTransform>();
    }

    private static RectTransform CreateText(string name, RectTransform parent, string text, float fontSize, TextAlignmentOptions alignment, Color color)
    {
        var gameObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        gameObject.transform.SetParent(parent, false);
        var label = gameObject.GetComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.alignment = alignment;
        label.color = color;
        label.raycastTarget = false;
        return gameObject.GetComponent<RectTransform>();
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
}
