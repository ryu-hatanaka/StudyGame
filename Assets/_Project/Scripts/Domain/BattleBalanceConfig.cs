namespace StudyRPG.Domain
{
    /// <summary>戦闘の初期HP、ダメージ、出題数、ライバルの正解率をまとめます。EnemyはライバルのHPを表します。</summary>
    public sealed class BattleBalanceConfig
    {
        private const int DEFAULT_PLAYER_MAX_HP = 100;
        private const int DEFAULT_ENEMY_MAX_HP = 100;
        private const int DEFAULT_CORRECT_DAMAGE = 35;
        private const int DEFAULT_BOTH_CORRECT_DAMAGE = 5;
        private const int DEFAULT_INCORRECT_DAMAGE = 32;
        private const int EASY_RIVAL_CORRECT_PERCENTAGE = 40;
        private const int NORMAL_RIVAL_CORRECT_PERCENTAGE = 60;
        private const int HARD_RIVAL_CORRECT_PERCENTAGE = 80;
        private const int DEFAULT_COMBO_BONUS_STEP = 5;
        private const int DEFAULT_MAXIMUM_COMBO_BONUS = 10;
        private const int DEFAULT_SPECIAL_GAUGE_MAXIMUM = 3;
        private const int DEFAULT_SPECIAL_DAMAGE_PERCENTAGE = 150;
        private const int DEFAULT_BOLD_DAMAGE_PERCENTAGE = 125;
        private const int DEFAULT_BOLD_MISS_DAMAGE = 15;
        private const int DEFAULT_MAXIMUM_BOLD_COUNT = 2;
        private const int DEFAULT_MAXIMUM_GUARD_COUNT = 1;
        private const int STANDARD_DIFFICULTY = 2;
        private const int DIFFICULTY_PERCENTAGE_STEP = 10;
        private const int MINIMUM_RIVAL_CORRECT_PERCENTAGE = 10;
        private const int MAXIMUM_RIVAL_CORRECT_PERCENTAGE = 95;
        private const int MAX_QUESTION_COUNT = 8;
        private const int DEFAULT_MAX_QUESTION_COUNT = MAX_QUESTION_COUNT;

        public static BattleBalanceConfig Default { get; private set; }

        static BattleBalanceConfig()
        {
            Default = new BattleBalanceConfig(
                DEFAULT_PLAYER_MAX_HP,
                DEFAULT_ENEMY_MAX_HP,
                DEFAULT_CORRECT_DAMAGE,
                DEFAULT_BOTH_CORRECT_DAMAGE,
                DEFAULT_INCORRECT_DAMAGE,
                DEFAULT_MAX_QUESTION_COUNT);
        }

        public int PlayerMaxHp { get; private set; }
        public int EnemyMaxHp { get; private set; }

        /// <summary>自分だけが正解したとき、ライバルへ与えるダメージです。</summary>
        public int CorrectDamage { get; private set; }

        /// <summary>両方が正解したとき、ライバルへ与えるダメージです。</summary>
        public int BothCorrectDamage { get; private set; }

        /// <summary>ライバルだけが正解したとき、自分が受けるダメージです。</summary>
        public int IncorrectDamage { get; private set; }

        public int MaxQuestionCount { get; private set; }

        /// <summary>連続正解が1つ増えるごとに加えるダメージです。</summary>
        public int ComboBonusStep { get; private set; }
        public int MaximumComboBonus { get; private set; }

        /// <summary>必殺技を使うために必要な正解数です。</summary>
        public int SpecialGaugeMaximum { get; private set; }

        /// <summary>必殺技のときのダメージの割合（%）です。</summary>
        public int SpecialDamagePercentage { get; private set; }

        /// <summary>「強気」のときに与える、または受けるダメージの割合（%）です。</summary>
        public int BoldDamagePercentage { get; private set; }

        /// <summary>「強気」で両方が不正解だったとき、自分が受けるダメージです。</summary>
        public int BoldMissDamage { get; private set; }
        public int MaximumBoldCount { get; private set; }
        public int MaximumGuardCount { get; private set; }

        /// <summary>バランス値を検証して作成します。全問正解で必ず勝てるよう、ライバルのHPは自分のHP以下に限ります。</summary>
        public BattleBalanceConfig(
            int playerMaxHp,
            int enemyMaxHp,
            int correctDamage,
            int bothCorrectDamage,
            int incorrectDamage,
            int maxQuestionCount,
            int comboBonusStep = DEFAULT_COMBO_BONUS_STEP,
            int maximumComboBonus = DEFAULT_MAXIMUM_COMBO_BONUS,
            int specialDamagePercentage = DEFAULT_SPECIAL_DAMAGE_PERCENTAGE,
            int boldDamagePercentage = DEFAULT_BOLD_DAMAGE_PERCENTAGE,
            int boldMissDamage = DEFAULT_BOLD_MISS_DAMAGE)
        {
            if (playerMaxHp <= 0)
            {
                throw new System.ArgumentOutOfRangeException("playerMaxHp");
            }

            if (enemyMaxHp <= 0 || enemyMaxHp > playerMaxHp)
            {
                throw new System.ArgumentOutOfRangeException(
                    "enemyMaxHp",
                    "ライバルのHPは1以上、自分のHP以下で指定してください。");
            }

            if (correctDamage <= 0)
            {
                throw new System.ArgumentOutOfRangeException("correctDamage");
            }

            if (bothCorrectDamage <= 0)
            {
                throw new System.ArgumentOutOfRangeException("bothCorrectDamage");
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

            if (comboBonusStep < 0)
            {
                throw new System.ArgumentOutOfRangeException("comboBonusStep");
            }

            if (maximumComboBonus < 0)
            {
                throw new System.ArgumentOutOfRangeException("maximumComboBonus");
            }

            if (specialDamagePercentage < 100)
            {
                throw new System.ArgumentOutOfRangeException("specialDamagePercentage");
            }

            if (boldDamagePercentage < 100)
            {
                throw new System.ArgumentOutOfRangeException("boldDamagePercentage");
            }

            if (boldMissDamage < 0)
            {
                throw new System.ArgumentOutOfRangeException("boldMissDamage");
            }

            PlayerMaxHp = playerMaxHp;
            EnemyMaxHp = enemyMaxHp;
            CorrectDamage = correctDamage;
            BothCorrectDamage = bothCorrectDamage;
            IncorrectDamage = incorrectDamage;
            MaxQuestionCount = maxQuestionCount;
            ComboBonusStep = comboBonusStep;
            MaximumComboBonus = maximumComboBonus;
            SpecialGaugeMaximum = DEFAULT_SPECIAL_GAUGE_MAXIMUM;
            SpecialDamagePercentage = specialDamagePercentage;
            BoldDamagePercentage = boldDamagePercentage;
            BoldMissDamage = boldMissDamage;
            MaximumBoldCount = DEFAULT_MAXIMUM_BOLD_COUNT;
            MaximumGuardCount = DEFAULT_MAXIMUM_GUARD_COUNT;
        }

        /// <summary>今回の正解を含む連続正解数から、追加ダメージを返します。1問目は0です。</summary>
        public int GetComboBonus(int comboCount)
        {
            return comboCount <= 1
                ? 0
                : System.Math.Min(MaximumComboBonus, (comboCount - 1) * ComboBonusStep);
        }

        /// <summary>強さと問題の難易度から、ライバルが正解する確率（%）を返します。難易度の指定がない問題は標準として扱います。</summary>
        public int GetRivalCorrectPercentage(RivalStrength strength, int difficulty)
        {
            int percentage;
            switch (strength)
            {
                case RivalStrength.Easy:
                    percentage = EASY_RIVAL_CORRECT_PERCENTAGE;
                    break;
                case RivalStrength.Normal:
                    percentage = NORMAL_RIVAL_CORRECT_PERCENTAGE;
                    break;
                case RivalStrength.Hard:
                    percentage = HARD_RIVAL_CORRECT_PERCENTAGE;
                    break;
                default:
                    throw new System.ArgumentOutOfRangeException("strength");
            }

            int effectiveDifficulty = difficulty <= 0 ? STANDARD_DIFFICULTY : difficulty;
            percentage +=
                (STANDARD_DIFFICULTY - effectiveDifficulty) * DIFFICULTY_PERCENTAGE_STEP;
            return System.Math.Max(
                MINIMUM_RIVAL_CORRECT_PERCENTAGE,
                System.Math.Min(MAXIMUM_RIVAL_CORRECT_PERCENTAGE, percentage));
        }
    }
}
