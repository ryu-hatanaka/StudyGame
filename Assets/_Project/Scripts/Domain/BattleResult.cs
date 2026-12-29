using System;

namespace StudyRPG.Domain
{
    /// <summary>戦闘の勝敗、正解数、誤答した問題をまとめて保持します。</summary>
    [Serializable]
    public sealed class BattleResult
    {
        public string resultId;
        public bool isVictory;
        public bool isDraw;
        public int correctCount;
        public int rivalCorrectCount;
        public string subjectId;
        public string unitId;
        public BattleMode battleMode;
        public RivalStrength rivalStrength;
        public SubjectAnswerSummary[] subjectAnswerSummaries;
        public string[] answeredQuestionIds;
        public string[] correctQuestionIds;
        public string[] incorrectQuestionIds;
    }

    /// <summary>戦闘で回答した1科目分の回答数と正解数を保持します。</summary>
    [Serializable]
    public sealed class SubjectAnswerSummary
    {
        public string subjectId;
        public int answeredCount;
        public int correctCount;
    }
}
