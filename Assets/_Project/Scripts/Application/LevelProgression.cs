using System;
using StudyRPG.Domain;

namespace StudyRPG.Application
{
    /// <summary>EXP閾値を使ってレベル上昇と繰り越しを計算します。</summary>
    public sealed class LevelProgression
    {
        /// <summary>現在レベルに必要なEXP閾値を返します。</summary>
        public static long GetRequiredExp(int level)
        {
            if (level < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(level));
            }

            return 100L + (level - 1) * 50L;
        }

        /// <summary>獲得EXPをレベルへ反映し、上昇結果を返します。</summary>
        public static LevelProgressionResult Apply(
            PlayerProgress player,
            long gainedExp)
        {
            if (player == null)
            {
                throw new ArgumentNullException(nameof(player));
            }

            if (gainedExp < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(gainedExp));
            }

            int previousLevel = player.level;
            long previousExp = player.exp;
            long exp = player.exp + gainedExp;
            int level = player.level;

            for (int nextLevel = level;
                 exp >= GetRequiredExp(nextLevel);
                 nextLevel++)
            {
                exp -= GetRequiredExp(nextLevel);
                level = nextLevel + 1;
            }

            player.level = level;
            player.exp = exp;
            return new LevelProgressionResult(
                previousLevel,
                previousExp,
                player.level,
                player.exp,
                gainedExp);
        }
    }

    /// <summary>レベル進行の適用前後を保持します。</summary>
    public sealed class LevelProgressionResult
    {
        /// <summary>レベル進行の適用前後と獲得EXPを保持する結果を作成します。</summary>
        public LevelProgressionResult(
            int previousLevel,
            long previousExp,
            int level,
            long exp,
            long gainedExp)
        {
            PreviousLevel = previousLevel;
            PreviousExp = previousExp;
            Level = level;
            Exp = exp;
            GainedExp = gainedExp;
        }

        public int PreviousLevel { get; private set; }
        public long PreviousExp { get; private set; }
        public int Level { get; private set; }
        public long Exp { get; private set; }
        public long GainedExp { get; private set; }
        public int LevelUps { get { return Level - PreviousLevel; } }
    }
}
