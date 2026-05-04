using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class MenuStartDecodeHandler
{
    private const string MenuSceneName = "1_MenuScene";
    private const string GameSceneName = "2_GameScene";
    private const string StoryButtonName = "StoryButton";
    private const string SurvivalButtonName = "SurvivalButton";
    private const string PuzzleButtonName = "PuzzleButton";
    private const string DailyButtonName = "DailyButton";
    private static bool isListeningToSceneLoaded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        if (!isListeningToSceneLoaded)
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            isListeningToSceneLoaded = true;
        }

        WireMenuButtons(SceneManager.GetActiveScene());
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode _)
    {
        WireMenuButtons(scene);
    }

    private static void WireMenuButtons(Scene scene)
    {
        if (scene.name != MenuSceneName)
        {
            return;
        }

        var buttons = Object.FindObjectsByType<Button>(FindObjectsSortMode.None);
        var hasStartButton = false;
        var hasSurvivalButton = false;
        var hasPuzzleButton = false;
        var hasDailyButton = false;
        for (var i = 0; i < buttons.Length; i++)
        {
            var button = buttons[i];
            if (button == null)
            {
                continue;
            }

            if (button.gameObject.name == StoryButtonName)
            {
                button.onClick.RemoveListener(HandleStartDecodeClicked);
                button.onClick.AddListener(HandleStartDecodeClicked);
                hasStartButton = true;
                continue;
            }

            if (button.gameObject.name == SurvivalButtonName)
            {
                button.onClick.RemoveListener(HandleStartSurvivalClicked);
                button.onClick.AddListener(HandleStartSurvivalClicked);
                hasSurvivalButton = true;
                var label = button.GetComponentInChildren<TMPro.TMP_Text>(true);
                if (label != null)
                {
                    label.text = "Survival Mode";
                }
                continue;
            }

            if (button.gameObject.name == DailyButtonName)
            {
                button.onClick.RemoveListener(HandleStartDailyClicked);
                button.onClick.AddListener(HandleStartDailyClicked);
                hasDailyButton = true;
                var label = button.GetComponentInChildren<TMPro.TMP_Text>(true);
                if (label != null)
                {
                    label.text = "Daily Challenge";
                }
                continue;
            }

            if (button.gameObject.name == PuzzleButtonName)
            {
                button.onClick.RemoveListener(HandleStartPuzzleClicked);
                button.onClick.AddListener(HandleStartPuzzleClicked);
                hasPuzzleButton = true;
                var label = button.GetComponentInChildren<TMPro.TMP_Text>(true);
                if (label != null)
                {
                    label.text = "Puzzle Mode";
                }
            }
        }

        if (!hasStartButton)
        {
            Debug.LogWarning("StoryButton was not found in 1_MenuScene.");
        }

        if (!hasSurvivalButton)
        {
            Debug.LogWarning("SurvivalButton was not found in 1_MenuScene.");
        }

        if (!hasDailyButton)
        {
            Debug.LogWarning("DailyButton was not found in 1_MenuScene.");
        }

        if (!hasPuzzleButton)
        {
            Debug.LogWarning("Puzzle button was not found in 1_MenuScene.");
        }
    }

    private static void HandleStartDecodeClicked()
    {
        GameModeState.CurrentMode = GameModeState.Mode.Story;
        SceneManager.LoadScene(GameSceneName);
    }

    private static void HandleStartSurvivalClicked()
    {
        GameModeState.CurrentMode = GameModeState.Mode.Survival;
        SceneManager.LoadScene(GameSceneName);
    }

    private static void HandleStartPuzzleClicked()
    {
        GameModeState.CurrentMode = GameModeState.Mode.Puzzle;
        SceneManager.LoadScene(GameSceneName);
    }

    private static void HandleStartDailyClicked()
    {
        GameModeState.CurrentMode = GameModeState.Mode.Daily;
        SceneManager.LoadScene(GameSceneName);
    }
}
