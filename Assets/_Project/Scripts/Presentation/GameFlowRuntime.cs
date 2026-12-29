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
        public static RivalStrength CurrentRivalStrength { get; private set; }

        /// <summary>ランダム出題の対象科目です。全科目から出すときはnullです。</summary>
        public static string RandomSubjectId { get; private set; }

        /// <summary>次に開始する、または直前に開始した練習の範囲です。</summary>
        public static PracticeRequest PracticeRequest { get; private set; }

        /// <summary>結果画面へ渡す、終えたばかりの練習です。対戦の結果を出すときはnullです。</summary>
        public static PracticeRun FinishedPractice { get; private set; }

        private static string _homeNotice;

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
            CurrentRivalStrength = RivalStrength.Normal;
            RandomSubjectId = null;
            BattleSession = null;
            PendingBattleResult = null;
            PracticeRequest = null;
            FinishedPractice = null;
            _homeNotice = "";
            IsInitialized = true;
        }

        /// <summary>リセットまたは復元した進捗へ切り替え、前の進捗に基づく選択と結果を破棄します。</summary>
        public static void ReplaceSaveData(SaveData saveData)
        {
            Initialize(Catalog, saveData, JapaneseFont);
        }

        /// <summary>次にホームを開いたときに一度だけ出すお知らせを設定します。</summary>
        public static void SetHomeNotice(string notice)
        {
            _homeNotice = notice;
        }

        /// <summary>ホームのお知らせを取り出し、同じお知らせが繰り返し出ないよう空にします。</summary>
        public static string TakeHomeNotice()
        {
            string notice = _homeNotice;
            _homeNotice = "";
            return notice;
        }

        /// <summary>練習の範囲を決め、次の問題画面を練習として開けるようにします。</summary>
        public static void SetPractice(PracticeRequest request)
        {
            PracticeRequest = request ?? throw new ArgumentNullException(nameof(request));
            FinishedPractice = null;
            CurrentBattleMode = BattleMode.Practice;
        }

        /// <summary>終えた練習を結果画面へ渡します。</summary>
        public static void SetFinishedPractice(PracticeRun practiceRun)
        {
            FinishedPractice = practiceRun ?? throw new ArgumentNullException(nameof(practiceRun));
        }

        /// <summary>次に開始する戦闘のモードを画面遷移間で保持します。</summary>
        public static void SetBattleMode(BattleMode battleMode)
        {
            if (battleMode != BattleMode.Normal &&
                battleMode != BattleMode.Review &&
                battleMode != BattleMode.Random &&
                battleMode != BattleMode.Practice)
            {
                throw new ArgumentOutOfRangeException(nameof(battleMode));
            }

            CurrentBattleMode = battleMode;
        }

        /// <summary>ランダム出題の対象科目を、「もう一度」でも使えるよう保持します。全科目はnullで指定します。</summary>
        public static void SetRandomSubject(string subjectId)
        {
            RandomSubjectId = subjectId;
        }

        /// <summary>選んだライバルの強さを、ゲームを終了するまで画面遷移間で保持します。</summary>
        public static void SetRivalStrength(RivalStrength rivalStrength)
        {
            CurrentRivalStrength = rivalStrength;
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
            FinishedPractice = null;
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
