using System;

namespace StudyRPG.Domain
{
    /// <summary>プレイヤーのレベルと経験値を保持します。</summary>
    [Serializable]
    public sealed class PlayerProgress
    {
        public int level;
        public long exp;
    }

    /// <summary>科目ごとの回答数と正解数を保持します。</summary>
    [Serializable]
    public sealed class SubjectProgress
    {
        public string subjectId;
        public int answeredCount;
        public int correctCount;
    }

    /// <summary>単元の初回クリア時刻を保持します。</summary>
    [Serializable]
    public sealed class ClearedUnitProgress
    {
        public string unitId;
        public string clearedAtUtc;
    }

    /// <summary>獲得したバッジと、その獲得時刻を保持します。</summary>
    [Serializable]
    public sealed class EarnedBadge
    {
        public string badgeId;
        public string earnedAtUtc;
    }
}
