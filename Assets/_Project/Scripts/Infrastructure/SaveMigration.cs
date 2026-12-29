using System;
using StudyRPG.Domain;

namespace StudyRPG.Infrastructure
{
    /// <summary>保存データを現行スキーマへ移行し、整合性を検証します。</summary>
    public sealed class SaveMigration
    {
        /// <summary>指定された旧版のデータを現行スキーマへ変換します。</summary>
        /// <summary>旧版の欠損項目を補完し、現行スキーマへ移行します。</summary>
        public SaveData Migrate(SaveData data, int fromVersion)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (fromVersion == 0)
            {
                // version 0がJSONに明示された場合に限り、旧版の欠損項目を補完する。
                if (data.player == null)
                {
                    data.player = new PlayerProgress { level = 1, exp = 0 };
                }
                else
                {
                    if (data.player.level < 1)
                    {
                        data.player.level = 1;
                    }

                    if (data.player.exp < 0)
                    {
                        data.player.exp = 0;
                    }
                }

                data.questionHistories = data.questionHistories ?? Array.Empty<QuestionHistory>();
                data.subjectProgress = data.subjectProgress ?? Array.Empty<SubjectProgress>();
                data.clearedUnits = data.clearedUnits ?? Array.Empty<ClearedUnitProgress>();
                data.dailyProgress = data.dailyProgress ?? new DailyProgress();
            }
            else if (fromVersion < 1 || fromVersion > SaveData.CURRENT_SCHEMA_VERSION)
            {
                throw new UnsupportedSaveSchemaException(fromVersion);
            }

            data.appliedResultIds = data.appliedResultIds ?? Array.Empty<string>();

            if (fromVersion < 2)
            {
                // version 2で獲得バッジを追加した。付与は進捗と問題一覧がそろう起動時に行う。
                data.earnedBadges = data.earnedBadges ?? Array.Empty<EarnedBadge>();
            }

            if (fromVersion < 3)
            {
                // version 3で見終えた案内を追加した。すでに遊んでいる人にも案内を一度ずつ出す。
                data.seenGuides = data.seenGuides ?? Array.Empty<string>();
            }

            data.schemaVersion = SaveData.CURRENT_SCHEMA_VERSION;
            ValidateCurrentSchema(data);
            return data;
        }

        /// <summary>現行スキーマの必須項目と進捗値を検証します。</summary>
        /// <summary>現行セーブの必須項目、配列、進捗値の整合性を検証します。</summary>
        public static void ValidateCurrentSchema(SaveData data)
        {
            if (data == null)
            {
                throw new InvalidSaveDataException("セーブデータが空です。");
            }

            if (data.schemaVersion != SaveData.CURRENT_SCHEMA_VERSION)
            {
                throw new UnsupportedSaveSchemaException(data.schemaVersion);
            }

            if (data.player == null)
            {
                throw new InvalidSaveDataException("playerが見つかりません。");
            }

            if (data.player.level < 1)
            {
                throw new InvalidSaveDataException("プレイヤーレベルが不正です。");
            }

            if (data.player.exp < 0)
            {
                throw new InvalidSaveDataException("プレイヤー経験値が不正です。");
            }

            if (data.questionHistories == null ||
                data.subjectProgress == null ||
                data.clearedUnits == null ||
                data.appliedResultIds == null ||
                data.dailyProgress == null ||
                data.earnedBadges == null ||
                data.seenGuides == null)
            {
                throw new InvalidSaveDataException("セーブデータの配列または日次進捗が不足しています。");
            }

            ValidateQuestionHistories(data.questionHistories);
            ValidateSubjectProgress(data.subjectProgress);
            ValidateClearedUnits(data.clearedUnits);
            ValidateAppliedResultIds(data.appliedResultIds);
            ValidateEarnedBadges(data.earnedBadges);
            ValidateSeenGuides(data.seenGuides);

            if (data.dailyProgress.streakDays < 0)
            {
                throw new InvalidSaveDataException("連続学習日数が不正です。");
            }

            if (data.dailyProgress.lastStudyLocalDate == null)
            {
                throw new InvalidSaveDataException("最終学習日が不正です。");
            }
        }

        /// <summary>問題履歴のID、件数、最終挑戦日時を検証します。</summary>
        /// <summary>問題履歴のID、件数、最終挑戦時刻を検証します。</summary>
        private static void ValidateQuestionHistories(QuestionHistory[] histories)
        {
            foreach (QuestionHistory history in histories)
            {
                if (history == null || string.IsNullOrWhiteSpace(history.questionId))
                {
                    throw new InvalidSaveDataException("問題履歴に無効な項目があります。");
                }

                if (history.correctCount < 0 || history.incorrectCount < 0 ||
                    history.lastAttemptUtc == null)
                {
                    throw new InvalidSaveDataException("問題履歴の値が不正です。");
                }
            }
        }

