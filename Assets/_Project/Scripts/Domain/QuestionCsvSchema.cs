using System;

namespace StudyRPG.Domain
{
    /// <summary>問題CSVの列順と値の範囲を定義します。</summary>
    public static class QuestionCsvSchema
    {
        private static readonly string[] Columns =
        {
            "id",
            "subjectId",
            "unitId",
            "questionText",
            "choice1",
            "choice2",
            "choice3",
            "choice4",
            "choice5",
            "correctIndex",
            "explanation",
            "difficulty"
        };

        public const int CHOICE_COUNT = 5;
        public const int MINIMUM_CORRECT_INDEX = 0;
        public const int MAXIMUM_CORRECT_INDEX = 4;
        public const int MINIMUM_DIFFICULTY = 1;
        public const int MAXIMUM_DIFFICULTY = 5;

        public static string[] GetColumns()
        {
            return (string[])Columns.Clone();
        }
    }
}
