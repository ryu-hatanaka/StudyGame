using System;

namespace StudyRPG.Domain
{
    /// <summary>最終学習日と連続学習日数を保持します。</summary>
    [Serializable]
    public sealed class DailyProgress
    {
        public string lastStudyLocalDate = "";
        public int streakDays;
    }
}
