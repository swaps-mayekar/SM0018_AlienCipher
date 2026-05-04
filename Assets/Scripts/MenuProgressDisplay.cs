using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MenuProgressDisplay
{
    private const string MenuSceneName = "1_MenuScene";
    private static bool isListeningToSceneLoaded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        if (!isListeningToSceneLoaded)
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            isListeningToSceneLoaded = true;
        }

        RefreshMenuProgressLabel(SceneManager.GetActiveScene());
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode _)
    {
        RefreshMenuProgressLabel(scene);
    }

    private static void RefreshMenuProgressLabel(Scene scene)
    {
        if (scene.name != MenuSceneName)
        {
            return;
        }

        var subtitle = FindTextByName("SubtitleText");
        if (subtitle == null)
        {
            return;
        }

        var progress = MetaProgressionService.GetProgress();
        subtitle.text =
            "Decode unstable transmissions\n" +
            $"Level {progress.Level}  |  XP {progress.Xp}/{progress.NextLevelXp}";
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
}