        /// <summary>科目別の回答数と正解数の整合性を検証します。</summary>
        /// <summary>科目別進捗の回答数と正解数の整合性を検証します。</summary>
        private static void ValidateSubjectProgress(SubjectProgress[] progress)
        {
            foreach (SubjectProgress item in progress)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.subjectId))
                {
                    throw new InvalidSaveDataException("科目進捗に無効な項目があります。");
                }

                if (item.answeredCount < 0 || item.correctCount < 0 ||
                    item.correctCount > item.answeredCount)
                {
                    throw new InvalidSaveDataException("科目進捗の値が不正です。");
                }
            }
        }

        /// <summary>クリア済み単元のIDとクリア日時を検証します。</summary>
        /// <summary>クリア済み単元のIDとクリア時刻を検証します。</summary>
        private static void ValidateClearedUnits(ClearedUnitProgress[] progress)
        {
            foreach (ClearedUnitProgress item in progress)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.unitId) ||
                    item.clearedAtUtc == null)
                {
                    throw new InvalidSaveDataException("クリア済み単元の値が不正です。");
                }
            }
        }

        /// <summary>獲得バッジのIDと獲得時刻を検証します。</summary>
        private static void ValidateEarnedBadges(EarnedBadge[] badges)
        {
            foreach (EarnedBadge badge in badges)
            {
                if (badge == null || string.IsNullOrWhiteSpace(badge.badgeId) ||
                    badge.earnedAtUtc == null)
                {
                    throw new InvalidSaveDataException("獲得バッジの値が不正です。");
                }
            }
        }

        /// <summary>見終えた案内のIDに空値が含まれていないことを検証します。</summary>
        private static void ValidateSeenGuides(string[] guideIds)
        {
            foreach (string guideId in guideIds)
            {
                if (string.IsNullOrWhiteSpace(guideId))
                {
                    throw new InvalidSaveDataException("見終えた案内のIDが不正です。");
                }
            }
        }

        /// <summary>適用済み戦闘結果のIDに空値が含まれていないことを検証します。</summary>
        /// <summary>適用済み戦闘結果の重複防止IDに空値がないか検証します。</summary>
        private static void ValidateAppliedResultIds(string[] resultIds)
        {
            foreach (string resultId in resultIds)
            {
                if (string.IsNullOrWhiteSpace(resultId))
                {
                    throw new InvalidSaveDataException("適用済み戦闘結果のIDが不正です。");
                }
            }
        }
    }

    /// <summary>セーブデータ処理で利用者へ通知する基底例外です。</summary>
    [Serializable]
    public class SaveException : Exception
    {
        /// <summary>メッセージを指定してセーブ例外を作成します。</summary>
        /// <summary>利用者向けメッセージを指定してセーブ例外を作成します。</summary>
        public SaveException(string message) : base(message)
        {
        }

        /// <summary>原因例外を含めてセーブ例外を作成します。</summary>
        /// <summary>利用者向けメッセージと原因例外を指定してセーブ例外を作成します。</summary>
        public SaveException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }

    /// <summary>セーブデータの内容または形式が不正な場合に発生します。</summary>
    [Serializable]
    public sealed class InvalidSaveDataException : SaveException
    {
        /// <summary>エラー内容を指定して例外を作成します。</summary>
        /// <summary>不正なセーブ内容を示す例外を作成します。</summary>
        public InvalidSaveDataException(string message) : base(message)
        {
        }

        /// <summary>エラー内容と原因例外を指定して例外を作成します。</summary>
        /// <summary>不正なセーブ内容と原因例外を指定して例外を作成します。</summary>
        public InvalidSaveDataException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }

    /// <summary>アプリが対応していないセーブスキーマを検出した場合に発生します。</summary>
    [Serializable]
    public sealed class UnsupportedSaveSchemaException : SaveException
    {
        /// <summary>未対応のスキーマ番号を含む例外を作成します。</summary>
        /// <summary>未対応のセーブスキーマ番号を保持する例外を作成します。</summary>
        public UnsupportedSaveSchemaException(int schemaVersion)
            : base("未対応のセーブデータ版です: " + schemaVersion)
        {
            SchemaVersion = schemaVersion;
        }

        public int SchemaVersion { get; }
    }

    /// <summary>セーブファイルの読み書きに失敗した場合に発生します。</summary>
    [Serializable]
    public sealed class SaveIoException : SaveException
    {
        /// <summary>エラー内容と原因例外を指定して例外を作成します。</summary>
        /// <summary>セーブ入出力の失敗内容と原因例外を指定して例外を作成します。</summary>
        public SaveIoException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
