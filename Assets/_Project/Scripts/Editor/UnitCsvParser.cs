using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using StudyRPG.Domain;

namespace StudyRPG.Editor
{
    /// <summary>単元マスタCSVを解析し、表示情報と単元IDの一意性を検証します。</summary>
    public static class UnitCsvParser
    {
        /// <summary>CSVの内容を検証し、問題があれば行・列付きのエラーを返します。</summary>
        public static UnitCsvValidationResult Validate(string csvContent)
        {
            List<UnitDefinition> units = new List<UnitDefinition>();
            List<UnitCsvValidationError> errors = new List<UnitCsvValidationError>();
            if (csvContent == null)
            {
                errors.Add(new UnitCsvValidationError(1, "header", null, "CSVの内容がありません。"));
                return new UnitCsvValidationResult(units, errors);
            }

            if (csvContent.Length > 0 && csvContent[0] == '\uFEFF')
            {
                csvContent = csvContent.Substring(1);
            }

            List<CsvRow> rows;
            try
            {
                rows = ParseRows(csvContent);
            }
            catch (CsvParseException exception)
            {
                string[] columns = UnitCsvSchema.GetColumns();
                string columnName = exception.ColumnIndex >= 0 && exception.ColumnIndex < columns.Length
                    ? columns[exception.ColumnIndex]
                    : "column " + (exception.ColumnIndex + 1).ToString(CultureInfo.InvariantCulture);
                errors.Add(new UnitCsvValidationError(
                    exception.LineNumber,
                    columnName,
                    exception.UnitId,
                    exception.Message));
                return new UnitCsvValidationResult(units, errors);
            }

            string[] expectedColumns = UnitCsvSchema.GetColumns();
            if (rows.Count == 0)
            {
                errors.Add(new UnitCsvValidationError(1, "header", null, "CSVヘッダーがありません。"));
                return new UnitCsvValidationResult(units, errors);
            }

            CsvRow header = rows[0];
            bool validHeader = header.Fields.Count == expectedColumns.Length;
            if (!validHeader)
            {
                errors.Add(new UnitCsvValidationError(
                    header.LineNumber,
                    "header",
                    null,
                    "列数が不正です。期待値は " + expectedColumns.Length.ToString(CultureInfo.InvariantCulture)
                    + " 列ですが、実際は " + header.Fields.Count.ToString(CultureInfo.InvariantCulture) + " 列です。"));
            }

            int columnsToCompare = Math.Min(header.Fields.Count, expectedColumns.Length);
            for (int i = 0; i < columnsToCompare; i++)
            {
                if (!string.Equals(header.Fields[i], expectedColumns[i], StringComparison.Ordinal))
                {
                    validHeader = false;
                    errors.Add(new UnitCsvValidationError(
                        header.LineNumber,
                        expectedColumns[i],
                        null,
                        "ヘッダー名または列順が不正です。期待値 '" + expectedColumns[i]
                        + "'、実際値 '" + header.Fields[i] + "'。"));
                }
            }

            for (int i = header.Fields.Count; i < expectedColumns.Length; i++)
            {
                validHeader = false;
                errors.Add(new UnitCsvValidationError(
                    header.LineNumber,
                    expectedColumns[i],
                    null,
                    "必須ヘッダーがありません。"));
            }

            if (!validHeader)
            {
                return new UnitCsvValidationResult(units, errors);
            }

            if (rows.Count == 1)
            {
                errors.Add(new UnitCsvValidationError(2, "id", null, "単元データがありません。"));
                return new UnitCsvValidationResult(units, errors);
            }

            HashSet<string> unitIds = new HashSet<string>(StringComparer.Ordinal);
            Dictionary<string, HashSet<int>> sortOrdersBySubject =
                new Dictionary<string, HashSet<int>>(StringComparer.Ordinal);
            for (int rowIndex = 1; rowIndex < rows.Count; rowIndex++)
            {
                CsvRow row = rows[rowIndex];
                string unitId = row.Fields.Count > 0 ? row.Fields[0] : null;
                int errorCountBeforeRow = errors.Count;
                if (row.Fields.Count != expectedColumns.Length)
                {
                    errors.Add(new UnitCsvValidationError(
                        row.LineNumber,
                        "columns",
                        unitId,
                        "列数が不正です。期待値は " + expectedColumns.Length.ToString(CultureInfo.InvariantCulture)
                        + " 列ですが、実際は " + row.Fields.Count.ToString(CultureInfo.InvariantCulture) + " 列です。"));
                }

                string[] values = new string[expectedColumns.Length];
                for (int columnIndex = 0; columnIndex < expectedColumns.Length; columnIndex++)
                {
                    values[columnIndex] = columnIndex < row.Fields.Count
                        ? row.Fields[columnIndex]
                        : string.Empty;
                    if (string.IsNullOrWhiteSpace(values[columnIndex]))
                    {
                        errors.Add(new UnitCsvValidationError(
                            row.LineNumber,
                            expectedColumns[columnIndex],
                            unitId,
                            "必須値が空です。"));
                    }
                }

                if (!string.IsNullOrWhiteSpace(unitId) && !unitIds.Add(unitId))
                {
                    errors.Add(new UnitCsvValidationError(
                        row.LineNumber,
                        "id",
                        unitId,
                        "単元IDが重複しています。単元IDはセーブデータとの整合のため全体で一意にしてください。"));
                }

                bool subjectIsDefined = !string.IsNullOrWhiteSpace(values[1])
                    && SubjectDefinition.TryGetById(values[1], out _);
                if (!string.IsNullOrWhiteSpace(values[1]) && !subjectIsDefined)
                {
                    errors.Add(new UnitCsvValidationError(
                        row.LineNumber,
                        "subjectId",
                        unitId,
                        "未定義の科目コードです。"));
                }

                int sortOrder = 0;
                bool validSortOrder = !string.IsNullOrWhiteSpace(values[3])
                    && int.TryParse(values[3], NumberStyles.None, CultureInfo.InvariantCulture, out sortOrder)
                    && sortOrder >= UnitCsvSchema.MINIMUM_SORT_ORDER;
                if (!string.IsNullOrWhiteSpace(values[3]) && !validSortOrder)
                {
                    errors.Add(new UnitCsvValidationError(
                        row.LineNumber,
                        "sortOrder",
                        unitId,
                        "並び順は0以上の整数で指定してください。"));
                }

                if (subjectIsDefined && validSortOrder)
                {
                    HashSet<int> subjectSortOrders;
                    if (!sortOrdersBySubject.TryGetValue(values[1], out subjectSortOrders))
                    {
                        subjectSortOrders = new HashSet<int>();
                        sortOrdersBySubject.Add(values[1], subjectSortOrders);
                    }

                    if (!subjectSortOrders.Add(sortOrder))
                    {
                        errors.Add(new UnitCsvValidationError(
                            row.LineNumber,
                            "sortOrder",
                            unitId,
                            "同じ科目内で並び順を重複させることはできません。"));
                    }
                }

                if (errors.Count == errorCountBeforeRow)
                {
                    units.Add(new UnitDefinition
                    {
                        id = values[0],
                        subjectId = values[1],
                        displayName = values[2],
                        sortOrder = sortOrder
                    });
                }
            }

            return new UnitCsvValidationResult(units, errors);
        }

