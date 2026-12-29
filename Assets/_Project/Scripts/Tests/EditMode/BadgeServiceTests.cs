using System;
using System.Collections.Generic;
using NUnit.Framework;
using StudyRPG.Application;
using StudyRPG.Domain;

namespace StudyRPG.Tests.EditMode
{
    /// <summary>バッジの条件の境界、重複の防止、総数が変わったときの扱いを検証します。</summary>
    public sealed class BadgeServiceTests
    {
        private static readonly DateTime UtcNow =
            new DateTime(2026, 12, 29, 8, 0, 0, DateTimeKind.Utc);

        /// <summary>数で決まるバッジが、目標の1つ手前では付かず、目標ちょうどで付くことを確認します。</summary>
        [TestCase("correct_10", 9, 10)]
        [TestCase("correct_100", 99, 100)]
        [TestCase("correct_500", 499, 500)]
        [TestCase("correct_1000", 999, 1000)]
        [TestCase("streak_3", 2, 3)]
        [TestCase("streak_7", 6, 7)]
        [TestCase("streak_30", 29, 30)]
        [TestCase("level_5", 4, 5)]
        [TestCase("level_10", 9, 10)]
        [TestCase("level_20", 19, 20)]
        [TestCase("unit_clear_1", 0, 1)]
        [TestCase("unit_clear_10", 9, 10)]
        public void AwardNewBadges_UsesExactBoundary(string badgeId, int below, int target)
        {
            Assert.That(Award(CreateSave(badgeId, below), null), Does.Not.Contain(badgeId));
            Assert.That(Award(CreateSave(badgeId, target), null), Does.Contain(badgeId));
        }

        /// <summary>科目と全単元のバッジが、一覧にある全単元をクリアしたときだけ付くことを確認します。</summary>
        [Test]
        public void AwardNewBadges_RequiresEveryUnitInCatalog()
        {
            SaveData saveData = SaveData.CreateForNewUser();
            Clear(saveData, "h1", "removed_unit");
            Assert.That(Award(saveData, null), Does.Not.Contain("subject_clear_child_health"));

            Clear(saveData, "h1", "h2");
            List<string> second = Award(saveData, null);
            Assert.That(second, Does.Contain("subject_clear_child_health"));
            Assert.That(second, Does.Not.Contain(BadgeService.ALL_UNITS_ID));

            Clear(saveData, "h1", "h2", "n1");
            Assert.That(
                Award(saveData, null),
                Is.EquivalentTo(new[] { "subject_clear_child_nutrition", BadgeService.ALL_UNITS_ID }));
        }

        /// <summary>2回目以降は同じバッジを付けず、獲得時刻も変えないことを確認します。</summary>
        [Test]
        public void AwardNewBadges_DoesNotAwardTwice()
        {
            SaveData saveData = CreateSave("level_5", 5);
            Award(saveData, null);
            string earnedAt = saveData.earnedBadges[0].earnedAtUtc;

            IReadOnlyList<BadgeStatus> again = new BadgeService().AwardNewBadges(
                saveData, CreateQuestions(2), CreateUnits(), null, UtcNow.AddDays(1));

            Assert.That(again, Is.Empty);
            Assert.That(saveData.earnedBadges, Has.Length.EqualTo(1));
            Assert.That(saveData.earnedBadges[0].earnedAtUtc, Is.EqualTo(earnedAt));
        }

        /// <summary>獲得後に問題が増えても、バッジが消えないことを確認します。</summary>
        [Test]
        public void GetStatuses_KeepsEarnedBadgeAfterCatalogGrows()
        {
            SaveData saveData = SaveData.CreateForNewUser();
            saveData.questionHistories = new[]
            {
                new QuestionHistory { questionId = "q0", correctCount = 1, lastAttemptUtc = "" },
                new QuestionHistory { questionId = "q1", correctCount = 1, incorrectCount = 3, lastAttemptUtc = "" }
            };
            Assert.That(Award(saveData, null), Does.Contain(BadgeService.ALL_QUESTIONS_ID));

            BadgeStatus status = Find(
                new BadgeService().GetStatuses(saveData, CreateQuestions(3), CreateUnits()),
                BadgeService.ALL_QUESTIONS_ID);

            Assert.That(status.IsEarned, Is.True);
            Assert.That(status.CurrentValue, Is.EqualTo(2));
            Assert.That(status.TargetValue, Is.EqualTo(3));
        }

