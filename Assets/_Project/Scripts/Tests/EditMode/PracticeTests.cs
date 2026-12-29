using System;
using System.Collections.Generic;
using NUnit.Framework;
using StudyRPG.Application;
using StudyRPG.Domain;

namespace StudyRPG.Tests.EditMode
{
    /// <summary>練習の出題と、1問ごとの進捗への反映を検証します。</summary>
    public sealed class PracticeTests
    {
        private static readonly DateTime UtcNow =
            new DateTime(2026, 12, 29, 8, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime LocalNow = new DateTime(2026, 12, 29, 17, 0, 0);

        /// <summary>10問では重複なく10問、0の指定では全問が出ることを確認します。</summary>
        [Test]
        public void CreateSession_LimitsOrReturnsAllQuestionsWithoutDuplicates()
        {
            List<QuestionData> questions = CreateQuestions(27);
            questions.Add(questions[0]);
            PracticeService service = new PracticeService();

            PracticeSession shortSession =
                service.CreateSession(questions, PracticeService.SHORT_QUESTION_COUNT);
            PracticeSession allSession = service.CreateSession(questions, 0);

            Assert.That(CountUniqueIds(shortSession), Is.EqualTo(10));
            Assert.That(shortSession.Questions, Has.Count.EqualTo(10));
            Assert.That(CountUniqueIds(allSession), Is.EqualTo(27));
            Assert.That(allSession.Questions, Has.Count.EqualTo(27));
        }

        /// <summary>問題が10問に満たない範囲ではある分だけ出し、0問なら開始しないことを確認します。</summary>
        [Test]
        public void CreateSession_HandlesSmallAndEmptyRanges()
        {
            PracticeService service = new PracticeService();

            Assert.That(service.CreateSession(CreateQuestions(3), 10).Questions, Has.Count.EqualTo(3));
            Assert.Throws<ArgumentException>(() => service.CreateSession(CreateQuestions(0), 10));
        }

        /// <summary>回答が1問ごとに履歴、習熟度、EXP、連続学習へ入り、単元クリアにはならないことを確認します。</summary>
        [Test]
        public void TryAnswer_RecordsEachAnswerImmediately()
        {
            SaveData saveData = SaveData.CreateForNewUser();
            PracticeRun run = CreateRun(saveData, CreateQuestions(2));
            bool isCorrect;

            QuestionData first = run.Session.CurrentQuestion;
            Assert.That(run.TryAnswer(first.correctIndex, UtcNow, LocalNow, out isCorrect), Is.True);
            Assert.That(isCorrect, Is.True);
            Assert.That(saveData.player.exp, Is.EqualTo(5));
            Assert.That(saveData.questionHistories, Has.Length.EqualTo(1));
            Assert.That(saveData.dailyProgress.streakDays, Is.EqualTo(1));

            Assert.That(run.Session.AdvanceToNextQuestion(), Is.True);
            QuestionData second = run.Session.CurrentQuestion;
            Assert.That(run.TryAnswer(second.correctIndex + 1, UtcNow, LocalNow, out isCorrect), Is.True);
            Assert.That(isCorrect, Is.False);

            Assert.That(run.Session.IsFinished, Is.True);
            Assert.That(run.Session.CorrectPercentage, Is.EqualTo(50));
            Assert.That(run.Session.IncorrectQuestionIds, Is.EqualTo(new[] { second.id }));
            Assert.That(run.GainedExp, Is.EqualTo(5));
            Assert.That(saveData.player.exp, Is.EqualTo(5));
            Assert.That(saveData.subjectProgress[0].answeredCount, Is.EqualTo(2));
            Assert.That(saveData.subjectProgress[0].correctCount, Is.EqualTo(1));
            Assert.That(saveData.clearedUnits, Is.Empty);
            Assert.That(saveData.appliedResultIds, Is.Empty);
            Assert.That(
                new ReviewService().GetQuestionsForReview(
                    new[] { first, second },
                    saveData.questionHistories),
                Is.EqualTo(new[] { second }));
        }

        /// <summary>同じ問題への二重回答と範囲外の選択肢が記録されないことを確認します。</summary>
        [Test]
        public void TryAnswer_IgnoresDuplicateAndInvalidChoices()
        {
            SaveData saveData = SaveData.CreateForNewUser();
            PracticeRun run = CreateRun(saveData, CreateQuestions(2));
            int correctIndex = run.Session.CurrentQuestion.correctIndex;
            bool isCorrect;

            Assert.That(run.TryAnswer(-1, UtcNow, LocalNow, out isCorrect), Is.False);
            Assert.That(run.TryAnswer(5, UtcNow, LocalNow, out isCorrect), Is.False);
            Assert.That(run.Session.AdvanceToNextQuestion(), Is.False);
            Assert.That(run.TryAnswer(correctIndex, UtcNow, LocalNow, out isCorrect), Is.True);
            Assert.That(run.TryAnswer(correctIndex, UtcNow, LocalNow, out isCorrect), Is.False);

            Assert.That(saveData.player.exp, Is.EqualTo(5));
            Assert.That(saveData.subjectProgress[0].answeredCount, Is.EqualTo(1));
        }

        /// <summary>練習中に条件を満たしたバッジが、その回答の時点で1度だけ付くことを確認します。</summary>
        [Test]
        public void TryAnswer_AwardsBadgeOnceWhenConditionIsMet()
        {
            SaveData saveData = SaveData.CreateForNewUser();
            PracticeRun run = CreateRun(saveData, CreateQuestions(12));
            for (int index = 0; index < 12; index++)
            {
                bool isCorrect;
                run.TryAnswer(run.Session.CurrentQuestion.correctIndex, UtcNow, LocalNow, out isCorrect);
                Assert.That(
                    HasBadge(saveData, "correct_10"),
                    Is.EqualTo(index >= 9),
                    "正解数 " + (index + 1));
                run.Session.AdvanceToNextQuestion();
            }

            List<string> newIds = new List<string>();
            foreach (BadgeStatus badge in run.NewBadges)
            {
                newIds.Add(badge.Id);
            }

            Assert.That(
                newIds,
                Is.EqualTo(new[] { "correct_10", BadgeService.ALL_QUESTIONS_ID }));
        }

        /// <summary>指定したバッジが保存されているかを返します。</summary>
        private static bool HasBadge(SaveData saveData, string badgeId)
        {
            return Array.Exists(
                saveData.earnedBadges,
                delegate(EarnedBadge badge) { return badge.badgeId == badgeId; });
        }

        /// <summary>出題に含まれる問題IDの種類を数えます。</summary>
        private static int CountUniqueIds(PracticeSession session)
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (QuestionData question in session.Questions)
            {
                ids.Add(question.id);
            }

            return ids.Count;
        }

        /// <summary>全問を出す練習を作ります。</summary>
        private static PracticeRun CreateRun(SaveData saveData, List<QuestionData> questions)
        {
            return new PracticeRun(
                new PracticeService().CreateSession(questions, 0),
                saveData,
                questions,
                new UnitDefinition[0]);
        }

        /// <summary>同じ科目の5択問題を指定した数だけ作ります。</summary>
        private static List<QuestionData> CreateQuestions(int count)
        {
            List<QuestionData> questions = new List<QuestionData>();
            for (int index = 0; index < count; index++)
            {
                questions.Add(new QuestionData
                {
                    id = "q" + index,
                    subjectId = "child_health",
                    unitId = "u1",
                    questionText = "問題",
                    choices = new[] { "1", "2", "3", "4", "5" },
                    correctIndex = index % 4,
                    explanation = "解説"
                });
            }

            return questions;
        }
    }
}
