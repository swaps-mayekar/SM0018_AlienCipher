using UnityEditor;
using UnityEngine;

public static class SliceAchievementsSpritesheet
{
    private const string SpritesheetPath = "Assets/Resources/UI/AchievementsPanel_Spritesheet.png";

    [MenuItem("Tools/Alien Cipher/UI/Slice Achievements Spritesheet")]
    public static void Slice()
    {
        var importer = AssetImporter.GetAtPath(SpritesheetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"SliceAchievementsSpritesheet: Missing texture importer for {SpritesheetPath}.");
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;

        importer.spritesheet = new[]
        {
            CreateSprite("AchievementsPanel_Panel", 34, 78, 650, 884, new Vector4(80, 80, 80, 80)),
            CreateSprite("AchievementsPanel_Header", 724, 810, 660, 130, new Vector4(60, 40, 60, 40)),
            CreateSprite("AchievementsPanel_Row", 724, 558, 606, 98, new Vector4(48, 28, 48, 28)),
            CreateSprite("AchievementsPanel_Button", 724, 810, 660, 130, new Vector4(60, 40, 60, 40)),
            CreateSprite("AchievementsPanel_UnlockedBadge", 1392, 465, 125, 125, Vector4.zero),
            CreateSprite("AchievementsPanel_LockedBadge", 1400, 304, 116, 116, Vector4.zero),
            CreateSprite("AchievementsPanel_CloseIcon", 1416, 820, 96, 96, Vector4.zero),
            CreateSprite("AchievementsPanel_Divider", 738, 52, 665, 22, new Vector4(12, 0, 12, 0))
        };

        EditorUtility.SetDirty(importer);
        importer.SaveAndReimport();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SliceAchievementsSpritesheet: sliced AchievementsPanel_Spritesheet.png.");
    }

    private static SpriteMetaData CreateSprite(string name, int x, int yFromTop, int width, int height, Vector4 border)
    {
        const int textureHeight = 1024;
        return new SpriteMetaData
        {
            name = name,
            rect = new Rect(x, textureHeight - yFromTop - height, width, height),
            alignment = (int)SpriteAlignment.Center,
            pivot = new Vector2(0.5f, 0.5f),
            border = border
        };
    }
}
