using System;
using System.Collections.Generic;
using StudyRPG.Domain;

namespace StudyRPG.Application
{
    /// <summary>進捗からバッジの進み具合を求め、条件を満たしたバッジを一度だけ付与します。</summary>
    /// <remarks>単元と問題の総数は渡された一覧から数えます。獲得済みのバッジは、後で総数が増えても取り消しません。</remarks>
    public sealed class BadgeService
    {
        public const string FIRST_WIN_ID = "rival_first_win";
        public const string HARD_WIN_ID = "rival_hard_win";
        public const string PERFECT_ID = "rival_perfect";
        public const string ALL_UNITS_ID = "unit_clear_all";
        public const string ALL_QUESTIONS_ID = "all_questions_correct";
        public const int PERFECT_MINIMUM_QUESTION_COUNT = 5;

        private const string SUBJECT_ID_PREFIX = "subject_clear_";
        private static readonly int[] UnitTargets = { 1, 10 };
        private static readonly int[] CorrectTargets = { 10, 100, 500, 1000 };
        private static readonly int[] StreakTargets = { 3, 7, 30 };
        private static readonly int[] LevelTargets = { 5, 10, 20 };

        /// <summary>全バッジを一覧の表示順で返します。</summary>
        public IReadOnlyList<BadgeStatus> GetStatuses(
            SaveData saveData,
            IReadOnlyList<QuestionData> questions,
            IReadOnlyList<UnitDefinition> units)
        {
            return CreateStatuses(saveData, questions, units, null).AsReadOnly();
        }

        /// <summary>条件を満たした未獲得のバッジを進捗へ記録し、新しく獲得した分だけを返します。</summary>
        /// <param name="battleResult">終わったばかりの対戦です。対戦の直後でなければnullを指定します。</param>
        public IReadOnlyList<BadgeStatus> AwardNewBadges(
            SaveData saveData,
            IReadOnlyList<QuestionData> questions,
            IReadOnlyList<UnitDefinition> units,
            BattleResult battleResult,
            DateTime utcNow)
        {
            List<BadgeStatus> statuses =
                CreateStatuses(saveData, questions, units, battleResult);
            List<BadgeStatus> newBadges = new List<BadgeStatus>();
            for (int index = 0; index < statuses.Count; index++)
            {
                BadgeStatus status = statuses[index];
                if (!status.IsEarned && status.IsConditionMet)
                {
                    status.EarnedAtUtc = utcNow.ToUniversalTime().ToString("O");
                    newBadges.Add(status);
                }
            }

            if (newBadges.Count > 0)
            {
                List<EarnedBadge> earnedBadges = new List<EarnedBadge>(saveData.earnedBadges);
                for (int index = 0; index < newBadges.Count; index++)
                {
                    earnedBadges.Add(new EarnedBadge
                    {
                        badgeId = newBadges[index].Id,
                        earnedAtUtc = newBadges[index].EarnedAtUtc
                    });
                }

                saveData.earnedBadges = earnedBadges.ToArray();
            }

            return newBadges.AsReadOnly();
        }

        /// <summary>今の記録から全バッジの進み具合を作り、獲得時刻を付けます。</summary>
        private static List<BadgeStatus> CreateStatuses(
            SaveData saveData,
            IReadOnlyList<QuestionData> questions,
            IReadOnlyList<UnitDefinition> units,
            BattleResult battleResult)
        {
            if (saveData == null)
            {
                throw new ArgumentNullException(nameof(saveData));
            }

            if (questions == null)
            {
                throw new ArgumentNullException(nameof(questions));
            }

            if (units == null)
            {
                throw new ArgumentNullException(nameof(units));
            }

            HashSet<string> clearedUnitIds = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < saveData.clearedUnits.Length; index++)
            {
                clearedUnitIds.Add(saveData.clearedUnits[index].unitId);
            }

