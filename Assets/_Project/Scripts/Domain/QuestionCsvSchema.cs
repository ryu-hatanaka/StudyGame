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

        private static readonly string[] FormatColumns =
        {
            "format",
            "correctIndex2",
            "statementA",
            "statementB",
            "statementC",
            "statementD"
        };

        public const string SINGLE_FORMAT = "single";
        public const string PICK_TWO_FORMAT = "pick2";
        public const string TRUE_FALSE_FORMAT = "truefalse";
        public const char TRUE_MARK = '\u25CB';
        public const char FALSE_MARK = '\u00D7';
        public const int MINIMUM_STATEMENT_COUNT = 3;
        public const int MAXIMUM_STATEMENT_COUNT = 4;
        public const int CHOICE_COUNT = 5;
        public const int MINIMUM_CORRECT_INDEX = 0;
        public const int MAXIMUM_CORRECT_INDEX = 4;
        public const int MINIMUM_DIFFICULTY = 1;
        public const int MAXIMUM_DIFFICULTY = 5;

        /// <summary>どの問題CSVにもある、基本の12列を返します。</summary>
        public static string[] GetColumns()
        {
            return (string[])Columns.Clone();
        }

        /// <summary>基本の列の後ろに、出題形式の6列を加えた全18列を返します。</summary>
        public static string[] GetColumnsWithFormat()
        {
            string[] columns = new string[Columns.Length + FormatColumns.Length];
            Columns.CopyTo(columns, 0);
            FormatColumns.CopyTo(columns, Columns.Length);
            return columns;
        }
    }
}
