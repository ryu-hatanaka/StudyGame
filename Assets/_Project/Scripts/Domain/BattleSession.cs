using System;
using System.Collections.Generic;

namespace StudyRPG.Domain
{
    /// <summary>戦闘中の出題位置、自分とライバルのHP、回答結果を保持します。</summary>
    public sealed class BattleSession
    {
        private readonly IReadOnlyList<QuestionData> _questions;
        private readonly IReadOnlyList<ChoiceSet> _rivalChoices;
        private readonly BattleBalanceConfig _balanceConfig;
        private readonly BattleMode _battleMode;
        private readonly RivalStrength _rivalStrength;
        private readonly List<string> _answeredQuestionIds = new List<string>();
        private readonly List<string> _correctQuestionIds = new List<string>();
        private readonly List<string> _incorrectQuestionIds = new List<string>();
        private readonly SortedDictionary<string, SubjectAnswerSummary> _subjectAnswerSummaries =
            new SortedDictionary<string, SubjectAnswerSummary>(StringComparer.Ordinal);
        private int _currentQuestionIndex;
        private int _correctCount;
        private int _rivalCorrectCount;
        private bool _isWaitingForNextQuestion;
        private BattleResult _result;
        private int _usedBoldCount;
        private int _usedGuardCount;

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
        public int ComboCount { get; private set; }
        public int RivalComboCount { get; private set; }
        public int SpecialGauge { get; private set; }
        public int RivalSpecialGauge { get; private set; }

        /// <summary>今の問題で選んでいる作戦です。回答するまで変更できます。</summary>
        public BattleTactic Tactic { get; private set; }

        /// <summary>この戦闘で使うダメージや回数の設定を取得します。</summary>
        public BattleBalanceConfig BalanceConfig
        {
            get { return _balanceConfig; }
        }

        public int RemainingBoldCount
        {
            get { return _balanceConfig.MaximumBoldCount - _usedBoldCount; }
        }

        public int RemainingGuardCount
        {
            get { return _balanceConfig.MaximumGuardCount - _usedGuardCount; }
        }

        /// <summary>今の問題でライバルが必殺技を使うかを取得します。正誤とは無関係に、ゲージだけで決まります。</summary>
        public bool IsRivalSpecialComing
        {
            get { return RivalSpecialGauge >= _balanceConfig.SpecialGaugeMaximum; }
        }

        public bool IsFinished
        {
            get { return _result != null; }
        }

        public BattleResult Result
        {
            get { return _result; }
        }

        /// <summary>問題、開始前に決めたライバルの回答、バランス、モード、ライバルの強さから、初期HPのバトルセッションを作成します。</summary>
        internal BattleSession(
            IReadOnlyList<QuestionData> questions,
            IReadOnlyList<ChoiceSet> rivalChoices,
            BattleBalanceConfig balanceConfig,
            BattleMode battleMode,
            RivalStrength rivalStrength)
        {
            if (questions == null)
            {
                throw new ArgumentNullException("questions");
            }

            if (balanceConfig == null)
            {
                throw new ArgumentNullException("balanceConfig");
            }

            if (rivalChoices == null)
            {
                throw new ArgumentNullException("rivalChoices");
            }

            if (rivalChoices.Count != questions.Count)
            {
                throw new ArgumentException(
                    "ライバルの回答は問題と同じ数だけ必要です。",
                    "rivalChoices");
            }

            _questions = questions;
            _rivalChoices = rivalChoices;
            _balanceConfig = balanceConfig;
            _battleMode = battleMode;
            _rivalStrength = rivalStrength;
            PlayerHp = balanceConfig.PlayerMaxHp;
            EnemyHp = balanceConfig.EnemyMaxHp;
        }

        /// <summary>今の問題で指定した作戦を選べるかを返します。</summary>
        public bool CanSelectTactic(BattleTactic tactic)
        {
            if (IsFinished || _isWaitingForNextQuestion)
            {
                return false;
            }

            switch (tactic)
            {
                case BattleTactic.None:
                    return true;
                case BattleTactic.Special:
                    return SpecialGauge >= _balanceConfig.SpecialGaugeMaximum;
                case BattleTactic.Guard:
                    return RemainingGuardCount > 0;
                case BattleTactic.Bold:
                    return RemainingBoldCount > 0;
                default:
                    throw new ArgumentOutOfRangeException("tactic");
            }
        }