        /// <summary>RFC 4180形式のCSV行を読み取り、物理行番号付きで返します。</summary>
        private static List<CsvRow> ParseRows(string text)
        {
            List<CsvRow> rows = new List<CsvRow>();
            List<string> fields = new List<string>();
            StringBuilder field = new StringBuilder();
            int lineNumber = 1;
            int rowLineNumber = 1;
            int fieldIndex = 0;
            CsvFieldState state = CsvFieldState.Start;

            for (int index = 0; index < text.Length; index++)
            {
                char character = text[index];
                if (state == CsvFieldState.Quoted)
                {
                    if (character == '"')
                    {
                        if (index + 1 < text.Length && text[index + 1] == '"')
                        {
                            field.Append('"');
                            index++;
                        }
                        else
                        {
                            state = CsvFieldState.AfterQuote;
                        }
                    }
                    else
                    {
                        field.Append(character);
                        if (character == '\r')
                        {
                            if (index + 1 < text.Length && text[index + 1] == '\n')
                            {
                                field.Append('\n');
                                index++;
                            }

                            lineNumber++;
                        }
                        else if (character == '\n')
                        {
                            lineNumber++;
                        }
                    }

                    continue;
                }

                if (character == '\r' || character == '\n')
                {
                    fields.Add(field.ToString());
                    rows.Add(new CsvRow(rowLineNumber, fields));
                    fields = new List<string>();
                    field.Clear();
                    state = CsvFieldState.Start;
                    fieldIndex = 0;
                    if (character == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
                    {
                        index++;
                    }

                    lineNumber++;
                    rowLineNumber = lineNumber;
                    continue;
                }

                if (character == ',')
                {
                    fields.Add(field.ToString());
                    field.Clear();
                    state = CsvFieldState.Start;
                    fieldIndex++;
                    continue;
                }

                if (state == CsvFieldState.Start)
                {
                    if (character == '"')
                    {
                        state = CsvFieldState.Quoted;
                    }
                    else
                    {
                        field.Append(character);
                        state = CsvFieldState.Unquoted;
                    }

                    continue;
                }

                if (state == CsvFieldState.Unquoted)
                {
                    if (character == '"')
                    {
                        throw CreateParseException("引用符はセルの先頭に置いてください。", lineNumber, fieldIndex, fields, field);
                    }

                    field.Append(character);
                    continue;
                }

                throw CreateParseException(
                    "閉じ引用符の後にはカンマまたは改行だけを指定できます。",
                    lineNumber,
                    fieldIndex,
                    fields,
                    field,
                    character);
            }

            if (state == CsvFieldState.Quoted)
            {
                throw CreateParseException("引用符が閉じられていません。", lineNumber, fieldIndex, fields, field);
            }

            if (field.Length > 0 || fields.Count > 0 || state == CsvFieldState.AfterQuote)
            {
                fields.Add(field.ToString());
                rows.Add(new CsvRow(rowLineNumber, fields));
            }

            return rows;
        }

        /// <summary>CSV構文エラーに位置と可能な場合は単元IDを付けます。</summary>
        private static CsvParseException CreateParseException(
            string message,
            int lineNumber,
            int fieldIndex,
            IList<string> fields,
            StringBuilder field,
            char? unexpectedCharacter = null)
        {
            string unitId = fields.Count > 0
                ? fields[0]
                : fieldIndex == 0 ? field.ToString() : null;
            if (unexpectedCharacter.HasValue)
            {
                message += " 不正な文字 '" + unexpectedCharacter.Value + "'。";
            }

            return new CsvParseException(message, lineNumber, fieldIndex, unitId);
        }

        /// <summary>単元マスタの1行とCSV物理開始行を保持します。</summary>
        private sealed class CsvRow
        {
            public int LineNumber { get; private set; }
            public List<string> Fields { get; private set; }

            /// <summary>CSVフィールドをコピーして行データを作成します。</summary>
            public CsvRow(int lineNumber, IList<string> fields)
            {
                LineNumber = lineNumber;
                Fields = new List<string>(fields);
            }
        }

        /// <summary>CSVセルの引用状態を表します。</summary>
        private enum CsvFieldState
        {
            Start,
            Unquoted,
            Quoted,
            AfterQuote
        }

        /// <summary>CSV構文エラーの位置と単元IDを保持します。</summary>
        private sealed class CsvParseException : Exception
        {
            public int LineNumber { get; private set; }
            public int ColumnIndex { get; private set; }
            public string UnitId { get; private set; }

            /// <summary>CSV構文エラーの位置情報を初期化します。</summary>
            public CsvParseException(string message, int lineNumber, int columnIndex, string unitId)
                : base(message)
            {
                LineNumber = lineNumber;
                ColumnIndex = columnIndex;
                UnitId = unitId;
            }
        }
    }

