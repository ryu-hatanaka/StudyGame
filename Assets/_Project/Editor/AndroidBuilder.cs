using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace StudyRPG.Build.Editor
{
    /// <summary>Android用APKの設定とビルドを、バッチ実行から行います。</summary>
    public static class AndroidBuilder
    {
        private const string APPLICATION_ID = "com.studyrpg.hoikushi";
        private const string SCENE_FOLDER = "Assets/_Project/Scenes/";
        private const string ICON_FOLDER = "Assets/_Project/Art/AppIcon/";
        private const string DEFAULT_OUTPUT_PATH = "Builds/Android/StudyRPG.apk";

        /// <summary>アプリIDとアイコンをPlayerSettingsへ設定します。companyNameとproductNameは保存先に影響するため変えません。</summary>
        public static void ApplySettings()
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, APPLICATION_ID);

            Texture2D background = LoadIcon("app_icon_background.png");
            Texture2D foreground = LoadIcon("app_icon_foreground.png");
            Texture2D legacy = LoadIcon("app_icon_legacy.png");
            SetIcons(AndroidPlatformIconKind.Adaptive, background, foreground);
            SetIcons(AndroidPlatformIconKind.Legacy, legacy);
            AssetDatabase.SaveAssets();
        }

        /// <summary>APKを作成します。引数は -androidOutput と -androidDevelopment です。</summary>
        public static void BuildApk()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int outputIndex = Array.IndexOf(arguments, "-androidOutput");
            string outputPath = Path.GetFullPath(
                outputIndex >= 0 && outputIndex + 1 < arguments.Length
                    ? arguments[outputIndex + 1]
                    : DEFAULT_OUTPUT_PATH);
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));

            // テンプレートのSampleSceneはアプリに含めません。
            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled && scene.path.StartsWith(SCENE_FOLDER, StringComparison.Ordinal))
                .Select(scene => scene.path)
                .ToArray();
            if (scenes.Length == 0)
            {
                throw new BuildFailedException($"{SCENE_FOLDER} に有効なシーンがありません。");
            }

            EditorUserBuildSettings.buildAppBundle = false;
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                targetGroup = BuildTargetGroup.Android,
                target = BuildTarget.Android,
                options = arguments.Contains("-androidDevelopment")
                    ? BuildOptions.Development
                    : BuildOptions.None,
            });

            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException(
                    $"Androidビルドに失敗しました: {report.summary.result}, エラー {report.summary.totalErrors} 件");
            }

            Debug.Log($"Android APK: {outputPath}");
        }

        private static Texture2D LoadIcon(string fileName)
        {
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(ICON_FOLDER + fileName);
            return texture != null
                ? texture
                : throw new BuildFailedException($"アイコンがありません: {ICON_FOLDER + fileName}");
        }

        private static void SetIcons(PlatformIconKind kind, params Texture2D[] layers)
        {
            PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            foreach (PlatformIcon icon in icons)
            {
                icon.SetTextures(layers);
            }

            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
        }
    }
}
