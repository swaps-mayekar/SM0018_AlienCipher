using UnityEditor;
using UnityEngine;

public class MetaProgressionDebugWindow : EditorWindow
{
    [MenuItem("Tools/Alien Cipher/Progress Debug")]
    private static void ShowWindow()
    {
        var window = GetWindow<MetaProgressionDebugWindow>("Progress Debug");
        window.minSize = new Vector2(320f, 160f);
    }

    private void OnGUI()
    {
        GUILayout.Space(8f);
        EditorGUILayout.LabelField("Alien Cipher - Progress Debug", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Use this during testing to reset saved XP, level, unlocked abilities, and designation stars.",
            MessageType.Info);

        GUILayout.Space(6f);
        if (GUILayout.Button("Clear Player Progress", GUILayout.Height(32f)))
        {
            var confirmed = EditorUtility.DisplayDialog(
                "Clear Player Progress",
                "This will permanently clear local progression save data for this project.\n\nContinue?",
                "Clear",
                "Cancel");

            if (!confirmed)
            {
                return;
            }

            MetaProgressionService.ClearAllProgress();
            Debug.Log("Alien Cipher: player progression cleared.");
        }
    }
}
