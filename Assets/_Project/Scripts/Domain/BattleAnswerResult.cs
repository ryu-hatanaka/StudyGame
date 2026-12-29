namespace StudyRPG.Domain
{
    public enum BattleAnswerStatus
    {
        Correct,
        Incorrect,
        InvalidChoice,
        AlreadyAnswered,
        SessionFinished
    }

    /// <summary>1回の回答判定と、その直後の戦闘状態を保持します。</summary>
    public sealed class BattleAnswerResult
    {
        public BattleAnswerStatus Status { get; private set; }
        public bool IsAccepted { get; private set; }
        public bool IsCorrect { get; private set; }
        public int PlayerHp { get; private set; }
        public int EnemyHp { get; private set; }

        /// <summary>ライバルが選んだ選択肢の番号です。回答を受け付けなかった場合は-1です。</summary>
        public int RivalChoiceIndex { get; private set; }
        public bool IsRivalCorrect { get; private set; }
        public int DamageToRival { get; private set; }
        public int DamageToPlayer { get; private set; }

        /// <summary>この問題で自分が使った作戦です。</summary>
        public BattleTactic Tactic { get; private set; }

        /// <summary>この問題でライバルが必殺技を使ったかを表します。不正解で外した場合も含みます。</summary>
        public bool IsRivalSpecialUsed { get; private set; }

        /// <summary>自分の連続正解で増えたダメージです。作戦の倍率を掛ける前の値です。</summary>
        public int ComboBonus { get; private set; }

        /// <summary>ライバルの連続正解で増えたダメージです。必殺技などの倍率を掛ける前の値です。</summary>
        public int RivalComboBonus { get; private set; }
        public BattleResult BattleResult { get; private set; }

        /// <summary>回答判定、ライバルの答え、与えたダメージ、直後の戦闘状態を保持します。</summary>
        internal BattleAnswerResult(
            BattleAnswerStatus status,
            int playerHp,
            int enemyHp,
            int rivalChoiceIndex,
            bool isRivalCorrect,
            int damageToRival,
            int damageToPlayer,
            BattleTactic tactic,
            bool isRivalSpecialUsed,
            int comboBonus,
            int rivalComboBonus,
            BattleResult battleResult)
        {
            Status = status;
            IsAccepted = status == BattleAnswerStatus.Correct || status == BattleAnswerStatus.Incorrect;
            IsCorrect = status == BattleAnswerStatus.Correct;
            PlayerHp = playerHp;
            EnemyHp = enemyHp;
            RivalChoiceIndex = rivalChoiceIndex;
            IsRivalCorrect = isRivalCorrect;
            DamageToRival = damageToRival;
            DamageToPlayer = damageToPlayer;
            Tactic = tactic;
            IsRivalSpecialUsed = isRivalSpecialUsed;
            ComboBonus = comboBonus;
            RivalComboBonus = rivalComboBonus;
            BattleResult = battleResult;
        }
    }
}