    /// <summary>単元マスタCSVの検証エラーを示します。</summary>
    public sealed class UnitCsvValidationError
    {
        /// <summary>問題が発生したCSV物理行を返します。</summary>
        public int LineNumber { get; private set; }
        /// <summary>問題が発生した列名を返します。</summary>
        public string ColumnName { get; private set; }
        /// <summary>取得できた場合は対象単元IDを返します。</summary>
        public string UnitId { get; private set; }
        /// <summary>利用者向けの検証理由を返します。</summary>
        public string Message { get; private set; }

        /// <summary>検証エラーの位置と説明を初期化します。</summary>
        public UnitCsvValidationError(int lineNumber, string columnName, string unitId, string message)
        {
            LineNumber = lineNumber;
            ColumnName = columnName;
            UnitId = unitId;
            Message = message;
        }

        /// <summary>行・列・単元IDを含むエラー説明を返します。</summary>
        public override string ToString()
        {
            StringBuilder description = new StringBuilder();
            description.Append("行 ").Append(LineNumber.ToString(CultureInfo.InvariantCulture));
            if (!string.IsNullOrEmpty(ColumnName))
            {
                description.Append("、列 '").Append(ColumnName).Append("'");
            }

            if (!string.IsNullOrEmpty(UnitId))
            {
                description.Append("、単元ID '").Append(UnitId).Append("'");
            }

            return description.Append(": ").Append(Message).ToString();
        }
    }

    /// <summary>単元マスタCSVの検証結果を保持します。</summary>
    public sealed class UnitCsvValidationResult
    {
        /// <summary>検証に通った単元定義を返します。</summary>
        public IReadOnlyList<UnitDefinition> Units { get; private set; }
        /// <summary>発生した検証エラーを返します。</summary>
        public IReadOnlyList<UnitCsvValidationError> Errors { get; private set; }
        /// <summary>エラーがない場合に真を返します。</summary>
        public bool IsValid { get { return Errors.Count == 0; } }

        /// <summary>単元とエラーのスナップショットを保持します。</summary>
        internal UnitCsvValidationResult(
            IList<UnitDefinition> units,
            IList<UnitCsvValidationError> errors)
        {
            Units = new List<UnitDefinition>(units).AsReadOnly();
            Errors = new List<UnitCsvValidationError>(errors).AsReadOnly();
        }
    }
}