        /// <summary>不正解だけの問題が、全問題のバッジの進み具合に数えられないことを確認します。</summary>
        [Test]
        public void GetStatuses_CountsOnlyCorrectQuestionsInCatalog()
        {
            SaveData saveData = SaveData.CreateForNewUser();
            saveData.questionHistories = new[]
            {
                new QuestionHistory { questionId = "q0", incorrectCount = 1, lastAttemptUtc = "" },
                new QuestionHistory { questionId = "q1", correctCount = 1, lastAttemptUtc = "" },
                new QuestionHistory { questionId = "removed", correctCount = 1, lastAttemptUtc = "" }
            };

            BadgeStatus status = Find(
                new BadgeService().GetStatuses(saveData, CreateQuestions(2), CreateUnits()),
                BadgeService.ALL_QUESTIONS_ID);

            Assert.That(status.CurrentValue, Is.EqualTo(1));
            Assert.That(status.IsEarned, Is.False);
        }

        /// <summary>初勝利と「つよい」への勝利が、勝敗と強さに合わせて付くことを確認します。</summary>
        [TestCase(false, RivalStrength.Hard, false, false)]
        [TestCase(true, RivalStrength.Easy, true, false)]
        [TestCase(true, RivalStrength.Normal, true, false)]
        [TestCase(true, RivalStrength.Hard, true, true)]
        public void AwardNewBadges_ChecksRivalVictory(
            bool isVictory,
            RivalStrength strength,
            bool expectsFirstWin,
            bool expectsHardWin)
        {
            BattleResult result = CreateResult(8, 4);
            result.isVictory = isVictory;
            result.rivalStrength = strength;

            List<string> ids = Award(SaveData.CreateForNewUser(), result);

            Assert.That(ids.Contains(BadgeService.FIRST_WIN_ID), Is.EqualTo(expectsFirstWin));
            Assert.That(ids.Contains(BadgeService.HARD_WIN_ID), Is.EqualTo(expectsHardWin));
        }

        /// <summary>全問正解のバッジが、5問以上答えて不正解がないときだけ付くことを確認します。</summary>
        [TestCase(4, 4, false)]
        [TestCase(5, 4, false)]
        [TestCase(5, 5, true)]
        [TestCase(8, 8, true)]
        public void AwardNewBadges_ChecksPerfectBattle(int answered, int correct, bool expected)
        {
            List<string> ids = Award(SaveData.CreateForNewUser(), CreateResult(answered, correct));

            Assert.That(ids.Contains(BadgeService.PERFECT_ID), Is.EqualTo(expected));
        }

        /// <summary>過去の記録から、単元クリアによる初勝利だけが分かることを確認します。</summary>
        [Test]
        public void AwardNewBadges_InfersOnlyFirstWinFromOldSave()
        {
            SaveData saveData = SaveData.CreateForNewUser();
            Clear(saveData, "removed_unit");

            Assert.That(
                Award(saveData, null),
                Is.EquivalentTo(new[] { "unit_clear_1", BadgeService.FIRST_WIN_ID }));
        }

        /// <summary>新規の進捗では1つも付かず、IDに重複がないことを確認します。</summary>
        [Test]
        public void GetStatuses_NewUserHasNoBadgesAndUniqueIds()
        {
            SaveData saveData = SaveData.CreateForNewUser();
            Assert.That(Award(saveData, null), Is.Empty);

            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            IReadOnlyList<BadgeStatus> statuses =
                new BadgeService().GetStatuses(saveData, CreateQuestions(2), CreateUnits());
            foreach (BadgeStatus status in statuses)
            {
                Assert.That(ids.Add(status.Id), Is.True, status.Id);
                Assert.That(status.IsEarned, Is.False, status.Id);
            }

            Assert.That(statuses, Has.Count.EqualTo(26));
        }

