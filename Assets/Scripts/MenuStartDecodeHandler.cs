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
    private const string AchievementsButtonName = "AchievementsButton";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void WireMenuButtons()
    {
        if (SceneManager.GetActiveScene().name != MenuSceneName)
        {
            return;
        }

        var buttons = Object.FindObjectsByType<Button>(FindObjectsSortMode.None);
        var hasStartButton = false;
        var hasSurvivalButton = false;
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
            }
        }

        if (!hasStartButton)
        {
            Debug.LogWarning("StartButton was not found in 1_MenuScene.");
        }

        if (!hasSurvivalButton)
        {
            Debug.LogWarning("DailyButton was not found for Survival Mode in 1_MenuScene.");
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
}
