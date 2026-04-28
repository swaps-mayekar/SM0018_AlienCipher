using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MenuProgressDisplay
{
    private const string MenuSceneName = "1_MenuScene";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RefreshMenuProgressLabel()
    {
        if (SceneManager.GetActiveScene().name != MenuSceneName)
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
