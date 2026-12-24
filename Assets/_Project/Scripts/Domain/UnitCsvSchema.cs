namespace StudyRPG.Domain
{
    /// <summary>単元マスタCSVの列順と並び順の範囲を定義します。</summary>
    public static class UnitCsvSchema
    {
        private static readonly string[] Columns =
        {
            "id",
            "subjectId",
            "displayName",
            "sortOrder"
        };

        public const int MINIMUM_SORT_ORDER = 0;

        /// <summary>単元マスタCSVの列名を定義順で返します。</summary>
        public static string[] GetColumns()
        {
            return (string[])Columns.Clone();
        }
    }
}
