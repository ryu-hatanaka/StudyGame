using System;

namespace StudyRPG.Domain
{
    /// <summary>プレイヤー進捗と学習履歴をまとめる、JSON保存用のルートデータです。</summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CURRENT_SCHEMA_VERSION = 1;

        public int schemaVersion;
        public PlayerProgress player;
        public QuestionHistory[] questionHistories;
        public SubjectProgress[] subjectProgress;
        public ClearedUnitProgress[] clearedUnits;
        public DailyProgress dailyProgress;

        /// <summary>新規ユーザー用の初期進捗データを作成します。</summary>
        public static SaveData CreateForNewUser()
        {
            return new SaveData
            {
                schemaVersion = CURRENT_SCHEMA_VERSION,
                player = new PlayerProgress
                {
                    level = 1,
                    exp = 0
                },
                questionHistories = Array.Empty<QuestionHistory>(),
                subjectProgress = Array.Empty<SubjectProgress>(),
                clearedUnits = Array.Empty<ClearedUnitProgress>(),
                dailyProgress = new DailyProgress()
            };
        }
    }
}
