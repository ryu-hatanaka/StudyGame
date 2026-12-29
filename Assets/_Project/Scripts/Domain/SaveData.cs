using System;

namespace StudyRPG.Domain
{
    /// <summary>プレイヤー進捗と学習履歴をまとめる、JSON保存用のルートデータです。</summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CURRENT_SCHEMA_VERSION = 3;

        public int schemaVersion;
        public PlayerProgress player;
        public QuestionHistory[] questionHistories;
        public SubjectProgress[] subjectProgress;
        public ClearedUnitProgress[] clearedUnits;
        public string[] appliedResultIds;
        public DailyProgress dailyProgress;
        public EarnedBadge[] earnedBadges;

        /// <summary>見終えた「はじめての案内」のIDです。</summary>
        public string[] seenGuides;

        /// <summary>新規ユーザー用の初期進捗データを作成します。</summary>
        /// <summary>新規ユーザーの初期レベル、空履歴、クリア情報を作成します。</summary>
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
                appliedResultIds = Array.Empty<string>(),
                dailyProgress = new DailyProgress(),
                earnedBadges = Array.Empty<EarnedBadge>(),
                seenGuides = Array.Empty<string>()
            };
        }
    }
}
