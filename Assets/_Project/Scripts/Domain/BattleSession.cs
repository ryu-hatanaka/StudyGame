using System;
using System.Collections.Generic;

namespace StudyRPG.Domain
{
    /// <summary>戦闘中の出題位置、HP、回答結果を保持します。</summary>
    public sealed class BattleSession
    {
        private readonly IReadOnlyList<QuestionData> _questions;
        private readonly BattleBalanceConfig _balanceConfig;
        private readonly BattleMode _battleMode;
        private readonly List<string> _answeredQuestionIds = new List<string>();
        private readonly List<string> _correctQuestionIds = new List<string>();
        private readonly List<string> _incorrectQuestionIds = new List<string>();
        private readonly SortedDictionary<string, SubjectAnswerSummary> _subjectAnswerSummaries =
            new SortedDictionary<string, SubjectAnswerSummary>(StringComparer.Ordinal);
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

        /// <summary>問題、バランス、モードを受けて初期HPのバトルセッションを作成します。</summary>
        internal BattleSession(
            IReadOnlyList<QuestionData> questions,
            BattleBalanceConfig balanceConfig,
            BattleMode battleMode)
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
            _battleMode = battleMode;
            PlayerHp = balanceConfig.PlayerMaxHp;
            EnemyHp = balanceConfig.EnemyMaxHp;
        }

        /// <summary>回答を一度だけ確定し、正誤集計・HP更新・終了判定を行います。</summary>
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
            _answeredQuestionIds.Add(question.id);
            RecordSubjectAnswer(question.subjectId, isCorrect);
            if (isCorrect)
            {
                _correctCount++;
                _correctQuestionIds.Add(question.id);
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

        /// <summary>科目IDがある回答を科目別集計へ加算します。</summary>
        private void RecordSubjectAnswer(string subjectId, bool isCorrect)
        {
            if (string.IsNullOrWhiteSpace(subjectId))
            {
                return;
            }

            SubjectAnswerSummary summary;
            if (!_subjectAnswerSummaries.TryGetValue(subjectId, out summary))
            {
                summary = new SubjectAnswerSummary { subjectId = subjectId };
                _subjectAnswerSummaries.Add(subjectId, summary);
            }

            summary.answeredCount++;
            if (isCorrect)
            {
                summary.correctCount++;
            }
        }

        /// <summary>回答済みかつ未終了の場合に次の問題へ進みます。</summary>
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

        /// <summary>勝敗条件を確認し、到達時に戦闘結果を確定します。</summary>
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

        /// <summary>二重回答や終了後回答などの拒否結果を現在の状態で作成します。</summary>
        private BattleAnswerResult CreateRejectedAnswer(BattleAnswerStatus status)
        {
            return new BattleAnswerResult(status, PlayerHp, EnemyHp, _result);
        }

        /// <summary>戦闘結果IDと回答集計を生成し、進捗反映用データを確定します。</summary>
        private void Finish(bool isVictory)
        {
            QuestionData firstQuestion = _questions.Count > 0 ? _questions[0] : null;
            _result = new BattleResult
            {
                resultId = Guid.NewGuid().ToString("N"),
                isVictory = isVictory,
                correctCount = _correctCount,
                subjectId = firstQuestion == null ? null : firstQuestion.subjectId,
                unitId = firstQuestion == null ? null : firstQuestion.unitId,
                battleMode = _battleMode,
                subjectAnswerSummaries =
                    new List<SubjectAnswerSummary>(_subjectAnswerSummaries.Values).ToArray(),
                answeredQuestionIds = _answeredQuestionIds.ToArray(),
                correctQuestionIds = _correctQuestionIds.ToArray(),
                incorrectQuestionIds = _incorrectQuestionIds.ToArray()
            };
        }
    }
}