        /// <summary>回答前に作戦を1つ選びます。選び直すと前の作戦は取り消され、回数もゲージも減りません。</summary>
        public bool SelectTactic(BattleTactic tactic)
        {
            if (!CanSelectTactic(tactic))
            {
                return false;
            }

            Tactic = tactic;
            return true;
        }

        /// <summary>選択肢を1つだけ選んで回答します。</summary>
        public BattleAnswerResult SubmitAnswer(int choiceIndex)
        {
            return SubmitAnswer(ChoiceSet.Of(choiceIndex));
        }

        /// <summary>回答を一度だけ確定し、ライバルの答えと比べて正誤集計・HP更新・終了判定を行います。「2つ選ぶ」問題は、両方が合ったときだけ正解です。</summary>
        public BattleAnswerResult SubmitAnswer(ChoiceSet selectedChoices)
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
            if (!question.CanAnswer(selectedChoices))
            {
                return CreateRejectedAnswer(BattleAnswerStatus.InvalidChoice);
            }

            ChoiceSet correctChoices = question.GetCorrectChoices();
            bool isCorrect = selectedChoices.Equals(correctChoices);
            ChoiceSet rivalChoices = _rivalChoices[_currentQuestionIndex];
            bool isRivalCorrect = rivalChoices.Equals(correctChoices);
            BattleTactic tactic = Tactic;
            bool isRivalSpecialUsed = IsRivalSpecialComing;
            ComboCount = isCorrect ? ComboCount + 1 : 0;
            RivalComboCount = isRivalCorrect ? RivalComboCount + 1 : 0;
            int comboBonus = _balanceConfig.GetComboBonus(ComboCount);
            int rivalComboBonus = _balanceConfig.GetComboBonus(RivalComboCount);
            int damageToRival = isCorrect
                ? GetDamageToRival(isRivalCorrect, comboBonus, tactic)
                : 0;
            int damageToPlayer = isCorrect
                ? 0
                : GetDamageToPlayer(isRivalCorrect, rivalComboBonus, tactic, isRivalSpecialUsed);
            SpecialGauge = GetNextGauge(SpecialGauge, isCorrect, tactic == BattleTactic.Special);
            RivalSpecialGauge = GetNextGauge(RivalSpecialGauge, isRivalCorrect, isRivalSpecialUsed);
            ConsumeTactic(tactic);
            _answeredQuestionIds.Add(question.id);
            RecordSubjectAnswer(question.subjectId, isCorrect);
            if (isCorrect)
            {
                _correctCount++;
                _correctQuestionIds.Add(question.id);
            }
            else
            {
                _incorrectQuestionIds.Add(question.id);
            }

            if (isRivalCorrect)
            {
                _rivalCorrectCount++;
            }

            EnemyHp = Math.Max(0, EnemyHp - damageToRival);
            PlayerHp = Math.Max(0, PlayerHp - damageToPlayer);

            _isWaitingForNextQuestion = true;
            FinishIfBattleEnded();

            return new BattleAnswerResult(
                isCorrect ? BattleAnswerStatus.Correct : BattleAnswerStatus.Incorrect,
                PlayerHp,
                EnemyHp,
                rivalChoices,
                isRivalCorrect,
                damageToRival,
                damageToPlayer,
                tactic,
                isRivalSpecialUsed,
                comboBonus,
                rivalComboBonus,
                _result);
        }

        /// <summary>自分が正解したときに与えるダメージを、ライバルの正誤、連続正解、作戦から決めます。</summary>
        private int GetDamageToRival(bool isRivalCorrect, int comboBonus, BattleTactic tactic)
        {
            int damage = comboBonus + (isRivalCorrect
                ? _balanceConfig.BothCorrectDamage
                : _balanceConfig.CorrectDamage);
            switch (tactic)
            {
                case BattleTactic.Special:
                    return ApplyPercentage(damage, _balanceConfig.SpecialDamagePercentage);
                case BattleTactic.Guard:
                    return 0;
                case BattleTactic.Bold:
                    return ApplyPercentage(damage, _balanceConfig.BoldDamagePercentage);
                default:
                    return damage;
            }
        }

