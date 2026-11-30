using System;

namespace StudyRPG.Domain
{
    /// <summary>問題ごとの正解・不正解回数と最終挑戦時刻を保持します。</summary>
    [Serializable]
    public sealed class QuestionHistory
    {
        public string questionId;
        public int correctCount;
        public int incorrectCount;
        public string lastAttemptUtc;
    }
}
