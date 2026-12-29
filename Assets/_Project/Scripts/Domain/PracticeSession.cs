using System;
using System.Collections.Generic;

namespace StudyRPG.Domain
{
    /// <summary>ライバルやHPを使わず、問題を順に解く「練習」の進み具合を保持します。</summary>
    public sealed class PracticeSession
    {
        private readonly IReadOnlyList<QuestionData> _questions;
        private readonly List<string> _incorrectQuestionIds = new List<string>();

        /// <summary>1問以上の問題から、最初の問題を出した状態の練習を作成します。</summary>
        internal PracticeSession(IReadOnlyList<QuestionData> questions)
        {
            if (questions == null)
            {
                throw new ArgumentNullException(nameof(questions));
            }

            if (questions.Count == 0)
            {
                throw new ArgumentException("練習を開始するには1問以上必要です。", nameof(questions));
            }

            _questions = questions;
        }

        public IReadOnlyList<QuestionData> Questions
        {
            get { return _questions; }
        }

        public IReadOnlyList<string> IncorrectQuestionIds
        {
            get { return _incorrectQuestionIds; }
        }

        public int CurrentQuestionIndex { get; private set; }
        public int AnsweredCount { get; private set; }
        public int CorrectCount { get; private set; }

        public QuestionData CurrentQuestion
        {
            get { return _questions[CurrentQuestionIndex]; }
        }

        /// <summary>今の問題に回答済みかを取得します。</summary>
        public bool IsCurrentAnswered
        {
            get { return AnsweredCount > CurrentQuestionIndex; }
        }

        /// <summary>最後の問題まで回答したかを取得します。</summary>
        public bool IsFinished
        {
            get { return AnsweredCount == _questions.Count; }
        }

        /// <summary>答えた問題の正答率を整数パーセントで返します。未回答なら0です。</summary>
        public int CorrectPercentage
        {
            get { return AnsweredCount == 0 ? 0 : CorrectCount * 100 / AnsweredCount; }
        }

        /// <summary>今の問題へ1回だけ回答します。回答済みか、選んだ数や番号が合わなければ受け付けません。</summary>
        internal bool TryAnswer(ChoiceSet selectedChoices, out bool isCorrect)
        {
            isCorrect = false;
            QuestionData question = CurrentQuestion;
            if (IsCurrentAnswered || !question.CanAnswer(selectedChoices))
            {
                return false;
            }

            isCorrect = selectedChoices.Equals(question.GetCorrectChoices());
            AnsweredCount++;
            if (isCorrect)
            {
                CorrectCount++;
            }
            else
            {
                _incorrectQuestionIds.Add(question.id);
            }

            return true;
        }

        /// <summary>回答済みで、次の問題がある場合に進みます。</summary>
        public bool AdvanceToNextQuestion()
        {
            if (!IsCurrentAnswered || IsFinished)
            {
                return false;
            }

            CurrentQuestionIndex++;
            return true;
        }
    }
}
