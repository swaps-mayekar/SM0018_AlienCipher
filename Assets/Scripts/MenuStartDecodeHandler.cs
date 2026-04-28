using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class MenuStartDecodeHandler
{
    private const string MenuSceneName = "1_MenuScene";
    private const string GameSceneName = "2_GameScene";
    private const string StartButtonName = "StartButton";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void WireMenuButtons()
    {
        if (SceneManager.GetActiveScene().name != MenuSceneName)
        {
            return;
        }

        var buttons = Object.FindObjectsByType<Button>(FindObjectsSortMode.None);
        for (var i = 0; i < buttons.Length; i++)
        {
            var button = buttons[i];
            if (button == null || button.gameObject.name != StartButtonName)
            {
                continue;
            }

            button.onClick.RemoveListener(HandleStartDecodeClicked);
            button.onClick.AddListener(HandleStartDecodeClicked);
            return;
        }

        Debug.LogWarning("StartButton was not found in 1_MenuScene.");
    }

    private static void HandleStartDecodeClicked()
    {
        SceneManager.LoadScene(GameSceneName);
    }
}
