using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

public static class ApplyExo2Typography
{
    private const string ExoSourceFontPath = "Assets/UI/Exo2-wght.ttf";
    private const string ExoTmpFontAssetPath = "Assets/UI/Exo2-wght SDF.asset";
    private const string ExoTmpMaterialPath = "Assets/UI/Exo2-wght SDF Material.mat";

    private static readonly string[] TargetScenes =
    {
        "Assets/Scenes/1_MenuScene.unity",
        "Assets/Scenes/2_GameScene.unity"
    };

    [MenuItem("Tools/Alien Cipher/UI/Apply Exo 2 To Menu And Game")]
    public static void ApplyToScenes()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
        {
            return;
        }

        var fontAsset = EnsureExo2TmpFontAsset();
        if (fontAsset == null)
        {
            Debug.LogError("ApplyExo2Typography: Could not create/load Exo 2 TMP font asset.");
            return;
        }

        var totalUpdated = 0;
        for (var i = 0; i < TargetScenes.Length; i++)
        {
            var scenePath = TargetScenes[i];
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var updatedInScene = ApplyFontToScene(scene, fontAsset);
            totalUpdated += updatedInScene;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"ApplyExo2Typography: {updatedInScene} text components updated in {scenePath}.");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"ApplyExo2Typography: Completed. Updated {totalUpdated} TMP text components.");
    }

    [MenuItem("Tools/Alien Cipher/UI/Apply Exo 2 To Current Scene")]
    public static void ApplyToCurrentScene()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || string.IsNullOrEmpty(scene.path))
        {
            Debug.LogWarning("ApplyExo2Typography: No saved scene is currently open.");
            return;
        }

        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
        {
            return;
        }

        var fontAsset = EnsureExo2TmpFontAsset();
        if (fontAsset == null)
        {
            Debug.LogError("ApplyExo2Typography: Could not create/load Exo 2 TMP font asset.");
            return;
        }

        var updated = ApplyFontToScene(scene, fontAsset);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"ApplyExo2Typography: {updated} text components updated in {scene.path}.");
    }

    private static TMP_FontAsset EnsureExo2TmpFontAsset()
    {
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ExoTmpFontAssetPath);
        if (IsFontAssetValid(existing))
        {
            return existing;
        }

        // Remove a previously broken asset so we can recreate cleanly.
        if (existing != null)
        {
            AssetDatabase.DeleteAsset(ExoTmpFontAssetPath);
            AssetDatabase.DeleteAsset(ExoTmpMaterialPath);
        }

        var source = AssetDatabase.LoadAssetAtPath<Font>(ExoSourceFontPath);
        if (source == null)
        {
            Debug.LogError($"ApplyExo2Typography: Missing source font at {ExoSourceFontPath}.");
            return null;
        }

        var created = TMP_FontAsset.CreateFontAsset(
            source,
            samplingPointSize: 90,
            atlasPadding: 9,
            renderMode: GlyphRenderMode.SDFAA,
            atlasWidth: 1024,
            atlasHeight: 1024,
            atlasPopulationMode: AtlasPopulationMode.Dynamic,
            enableMultiAtlasSupport: true);
        if (created == null)
        {
            return null;
        }

        created.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        created.name = "Exo2-wght SDF";
        AssetDatabase.CreateAsset(created, ExoTmpFontAssetPath);

        // Seed common glyphs so atlas texture/material are generated and assigned.
        created.TryAddCharacters(
            "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789" +
            " .,:;!?+-=*/()[]{}<>|_\"'`~@#$%^&\n\r\t" +
            "xX" +
            "…",
            out _);

        EditorUtility.SetDirty(created);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(ExoTmpFontAssetPath, ImportAssetOptions.ForceSynchronousImport);

        var reloaded = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ExoTmpFontAssetPath);
        if (!IsFontAssetValid(reloaded))
        {
            Debug.LogError("ApplyExo2Typography: Created Exo2 TMP font asset is invalid (missing atlas/material).");
            return null;
        }

        return reloaded;
    }

    private static bool IsFontAssetValid(TMP_FontAsset fontAsset)
    {
        if (fontAsset == null)
        {
            return false;
        }

        if (fontAsset.atlasTextures == null || fontAsset.atlasTextures.Length == 0)
        {
            return false;
        }

        if (fontAsset.material == null)
        {
            return false;
        }

        return true;
    }

    private static int ApplyFontToScene(Scene scene, TMP_FontAsset fontAsset)
    {
        var updated = 0;
        var roots = scene.GetRootGameObjects();
        for (var i = 0; i < roots.Length; i++)
        {
            var texts = roots[i].GetComponentsInChildren<TMP_Text>(true);
            for (var j = 0; j < texts.Length; j++)
            {
                var text = texts[j];
                if (text == null || text.font == fontAsset)
                {
                    continue;
                }

                Undo.RecordObject(text, "Apply Exo2 TMP Font");
                text.font = fontAsset;
                EditorUtility.SetDirty(text);
                updated++;
            }
        }

        return updated;
    }
}
