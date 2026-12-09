using System;
using System.Globalization;
using StudyRPG.Domain;

namespace StudyRPG.Application
{
    /// <summary>端末ローカル日付を使って学習ストリークを更新します。</summary>
    public sealed class DailyProgressService
    {
        private const string LOCAL_DATE_FORMAT = "yyyy-MM-dd";

        /// <summary>学習日を記録し、ストリークが変化した場合にtrueを返します。</summary>
        public bool RecordStudyDay(DailyProgress dailyProgress, DateTime localDate)
        {
            if (dailyProgress == null)
            {
                throw new ArgumentNullException(nameof(dailyProgress));
            }

            if (dailyProgress.streakDays < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(dailyProgress),
                    "連続学習日数に負の値は指定できません。");
            }

            DateTime studyDate = localDate.Date;
            string studyDateText = studyDate.ToString(
                LOCAL_DATE_FORMAT,
                CultureInfo.InvariantCulture);
            if (string.Equals(
                dailyProgress.lastStudyLocalDate,
                studyDateText,
                StringComparison.Ordinal))
            {
                return false;
            }

            DateTime previousStudyDate;
            bool studiedPreviousDay =
                DateTime.TryParseExact(
                    dailyProgress.lastStudyLocalDate,
                    LOCAL_DATE_FORMAT,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out previousStudyDate) &&
                previousStudyDate.Date == studyDate.AddDays(-1);

            dailyProgress.streakDays = studiedPreviousDay
                ? checked(dailyProgress.streakDays + 1)
                : 1;
            dailyProgress.lastStudyLocalDate = studyDateText;
            return true;
        }
    }
}
