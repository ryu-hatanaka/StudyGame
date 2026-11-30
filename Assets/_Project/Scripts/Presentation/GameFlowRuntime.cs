using System;
using StudyRPG.Application;
using StudyRPG.Domain;
using StudyRPG.Infrastructure;
using TMPro;

namespace StudyRPG.Presentation
{
    /// <summary>実行中の画面で共有するCatalog、セーブ、選択状態を保持します。</summary>
    internal static class GameFlowRuntime
    {
        public static QuestionCatalogAsset Catalog { get; private set; }
        public static SaveData SaveData { get; private set; }
        public static GameFlowService Flow { get; private set; }
        public static TMP_FontAsset JapaneseFont { get; private set; }
        public static bool IsInitialized { get; private set; }

        /// <summary>画面遷移中に共有する実行時データを初期化します。</summary>
        public static void Initialize(
            QuestionCatalogAsset catalog,
            SaveData saveData,
            TMP_FontAsset japaneseFont)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            if (saveData == null)
            {
                throw new ArgumentNullException(nameof(saveData));
            }

            Catalog = catalog;
            SaveData = saveData;
            Flow = new GameFlowService();
            JapaneseFont = japaneseFont;
            IsInitialized = true;
        }
    }
}
