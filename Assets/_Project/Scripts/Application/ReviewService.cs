using System;
using System.Collections.Generic;
using System.Globalization;
using StudyRPG.Domain;

namespace StudyRPG.Application
{
    /// <summary>不正解履歴と問題Catalogから復習戦の問題を選びます。</summary>
    public sealed class ReviewService
    {
        private const int MAX_REVIEW_QUESTION_COUNT = 8;

        /// <summary>最終挑戦日時の古い誤答問題を安定した順序で最大8問返します。</summary>
        public IReadOnlyList<QuestionData> GetQuestionsForReview(
            IReadOnlyList<QuestionData> catalogQuestions,
            QuestionHistory[] questionHistories)
        {
            if (catalogQuestions == null)
            {
                throw new ArgumentNullException(nameof(catalogQuestions));
            }

            Dictionary<string, QuestionHistory> historiesByQuestionId =
                CreateHistoryLookup(questionHistories);
            List<ReviewCandidate> candidates = new List<ReviewCandidate>();
            HashSet<string> includedQuestionIds =
                new HashSet<string>(StringComparer.Ordinal);

            for (int index = 0; index < catalogQuestions.Count; index++)
            {
                QuestionData question = catalogQuestions[index];
                if (question == null ||
                    string.IsNullOrWhiteSpace(question.id) ||
                    !includedQuestionIds.Add(question.id))
                {
                    continue;
                }

                QuestionHistory history;
                if (!historiesByQuestionId.TryGetValue(question.id, out history) ||
                    history.incorrectCount <= 0)
                {
                    continue;
                }

                candidates.Add(new ReviewCandidate(
                    question,
                    ParseLastAttemptUtc(history.lastAttemptUtc),
                    index));
            }

            candidates.Sort(CompareCandidates);
            int resultCount = Math.Min(candidates.Count, MAX_REVIEW_QUESTION_COUNT);
            List<QuestionData> reviewQuestions = new List<QuestionData>(resultCount);
            for (int index = 0; index < resultCount; index++)
            {
                reviewQuestions.Add(candidates[index].Question);
            }

            return reviewQuestions.AsReadOnly();
        }

        /// <summary>保存履歴から問題IDをキーにした最初の有効な履歴を作成します。</summary>
        private static Dictionary<string, QuestionHistory> CreateHistoryLookup(
            QuestionHistory[] questionHistories)
        {
            Dictionary<string, QuestionHistory> histories =
                new Dictionary<string, QuestionHistory>(StringComparer.Ordinal);
            for (int index = 0;
                 questionHistories != null && index < questionHistories.Length;
                 index++)
            {
                QuestionHistory history = questionHistories[index];
                if (history != null &&
                    !string.IsNullOrWhiteSpace(history.questionId) &&
                    !histories.ContainsKey(history.questionId))
                {
                    histories.Add(history.questionId, history);
                }
            }

            return histories;
        }

        /// <summary>保存形式の最終挑戦日時をUTC時刻へ変換します。</summary>
        private static DateTime ParseLastAttemptUtc(string lastAttemptUtc)
        {
            DateTime parsed;
            if (!DateTime.TryParse(
                lastAttemptUtc,
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out parsed))
            {
                throw new InvalidOperationException(
                    "問題履歴の最終挑戦日時を解析できません: " + lastAttemptUtc);
            }

            return parsed.ToUniversalTime();
        }

        /// <summary>挑戦時刻とCatalog内の位置を使って候補を決定的に比較します。</summary>
        private static int CompareCandidates(ReviewCandidate left, ReviewCandidate right)
        {
            int timeComparison = left.LastAttemptUtc.CompareTo(right.LastAttemptUtc);
            return timeComparison != 0
                ? timeComparison
                : left.CatalogIndex.CompareTo(right.CatalogIndex);
        }

        /// <summary>復習候補と元Catalog上の安定位置を保持します。</summary>
        private sealed class ReviewCandidate
        {
            /// <summary>復習問題、最終挑戦日時、Catalog上の位置を保持します。</summary>
            public ReviewCandidate(
                QuestionData question,
                DateTime lastAttemptUtc,
                int catalogIndex)
            {
                Question = question;
                LastAttemptUtc = lastAttemptUtc;
                CatalogIndex = catalogIndex;
            }

            public QuestionData Question { get; private set; }
            public DateTime LastAttemptUtc { get; private set; }
            public int CatalogIndex { get; private set; }
        }
    }
}