        /// <summary>3つの対戦すべてで、選んだライバルの強さが結果へ残ることを確認します。</summary>
        [TestCase(BattleMode.Normal)]
        [TestCase(BattleMode.Random)]
        [TestCase(BattleMode.Review)]
        public void BattleResult_KeepsRivalStrength(BattleMode mode)
        {
            BattleSession session = new BattleService().CreateSession(
                CreateQuestions(1), mode, RivalStrength.Hard);
            session.SubmitAnswer(session.CurrentQuestion.correctIndex);

            Assert.That(session.Result.rivalStrength, Is.EqualTo(RivalStrength.Hard));
        }

        /// <summary>バッジを付与し、新しく獲得したIDを返します。</summary>
        private static List<string> Award(SaveData saveData, BattleResult result)
        {
            List<string> ids = new List<string>();
            foreach (BadgeStatus badge in new BadgeService().AwardNewBadges(
                saveData, CreateQuestions(2), CreateUnits(), result, UtcNow))
            {
                ids.Add(badge.Id);
            }

            return ids;
        }

        /// <summary>IDが一致するバッジを返します。</summary>
        private static BadgeStatus Find(IReadOnlyList<BadgeStatus> statuses, string id)
        {
            foreach (BadgeStatus status in statuses)
            {
                if (status.Id == id)
                {
                    return status;
                }
            }

            throw new ArgumentException("バッジがありません: " + id);
        }

        /// <summary>指定したバッジに関係する値だけを設定した進捗を作ります。</summary>
        private static SaveData CreateSave(string badgeId, int value)
        {
            SaveData saveData = SaveData.CreateForNewUser();
            if (badgeId.StartsWith("correct_", StringComparison.Ordinal))
            {
                // 複数の科目に分かれた正解数も合計される。
                saveData.subjectProgress = new[]
                {
                    new SubjectProgress { subjectId = "child_health", answeredCount = value, correctCount = value - 1 },
                    new SubjectProgress { subjectId = "child_nutrition", answeredCount = 5, correctCount = 1 }
                };
            }
            else if (badgeId.StartsWith("streak_", StringComparison.Ordinal))
            {
                saveData.dailyProgress.streakDays = value;
            }
            else if (badgeId.StartsWith("level_", StringComparison.Ordinal))
            {
                saveData.player.level = value;
            }
            else
            {
                string[] unitIds = new string[value];
                for (int index = 0; index < value; index++)
                {
                    unitIds[index] = "other" + index;
                }

                Clear(saveData, unitIds);
            }

            return saveData;
        }

        /// <summary>クリア済み単元を指定したIDに置き換えます。</summary>
        private static void Clear(SaveData saveData, params string[] unitIds)
        {
            saveData.clearedUnits = Array.ConvertAll(
                unitIds,
                delegate(string id)
                {
                    return new ClearedUnitProgress { unitId = id, clearedAtUtc = "2026-12-29T00:00:00Z" };
                });
        }

        /// <summary>回答数と正解数だけを持つ対戦結果を作ります。</summary>
        private static BattleResult CreateResult(int answered, int correct)
        {
            return new BattleResult
            {
                resultId = "r1",
                correctCount = correct,
                answeredQuestionIds = new string[answered]
            };
        }

        /// <summary>2科目3単元の一覧を作ります。</summary>
        private static UnitDefinition[] CreateUnits()
        {
            return new[]
            {
                new UnitDefinition { id = "h1", subjectId = "child_health" },
                new UnitDefinition { id = "h2", subjectId = "child_health" },
                new UnitDefinition { id = "n1", subjectId = "child_nutrition" }
            };
        }

        /// <summary>指定した数の問題を作ります。</summary>
        private static List<QuestionData> CreateQuestions(int count)
        {
            List<QuestionData> questions = new List<QuestionData>();
            for (int index = 0; index < count; index++)
            {
                questions.Add(new QuestionData
                {
                    id = "q" + index,
                    subjectId = "child_health",
                    choices = new[] { "1", "2" },
                    correctIndex = 0
                });
            }

            return questions;
        }
    }
}
