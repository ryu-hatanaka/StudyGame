using System;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using StudyRPG.Application;
using StudyRPG.Domain;

namespace StudyRPG.Tests.EditMode
{
    /// <summary>復習戦の対象選定順、安定性、件数上限を検証します。</summary>
    public sealed class ReviewServiceTests
    {
        /// <summary>誤答履歴のみを最終挑戦日時の古い順に選びます。</summary>
        [Test]
        public void GetQuestionsForReview_ReturnsIncorrectQuestionsFromOldestAttempt()
        {
            QuestionData[] questions =
            {
                CreateQuestion("q-new"),
                CreateQuestion("q-correct"),
                CreateQuestion("q-old")
            };
            QuestionHistory[] histories =
            {
                CreateHistory("q-new", 0, 1, CreateUtcDate(3)),
                CreateHistory("q-correct", 2, 0, CreateUtcDate(1)),
                CreateHistory("q-old", 1, 1, CreateUtcDate(1))
            };

            IReadOnlyList<QuestionData> result =
                new ReviewService().GetQuestionsForReview(questions, histories);

            Assert.That(result.Count, Is.EqualTo(2));
            Assert.That(result[0].id, Is.EqualTo("q-old"));
            Assert.That(result[1].id, Is.EqualTo("q-new"));
        }

        /// <summary>同時刻の候補をCatalog内の順番のまま返します。</summary>
        [Test]
        public void GetQuestionsForReview_KeepsCatalogOrderForEqualAttemptTimes()
        {
            QuestionData[] questions =
            {
                CreateQuestion("q-second"),
                CreateQuestion("q-first")
            };
            QuestionHistory[] histories =
            {
                CreateHistory("q-first", 0, 1, CreateUtcDate(1)),
                CreateHistory("q-second", 0, 1, CreateUtcDate(1))
            };

            IReadOnlyList<QuestionData> result =
                new ReviewService().GetQuestionsForReview(questions, histories);

            Assert.That(result[0].id, Is.EqualTo("q-second"));
            Assert.That(result[1].id, Is.EqualTo("q-first"));
        }

        /// <summary>復習対象が8問を超える場合に古い8問へ制限します。</summary>
        [Test]
        public void GetQuestionsForReview_LimitsResultsToEight()
        {
            QuestionData[] questions = new QuestionData[10];
            QuestionHistory[] histories = new QuestionHistory[10];
            for (int index = 0; index < questions.Length; index++)
            {
                string questionId = "q-" + index;
                questions[index] = CreateQuestion(questionId);
                histories[index] = CreateHistory(
                    questionId,
                    0,
                    1,
                    CreateUtcDate(index + 1));
            }

            IReadOnlyList<QuestionData> result =
                new ReviewService().GetQuestionsForReview(questions, histories);

            Assert.That(result.Count, Is.EqualTo(8));
            Assert.That(result[0].id, Is.EqualTo("q-0"));
            Assert.That(result[7].id, Is.EqualTo("q-7"));
        }

        /// <summary>復習対象が0件の場合に空の一覧を返して開始不可を判定可能にします。</summary>
        [Test]
        public void GetQuestionsForReview_ReturnsEmptyWhenThereAreNoIncorrectAnswers()
        {
            QuestionData[] questions = { CreateQuestion("q-1") };
            QuestionHistory[] histories =
            {
                CreateHistory("q-1", 2, 0, CreateUtcDate(1))
            };

            IReadOnlyList<QuestionData> result =
                new ReviewService().GetQuestionsForReview(questions, histories);

            Assert.That(result, Is.Empty);
        }

        /// <summary>指定日のUTC日時を問題履歴の保存形式で作成します。</summary>
        private static string CreateUtcDate(int day)
        {
            return new DateTime(2026, 12, day, 0, 0, 0, DateTimeKind.Utc)
                .ToString("O", CultureInfo.InvariantCulture);
        }

        /// <summary>問題IDのみを持つ復習用問題データを作成します。</summary>
        private static QuestionData CreateQuestion(string questionId)
        {
            return new QuestionData { id = questionId };
        }

        /// <summary>問題ID、正誤回数、最終挑戦日時を持つ履歴を作成します。</summary>
        private static QuestionHistory CreateHistory(
            string questionId,
            int correctCount,
            int incorrectCount,
            string lastAttemptUtc)
        {
            return new QuestionHistory
            {
                questionId = questionId,
                correctCount = correctCount,
                incorrectCount = incorrectCount,
                lastAttemptUtc = lastAttemptUtc
            };
        }
    }
}
