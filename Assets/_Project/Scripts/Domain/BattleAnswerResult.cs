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
        public BattleResult BattleResult { get; private set; }

        internal BattleAnswerResult(
            BattleAnswerStatus status,
            int playerHp,
            int enemyHp,
            BattleResult battleResult)
        {
            Status = status;
            IsAccepted = status == BattleAnswerStatus.Correct || status == BattleAnswerStatus.Incorrect;
            IsCorrect = status == BattleAnswerStatus.Correct;
            PlayerHp = playerHp;
            EnemyHp = enemyHp;
            BattleResult = battleResult;
        }
    }
}