        /// <summary>自分が不正解のときに受けるダメージを、ライバルの正誤、連続正解、必殺技、自分の作戦から決めます。</summary>
        private int GetDamageToPlayer(
            bool isRivalCorrect,
            int rivalComboBonus,
            BattleTactic tactic,
            bool isRivalSpecialUsed)
        {
            if (tactic == BattleTactic.Guard)
            {
                return 0;
            }

            if (!isRivalCorrect)
            {
                return tactic == BattleTactic.Bold ? _balanceConfig.BoldMissDamage : 0;
            }

            int damage = _balanceConfig.IncorrectDamage + rivalComboBonus;
            if (isRivalSpecialUsed)
            {
                damage = ApplyPercentage(damage, _balanceConfig.SpecialDamagePercentage);
            }

            return tactic == BattleTactic.Bold
                ? ApplyPercentage(damage, _balanceConfig.BoldDamagePercentage)
                : damage;
        }

        /// <summary>ダメージに割合（%）を掛け、端数を切り捨てます。</summary>
        private static int ApplyPercentage(int damage, int percentage)
        {
            return damage * percentage / 100;
        }

        /// <summary>必殺技を使った側のゲージは正誤にかかわらず空にし、それ以外は正解で1つためます。</summary>
        private int GetNextGauge(int gauge, bool isCorrect, bool isSpecialUsed)
        {
            if (isSpecialUsed)
            {
                return 0;
            }

            return isCorrect
                ? Math.Min(_balanceConfig.SpecialGaugeMaximum, gauge + 1)
                : gauge;
        }

        /// <summary>回答が確定した時点で、回数に限りのある作戦を1回分使います。</summary>
        private void ConsumeTactic(BattleTactic tactic)
        {
            if (tactic == BattleTactic.Bold)
            {
                _usedBoldCount++;
            }
            else if (tactic == BattleTactic.Guard)
            {
                _usedGuardCount++;
            }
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
            Tactic = BattleTactic.None;
            return true;
        }

        private bool IsLastQuestion
        {
            get { return _currentQuestionIndex == _questions.Count - 1; }
        }

        /// <summary>HPが0になったか問題が尽きたとき、残りHP、正解数の順に比べて勝敗を確定します。どちらも同じなら、全問正解した場合だけ勝ちとします。</summary>
        private void FinishIfBattleEnded()
        {
            if (EnemyHp > 0 && PlayerHp > 0 && !IsLastQuestion)
            {
                return;
            }

            int comparison = PlayerHp.CompareTo(EnemyHp);
            if (comparison == 0)
            {
                comparison = _correctCount.CompareTo(_rivalCorrectCount);
            }

            // 1問だけの戦闘で「まもり」を使うと、全問正解でも両方が同じになり得る。
            if (comparison == 0 && _correctCount == _questions.Count)
            {
                comparison = 1;
            }

            Finish(isVictory: comparison > 0, isDraw: comparison == 0);
        }

        /// <summary>二重回答や終了後回答などの拒否結果を現在の状態で作成します。</summary>
        private BattleAnswerResult CreateRejectedAnswer(BattleAnswerStatus status)
        {
            return new BattleAnswerResult(status, PlayerHp, EnemyHp, default(ChoiceSet), false, 0, 0, BattleTactic.None, false, 0, 0, _result);
        }

        /// <summary>戦闘結果IDと回答集計を生成し、進捗反映用データを確定します。</summary>
        private void Finish(bool isVictory, bool isDraw)
        {
            QuestionData firstQuestion = _questions.Count > 0 ? _questions[0] : null;
            _result = new BattleResult
            {
                resultId = Guid.NewGuid().ToString("N"),
                isVictory = isVictory,
                isDraw = isDraw,
                correctCount = _correctCount,
                rivalCorrectCount = _rivalCorrectCount,
                subjectId = firstQuestion == null ? null : firstQuestion.subjectId,
                unitId = firstQuestion == null ? null : firstQuestion.unitId,
                battleMode = _battleMode,
                rivalStrength = _rivalStrength,
                subjectAnswerSummaries =
                    new List<SubjectAnswerSummary>(_subjectAnswerSummaries.Values).ToArray(),
                answeredQuestionIds = _answeredQuestionIds.ToArray(),
                correctQuestionIds = _correctQuestionIds.ToArray(),
                incorrectQuestionIds = _incorrectQuestionIds.ToArray()
            };
        }
    }
}
