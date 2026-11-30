namespace StudyRPG.Domain
{
    /// <summary>戦闘の初期HP、ダメージ、出題数をまとめます。</summary>
    public sealed class BattleBalanceConfig
    {
        private const int DEFAULT_PLAYER_MAX_HP = 100;
        private const int DEFAULT_ENEMY_MAX_HP = 100;
        private const int DEFAULT_CORRECT_DAMAGE = 40;
        private const int DEFAULT_INCORRECT_DAMAGE = 15;
        private const int MAX_QUESTION_COUNT = 8;
        private const int DEFAULT_MAX_QUESTION_COUNT = MAX_QUESTION_COUNT;

        public static BattleBalanceConfig Default { get; private set; }

        static BattleBalanceConfig()
        {
            Default = new BattleBalanceConfig(
                DEFAULT_PLAYER_MAX_HP,
                DEFAULT_ENEMY_MAX_HP,
                DEFAULT_CORRECT_DAMAGE,
                DEFAULT_INCORRECT_DAMAGE,
                DEFAULT_MAX_QUESTION_COUNT);
        }

        public int PlayerMaxHp { get; private set; }
        public int EnemyMaxHp { get; private set; }
        public int CorrectDamage { get; private set; }
        public int IncorrectDamage { get; private set; }
        public int MaxQuestionCount { get; private set; }

        public BattleBalanceConfig(
            int playerMaxHp,
            int enemyMaxHp,
            int correctDamage,
            int incorrectDamage,
            int maxQuestionCount)
        {
            if (playerMaxHp <= 0)
            {
                throw new System.ArgumentOutOfRangeException("playerMaxHp");
            }

            if (enemyMaxHp <= 0)
            {
                throw new System.ArgumentOutOfRangeException("enemyMaxHp");
            }

            if (correctDamage <= 0)
            {
                throw new System.ArgumentOutOfRangeException("correctDamage");
            }

            if (incorrectDamage <= 0)
            {
                throw new System.ArgumentOutOfRangeException("incorrectDamage");
            }

            if (maxQuestionCount <= 0 || maxQuestionCount > MAX_QUESTION_COUNT)
            {
                throw new System.ArgumentOutOfRangeException(
                    "maxQuestionCount",
                    "出題数は1〜8問の範囲で指定してください。");
            }

            PlayerMaxHp = playerMaxHp;
            EnemyMaxHp = enemyMaxHp;
            CorrectDamage = correctDamage;
            IncorrectDamage = incorrectDamage;
            MaxQuestionCount = maxQuestionCount;
        }
    }
}
