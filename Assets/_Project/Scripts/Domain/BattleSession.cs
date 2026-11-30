using System;
using System.Collections.Generic;

namespace StudyRPG.Domain
{
    /// <summary>戦闘中の出題位置、HP、回答結果を保持します。</summary>
    public sealed class BattleSession
    {
        private readonly IReadOnlyList<QuestionData> _questions;
        private readonly BattleBalanceConfig _balanceConfig;
        private readonly List<string> _incorrectQuestionIds = new List<string>();
        private int _currentQuestionIndex;
        private int _correctCount;
        private bool _isWaitingForNextQuestion;
        private BattleResult _result;

        public IReadOnlyList<QuestionData> Questions
        {
            get { return _questions; }
        }

        public QuestionData CurrentQuestion
        {
            get
            {
                if (IsFinished)
                {
                    return null;
                }

                return _questions[_currentQuestionIndex];
            }
        }

        public int CurrentQuestionIndex
        {
            get { return _currentQuestionIndex; }
        }

        public int PlayerHp { get; private set; }
        public int EnemyHp { get; private set; }
        public bool IsFinished
        {
            get { return _result != null; }
        }

        public BattleResult Result
        {
            get { return _result; }
        }

        internal BattleSession(IReadOnlyList<QuestionData> questions, BattleBalanceConfig balanceConfig)
        {
            if (questions == null)
            {
                throw new ArgumentNullException("questions");
            }

            if (balanceConfig == null)
            {
                throw new ArgumentNullException("balanceConfig");
            }

            _questions = questions;
            _balanceConfig = balanceConfig;
            PlayerHp = balanceConfig.PlayerMaxHp;
            EnemyHp = balanceConfig.EnemyMaxHp;
        }

        public BattleAnswerResult SubmitAnswer(int choiceIndex)
        {
            if (IsFinished)
            {
                return CreateRejectedAnswer(BattleAnswerStatus.SessionFinished);
            }

            if (_isWaitingForNextQuestion)
            {
                return CreateRejectedAnswer(BattleAnswerStatus.AlreadyAnswered);
            }

            QuestionData question = CurrentQuestion;
            if (choiceIndex < 0 || choiceIndex >= question.choices.Length)
            {
                return CreateRejectedAnswer(BattleAnswerStatus.InvalidChoice);
            }

            bool isCorrect = choiceIndex == question.correctIndex;
            if (isCorrect)
            {
                _correctCount++;
                EnemyHp = Math.Max(0, EnemyHp - _balanceConfig.CorrectDamage);
            }
            else
            {
                _incorrectQuestionIds.Add(question.id);
                PlayerHp = Math.Max(0, PlayerHp - _balanceConfig.IncorrectDamage);
            }

            _isWaitingForNextQuestion = true;
            FinishIfBattleEnded();

            return new BattleAnswerResult(
                isCorrect ? BattleAnswerStatus.Correct : BattleAnswerStatus.Incorrect,
                PlayerHp,
                EnemyHp,
                _result);
        }

        public bool AdvanceToNextQuestion()
        {
            if (IsFinished || !_isWaitingForNextQuestion || IsLastQuestion)
            {
                return false;
            }

            _currentQuestionIndex++;
            _isWaitingForNextQuestion = false;
            return true;
        }

        private bool IsLastQuestion
        {
            get { return _currentQuestionIndex == _questions.Count - 1; }
        }

        private void FinishIfBattleEnded()
        {
            if (EnemyHp == 0)
            {
                Finish(isVictory: true);
            }
            else if (PlayerHp == 0 || IsLastQuestion)
            {
                Finish(isVictory: false);
            }
        }

        private BattleAnswerResult CreateRejectedAnswer(BattleAnswerStatus status)
        {
            return new BattleAnswerResult(status, PlayerHp, EnemyHp, _result);
        }

        private void Finish(bool isVictory)
        {
            _result = new BattleResult
            {
                isVictory = isVictory,
                correctCount = _correctCount,
                incorrectQuestionIds = _incorrectQuestionIds.ToArray()
            };
        }
    }
}