            List<BadgeStatus> statuses = new List<BadgeStatus>();
            AddSubjectBadges(statuses, units, clearedUnitIds);
            AddUnitBadges(statuses, units, clearedUnitIds);
            AddCountBadges(
                statuses, BadgeKind.CorrectAnswer, "correct_", CorrectTargets,
                GetTotalCorrectCount(saveData), "正解 {0}問", "合計で{0}問正解する");
            AddCountBadges(
                statuses, BadgeKind.Streak, "streak_", StreakTargets,
                saveData.dailyProgress.streakDays, "{0}日連続", "{0}日続けて学習する");
            AddCountBadges(
                statuses, BadgeKind.Level, "level_", LevelTargets,
                saveData.player.level, "レベル {0}", "レベル{0}になる");
            AddRivalBadges(statuses, clearedUnitIds.Count > 0, battleResult);
            AddAllQuestionsBadge(statuses, saveData, questions);
            SetEarnedTimes(statuses, saveData.earnedBadges);
            return statuses;
        }

        /// <summary>単元がある科目ごとに、全単元クリアのバッジを追加します。</summary>
        private static void AddSubjectBadges(
            List<BadgeStatus> statuses,
            IReadOnlyList<UnitDefinition> units,
            HashSet<string> clearedUnitIds)
        {
            SubjectDefinition[] subjects = SubjectDefinition.GetAll();
            for (int index = 0; index < subjects.Length; index++)
            {
                SubjectDefinition subject = subjects[index];
                int unitCount;
                int clearedCount = CountClearedUnits(
                    units,
                    clearedUnitIds,
                    subject.Id,
                    out unitCount);
                statuses.Add(new BadgeStatus(
                    SUBJECT_ID_PREFIX + subject.Id,
                    BadgeKind.Subject,
                    subject.DisplayName + " 制覇",
                    "この科目の全単元をクリアする",
                    clearedCount,
                    unitCount,
                    subject.Id));
            }
        }

        /// <summary>単元クリア数のバッジを追加します。</summary>
        private static void AddUnitBadges(
            List<BadgeStatus> statuses,
            IReadOnlyList<UnitDefinition> units,
            HashSet<string> clearedUnitIds)
        {
            // 今は一覧にない単元のクリアも本人の記録なので、個数のバッジには数える。
            AddCountBadges(
                statuses, BadgeKind.Unit, "unit_clear_", UnitTargets,
                clearedUnitIds.Count, "単元クリア {0}", "単元を{0}個クリアする");
            int unitCount;
            int clearedCount = CountClearedUnits(units, clearedUnitIds, null, out unitCount);
            statuses.Add(new BadgeStatus(
                ALL_UNITS_ID,
                BadgeKind.Unit,
                "全単元クリア",
                "すべての単元をクリアする",
                clearedCount,
                unitCount));
        }

        /// <summary>一覧にある単元の数と、そのうちクリア済みの数を数えます。科目IDがnullなら全科目が対象です。</summary>
        private static int CountClearedUnits(
            IReadOnlyList<UnitDefinition> units,
            HashSet<string> clearedUnitIds,
            string subjectId,
            out int unitCount)
        {
            unitCount = 0;
            int clearedCount = 0;
            for (int index = 0; index < units.Count; index++)
            {
                UnitDefinition unit = units[index];
                if (unit == null ||
                    string.IsNullOrWhiteSpace(unit.id) ||
                    (subjectId != null &&
                        !string.Equals(unit.subjectId, subjectId, StringComparison.Ordinal)))
                {
                    continue;
                }

                unitCount++;
                if (clearedUnitIds.Contains(unit.id))
                {
                    clearedCount++;
                }
            }

            return clearedCount;
        }

        /// <summary>同じ値を段階的な目標と比べるバッジを追加します。</summary>
        private static void AddCountBadges(
            List<BadgeStatus> statuses,
            BadgeKind kind,
            string idPrefix,
            int[] targets,
            long currentValue,
            string nameFormat,
            string conditionFormat)
        {
            for (int index = 0; index < targets.Length; index++)
            {
                int target = targets[index];
                statuses.Add(new BadgeStatus(
                    idPrefix + target,
                    kind,
                    string.Format(nameFormat, target),
                    string.Format(conditionFormat, target),
                    currentValue,
                    target));
            }
        }

