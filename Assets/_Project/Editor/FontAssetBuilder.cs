using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// TextMeshProで使用する日本語フォントアセットを生成するEditorツール。
/// </summary>
public static class FontAssetBuilder
{
    private const string SOURCE_FONT_PATH = "Assets/_Project/Fonts/NotoSansJP-VF.ttf";
    private const string FONT_ASSET_PATH = "Assets/_Project/Fonts/NotoSansJP TMP.asset";
    private const string REGULAR_SOURCE_FONT_PATH = "Assets/_Project/Fonts/NotoSansJP-Regular.ttf";
    private const string REGULAR_FONT_ASSET_PATH = "Assets/_Project/Fonts/NotoSansJP-Regular TMP.asset";
    private const int REGULAR_SAMPLING_POINT_SIZE = 90;
    private const int REGULAR_ATLAS_PADDING = 9;
    private const int REGULAR_ATLAS_SIZE = 2048;

    [MenuItem("Tools/Fonts/Build Noto Sans JP Font Asset")]
    /// <summary>
    /// ソースフォントから動的なTMP Font Assetを生成し、よく使う文字を登録する。
    /// </summary>
    public static void Build()
    {
        // Font Asset生成に必要なTMP Settingsとシェーダーを先に揃える。
        EnsureTMPSettings();

        Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(SOURCE_FONT_PATH);
        if (sourceFont == null)
        {
            Debug.LogError($"Noto Sans JP source font was not found at {SOURCE_FONT_PATH}");
            return;
        }

        // 再生成時は古いアトラスを操作せず、ソースフォントから新しいアセットを作成する。
        TMP_FontAsset existingFontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_ASSET_PATH);
        if (existingFontAsset != null)
        {
            AssetDatabase.DeleteAsset(FONT_ASSET_PATH);
        }

        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
            sourceFont,
            90,
            9,
            GlyphRenderMode.SDFAA,
            4096,
            4096,
            AtlasPopulationMode.Dynamic,
            true);
        if (fontAsset == null)
        {
            Debug.LogError("Failed to create the Noto Sans JP TMP Font Asset.");
            return;
        }

        AssetDatabase.CreateAsset(fontAsset, FONT_ASSET_PATH);
        AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
        AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        fontAsset.isMultiAtlasTexturesEnabled = true;
        fontAsset.TryAddCharacters(BuildCharacterSet(), out uint[] missingCharacters);

        EditorUtility.SetDirty(fontAsset);
        EditorUtility.SetDirty(fontAsset.material);
        EditorUtility.SetDirty(fontAsset.atlasTextures[0]);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"Built {FONT_ASSET_PATH}. Missing characters: {missingCharacters.Length}");
    }

    /// <summary>
    /// 普通の太さ(Regular)の動的なTMP Font Assetを、文字を登録しない空の状態で生成する。
    /// </summary>
    /// <remarks>
    /// 文字は実行時に必要な分だけ追加される。空のまま保存し、Clear Dynamic Data On Buildを
    /// 有効にすることで、Editor終了時やビルド時の消去後も保存内容が変わらないようにする。
    /// </remarks>
    [MenuItem("Tools/Fonts/Build Noto Sans JP Regular Font Asset")]
    public static void BuildRegular()
    {
        EnsureTMPSettings();

        // 既存アセットを作り直すとBootstrapシーンの参照が切れるため、生成済みなら何もしない。
        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(REGULAR_FONT_ASSET_PATH) != null)
        {
            Debug.LogWarning($"{REGULAR_FONT_ASSET_PATH} already exists.");
            return;
        }

        Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(REGULAR_SOURCE_FONT_PATH);
        if (sourceFont == null)
        {
            Debug.LogError($"Noto Sans JP Regular source font was not found at {REGULAR_SOURCE_FONT_PATH}");
            return;
        }

        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
            sourceFont,
            REGULAR_SAMPLING_POINT_SIZE,
            REGULAR_ATLAS_PADDING,
            GlyphRenderMode.SDFAA,
            REGULAR_ATLAS_SIZE,
            REGULAR_ATLAS_SIZE,
            AtlasPopulationMode.Dynamic,
            true);
        if (fontAsset == null)
        {
            Debug.LogError("Failed to create the Noto Sans JP Regular TMP Font Asset.");
            return;
        }

        AssetDatabase.CreateAsset(fontAsset, REGULAR_FONT_ASSET_PATH);
        fontAsset.atlasTextures[0].name = fontAsset.name + " Atlas";
        fontAsset.material.name = fontAsset.name + " Material";
        AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
        AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);

        SerializedObject serializedFontAsset = new SerializedObject(fontAsset);
        serializedFontAsset.FindProperty("m_ClearDynamicDataOnBuild").boolValue = true;
        serializedFontAsset.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();
        Debug.Log($"Built {REGULAR_FONT_ASSET_PATH}.");
    }

    /// <summary>
    /// TMP Essential ResourcesとTMP Settingsが存在しない場合に最小限の設定を用意する。
    /// </summary>
    private static void EnsureTMPSettings()
    {
        if (!File.Exists("Assets/TextMesh Pro/Shaders/TMP_SDF.shader"))
        {
            // 新規プロジェクトではパッケージ同梱のunitypackageから必要リソースを復元する。
            string[] packageDirectories = Directory.GetDirectories(
                "Library/PackageCache",
                "com.unity.ugui@*",
                SearchOption.TopDirectoryOnly);

            if (packageDirectories.Length > 0)
            {
                string packagePath = Path.Combine(
                    packageDirectories[0],
                    "Package Resources",
                    "TMP Essential Resources.unitypackage");

                if (File.Exists(packagePath))
                {
                    AssetDatabase.ImportPackage(packagePath, false);
                    AssetDatabase.Refresh();
                }
            }
        }

        TMP_Settings settings = AssetDatabase.FindAssets("t:TMP_Settings")
            .Length > 0
                ? Resources.Load<TMP_Settings>("TMP Settings")
                : null;

        if (settings != null)
        {
            return;
        }

        const string SETTINGS_DIRECTORY = "Assets/TextMesh Pro/Resources";
        Directory.CreateDirectory(SETTINGS_DIRECTORY);

        settings = ScriptableObject.CreateInstance<TMP_Settings>();
        AssetDatabase.CreateAsset(settings, $"{SETTINGS_DIRECTORY}/TMP Settings.asset");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    /// <summary>
    /// 英数字、記号、かな、漢字、日本語の全角記号を含むUnicode文字セットを作成する。
    /// </summary>
    private static uint[] BuildCharacterSet()
    {
        HashSet<uint> characters = new HashSet<uint>();
        AddRange(characters, 0x0020, 0x007E);
        AddRange(characters, 0x00A1, 0x00FF);
        AddRange(characters, 0x2000, 0x206F);
        AddRange(characters, 0x3000, 0x30FF);
        AddRange(characters, 0x4E00, 0x9FFF);
        AddRange(characters, 0xFF01, 0xFF60);
        AddRange(characters, 0xFFE0, 0xFFEF);

        uint[] result = new uint[characters.Count];
        characters.CopyTo(result);
        return result;
    }

    private static void AddRange(HashSet<uint> characters, uint start, uint end)
    {
        for (uint character = start; character <= end; character++)
        {
            characters.Add(character);
        }
    }
}
