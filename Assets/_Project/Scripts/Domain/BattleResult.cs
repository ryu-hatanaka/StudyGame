using System;

namespace StudyRPG.Domain
{
    /// <summary>戦闘の勝敗、正解数、誤答した問題をまとめて保持します。</summary>
    [Serializable]
    public sealed class BattleResult
    {
        public bool isVictory;
        public int correctCount;
        public string[] incorrectQuestionIds;
    }
}
