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
        public static BattleSession BattleSession { get; private set; }
        public static BattleResult PendingBattleResult { get; private set; }
        public static BattleMode CurrentBattleMode { get; private set; }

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
            CurrentBattleMode = BattleMode.Normal;
            IsInitialized = true;
        }

        /// <summary>次に開始する戦闘のモードを画面遷移間で保持します。</summary>
        public static void SetBattleMode(BattleMode battleMode)
        {
            if (battleMode != BattleMode.Normal && battleMode != BattleMode.Review)
            {
                throw new ArgumentOutOfRangeException(nameof(battleMode));
            }

            CurrentBattleMode = battleMode;
        }

        /// <summary>開始したバトルを画面間で保持し、終了結果を後続画面へ渡します。</summary>
        public static void SetBattle(BattleSession battleSession)
        {
            if (battleSession == null)
            {
                throw new ArgumentNullException(nameof(battleSession));
            }

            BattleSession = battleSession;
            PendingBattleResult = null;
        }

        /// <summary>バトル終了結果を一度だけ後続画面へ渡すため保持します。</summary>
        public static void SetPendingBattleResult(BattleResult battleResult)
        {
            if (battleResult == null)
            {
                throw new ArgumentNullException(nameof(battleResult));
            }

            if (PendingBattleResult != null)
            {
                return;
            }

            PendingBattleResult = battleResult;
        }
    }
}
