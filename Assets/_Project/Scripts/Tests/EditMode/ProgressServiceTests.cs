using System;
using NUnit.Framework;
using StudyRPG.Application;
using StudyRPG.Domain;

namespace StudyRPG.Tests.EditMode
{
    /// <summary>EXP計算と戦闘結果の二重適用防止を検証します。</summary>
    public sealed class ProgressServiceTests
    {
        /// <summary>レベル閾値を超えるEXPで繰り越しと複数レベル上昇を計算します。</summary>
        [Test]
        /// <summary>EXP繰り越しと複数レベル上昇を検証します。</summary>
        public void LevelProgression_AppliesCarryAndMultipleLevelUps()
        {
            PlayerProgress player = new PlayerProgress { level = 1, exp = 90 };

            LevelProgressionResult result =
                LevelProgression.Apply(player, 210);

            Assert.That(result.Level, Is.EqualTo(3));
            Assert.That(result.Exp, Is.EqualTo(50));
            Assert.That(result.LevelUps, Is.EqualTo(2));
        }

        /// <summary>同一戦闘結果を二度適用しても履歴とEXPが重複しません。</summary>
        [Test]
        /// <summary>同一結果の二重適用で履歴・EXPが重複しないことを検証します。</summary>
        public void Apply_SameResultTwice_DoesNotDoubleCount()
        {
            SaveData saveData = SaveData.CreateForNewUser();
            BattleResult battleResult = CreateBattleResult(false);
            ProgressService service = new ProgressService();

            ProgressApplyResult first =
                service.Apply(saveData, battleResult, new DateTime(2026, 12, 7, 12, 0, 0, DateTimeKind.Utc));
            ProgressApplyResult second =
                service.Apply(saveData, battleResult, new DateTime(2026, 12, 7, 13, 0, 0, DateTimeKind.Utc));

            Assert.That(first.WasApplied, Is.True);
            Assert.That(first.GainedExp, Is.EqualTo(30));
            Assert.That(second.WasApplied, Is.False);
            Assert.That(saveData.player.exp, Is.EqualTo(30));
            Assert.That(saveData.questionHistories[0].correctCount, Is.EqualTo(1));
            Assert.That(saveData.questionHistories[1].incorrectCount, Is.EqualTo(1));
            Assert.That(saveData.subjectProgress[0].answeredCount, Is.EqualTo(2));
            Assert.That(saveData.clearedUnits, Is.Empty);
        }

        /// <summary>通常戦の勝利だけクリア済み単元へ記録します。</summary>
        [Test]
        /// <summary>通常戦勝利だけクリアバッジが付き、復習戦では付かないことを検証します。</summary>
        public void Apply_NormalVictory_AddsClearBadgeButReviewDoesNot()
        {
            SaveData saveData = SaveData.CreateForNewUser();
            ProgressService service = new ProgressService();
            BattleResult normalResult = CreateBattleResult(true);
            BattleResult reviewResult = CreateBattleResult(true);
            reviewResult.resultId = "review-result";
            reviewResult.battleMode = BattleMode.Review;

            service.Apply(
                saveData,
                normalResult,
                new DateTime(2026, 12, 7, 12, 0, 0, DateTimeKind.Utc));
            service.Apply(
                saveData,
                reviewResult,
                new DateTime(2026, 12, 7, 12, 1, 0, DateTimeKind.Utc));

            Assert.That(saveData.clearedUnits.Length, Is.EqualTo(1));
            Assert.That(saveData.clearedUnits[0].unitId, Is.EqualTo("unit-a"));
        }

        /// <summary>勝敗を指定したテスト用戦闘結果を作成します。</summary>
        private static BattleResult CreateBattleResult(bool isVictory)
        {
            return new BattleResult
            {
                resultId = "battle-result",
                isVictory = isVictory,
                correctCount = 1,
                subjectId = "subject-a",
                unitId = "unit-a",
                battleMode = BattleMode.Normal,
                answeredQuestionIds = new[] { "q001", "q002" },
                correctQuestionIds = new[] { "q001" },
                incorrectQuestionIds = new[] { "q002" }
            };
        }
    }
}
