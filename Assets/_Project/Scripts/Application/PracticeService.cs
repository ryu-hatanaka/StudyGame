using System;
using System.Collections.Generic;
using StudyRPG.Domain;

namespace StudyRPG.Application
{
    /// <summary>選んだ範囲の問題から、ライバルのいない「練習」を作成します。</summary>
    public sealed class PracticeService
    {
        public const int SHORT_QUESTION_COUNT = 10;

        private readonly IBattleRandomSource _randomSource;

        /// <summary>標準乱数源で練習サービスを作成します。</summary>
        public PracticeService()
            : this(new SystemBattleRandomSource())
        {
        }

        /// <summary>指定した乱数源で練習サービスを作成します。</summary>
        public PracticeService(IBattleRandomSource randomSource)
        {
            if (randomSource == null)
            {
                throw new ArgumentNullException(nameof(randomSource));
            }

            _randomSource = randomSource;
        }

        /// <summary>重複のない問題を順不同で出す練習を作成します。最大数が0なら全問を出します。</summary>
        public PracticeSession CreateSession(
            IReadOnlyList<QuestionData> availableQuestions,
            int maximumQuestionCount)
        {
            if (availableQuestions == null)
            {
                throw new ArgumentNullException(nameof(availableQuestions));
            }

            if (maximumQuestionCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumQuestionCount));
            }

            List<QuestionData> questions =
                QuestionSelection.CreateUniqueQuestionList(availableQuestions);
            QuestionSelection.Shuffle(questions, _randomSource);
            questions = QuestionSelection.SpreadSubjects(questions);
            if (maximumQuestionCount > 0 && questions.Count > maximumQuestionCount)
            {
                questions.RemoveRange(
                    maximumQuestionCount,
                    questions.Count - maximumQuestionCount);
            }

            return new PracticeSession(questions.AsReadOnly());
        }
    }
}