        /// <summary>ライバルとの対戦のバッジを追加します。過去の勝利は、単元クリアの記録がある場合だけ分かります。</summary>
        private static void AddRivalBadges(
            List<BadgeStatus> statuses,
            bool hasClearedUnit,
            BattleResult battleResult)
        {
            bool isVictory = battleResult != null && battleResult.isVictory;
            int answeredCount = battleResult == null || battleResult.answeredQuestionIds == null
                ? 0
                : battleResult.answeredQuestionIds.Length;
            bool isPerfect =
                answeredCount >= PERFECT_MINIMUM_QUESTION_COUNT &&
                battleResult.correctCount == answeredCount;
            AddAchievementBadge(
                statuses, FIRST_WIN_ID, "初勝利", "ライバルに勝つ", isVictory || hasClearedUnit);
            AddAchievementBadge(
                statuses,
                HARD_WIN_ID,
                "強敵に勝利",
                "「つよい」ライバルに勝つ",
                isVictory && battleResult.rivalStrength == RivalStrength.Hard);
            AddAchievementBadge(
                statuses,
                PERFECT_ID,
                "全問正解",
                "対戦で" + PERFECT_MINIMUM_QUESTION_COUNT + "問以上答えて全問正解する",
                isPerfect);
        }

        /// <summary>達成したかどうかだけを見る、ライバルのバッジを追加します。</summary>
        private static void AddAchievementBadge(
            List<BadgeStatus> statuses,
            string id,
            string name,
            string condition,
            bool isAchieved)
        {
            statuses.Add(new BadgeStatus(
                id,
                BadgeKind.Rival,
                name,
                condition,
                isAchieved ? 1 : 0,
                1));
        }

        /// <summary>一覧の全問題に一度は正解するバッジを追加します。</summary>
        private static void AddAllQuestionsBadge(
            List<BadgeStatus> statuses,
            SaveData saveData,
            IReadOnlyList<QuestionData> questions)
        {
            HashSet<string> correctIds = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < saveData.questionHistories.Length; index++)
            {
                QuestionHistory history = saveData.questionHistories[index];
                if (history.correctCount > 0)
                {
                    correctIds.Add(history.questionId);
                }
            }

            int questionCount = 0;
            int correctCount = 0;
            for (int index = 0; index < questions.Count; index++)
            {
                QuestionData question = questions[index];
                if (question == null || string.IsNullOrWhiteSpace(question.id))
                {
                    continue;
                }

                questionCount++;
                if (correctIds.Contains(question.id))
                {
                    correctCount++;
                }
            }

            statuses.Add(new BadgeStatus(
                ALL_QUESTIONS_ID,
                BadgeKind.AllQuestions,
                "全問題マスター",
                "すべての問題に一度は正解する",
                correctCount,
                questionCount));
        }

        /// <summary>科目別の集計から、これまでの正解数の合計を求めます。</summary>
        private static long GetTotalCorrectCount(SaveData saveData)
        {
            long total = 0;
            for (int index = 0; index < saveData.subjectProgress.Length; index++)
            {
                total += saveData.subjectProgress[index].correctCount;
            }

            return total;
        }

        /// <summary>保存済みの獲得時刻を、同じIDのバッジへ設定します。</summary>
        private static void SetEarnedTimes(
            List<BadgeStatus> statuses,
            EarnedBadge[] earnedBadges)
        {
            Dictionary<string, string> earnedTimes =
                new Dictionary<string, string>(StringComparer.Ordinal);
            for (int index = 0; index < earnedBadges.Length; index++)
            {
                earnedTimes[earnedBadges[index].badgeId] = earnedBadges[index].earnedAtUtc;
            }

            for (int index = 0; index < statuses.Count; index++)
            {
                string earnedAtUtc;
                if (earnedTimes.TryGetValue(statuses[index].Id, out earnedAtUtc))
                {
                    statuses[index].EarnedAtUtc = earnedAtUtc;
                }
            }
        }
    }
}
