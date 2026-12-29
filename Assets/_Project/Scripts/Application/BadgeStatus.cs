namespace StudyRPG.Application
{
    /// <summary>一覧で絵柄を選ぶための、バッジの種類です。</summary>
    public enum BadgeKind
    {
        Subject,
        Unit,
        CorrectAnswer,
        Streak,
        Level,
        Rival,
        AllQuestions
    }

    /// <summary>1つのバッジの条件、進み具合、獲得状況を保持します。</summary>
    public sealed class BadgeStatus
    {
        /// <summary>バッジの表示内容と進み具合を保持します。現在値は目標値までに抑えます。</summary>
        internal BadgeStatus(
            string id,
            BadgeKind kind,
            string name,
            string condition,
            long currentValue,
            long targetValue,
            string subjectId = null)
        {
            Id = id;
            Kind = kind;
            Name = name;
            Condition = condition;
            CurrentValue = currentValue < targetValue ? currentValue : targetValue;
            TargetValue = targetValue;
            SubjectId = subjectId;
        }

        public string Id { get; private set; }
        public BadgeKind Kind { get; private set; }
        public string Name { get; private set; }
        public string Condition { get; private set; }
        public long CurrentValue { get; private set; }
        public long TargetValue { get; private set; }

        /// <summary>科目制覇のバッジの科目IDです。それ以外はnullです。</summary>
        public string SubjectId { get; private set; }

        /// <summary>獲得時刻です。未獲得ならnullです。</summary>
        public string EarnedAtUtc { get; internal set; }

        public bool IsEarned
        {
            get { return EarnedAtUtc != null; }
        }

        /// <summary>今の記録が条件を満たしているかを取得します。</summary>
        internal bool IsConditionMet
        {
            get { return TargetValue > 0 && CurrentValue >= TargetValue; }
        }
    }
}
