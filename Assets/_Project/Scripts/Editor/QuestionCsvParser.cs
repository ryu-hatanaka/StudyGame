using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using StudyRPG.Domain;

namespace StudyRPG.Editor
{
    public sealed class QuestionCsvValidationError
    {
        public int LineNumber { get; private set; }
        public string ColumnName { get; private set; }
        public string QuestionId { get; private set; }
        public string Message { get; private set; }

        public QuestionCsvValidationError(int lineNumber, string columnName, string questionId, string message)
        {
            LineNumber = lineNumber;
            ColumnName = columnName;
            QuestionId = questionId;
            Message = message;
        }

        public override string ToString()
        {
            StringBuilder description = new StringBuilder();
            description.Append("行 ").Append(LineNumber.ToString(CultureInfo.InvariantCulture));
            if (!string.IsNullOrEmpty(ColumnName))
            {
                description.Append("、列 '").Append(ColumnName).Append("'");
            }

            if (!string.IsNullOrEmpty(QuestionId))
            {
                description.Append("、問題ID '").Append(QuestionId).Append("'");
            }

            return description.Append(": ").Append(Message).ToString();
        }
    }

    public sealed class QuestionCsvValidationResult
    {
        public IReadOnlyList<QuestionData> Questions { get; private set; }
        public IReadOnlyList<QuestionCsvValidationError> Errors { get; private set; }
        public bool IsValid { get { return Errors.Count == 0; } }

        internal QuestionCsvValidationResult(
            IList<QuestionData> questions,
            IList<QuestionCsvValidationError> errors)
        {
            Questions = new List<QuestionData>(questions).AsReadOnly();
            Errors = new List<QuestionCsvValidationError>(errors).AsReadOnly();
        }
    }

    public static partial class QuestionCsvParser
    {
        public static QuestionCsvValidationResult Validate(string csvContent)
        {
            List<QuestionData> questions = new List<QuestionData>();
            List<QuestionCsvValidationError> errors = new List<QuestionCsvValidationError>();
            List<CsvRecord> records;

            if (csvContent == null)
            {
                errors.Add(new QuestionCsvValidationError(1, "header", null, "CSVの内容がありません。"));
                return new QuestionCsvValidationResult(questions, errors);
            }

            if (csvContent.Length > 0 && csvContent[0] == '\uFEFF')
            {
                csvContent = csvContent.Substring(1);
            }

            try
            {
                records = ParseRecords(csvContent);
            }
            catch (CsvParseException exception)
            {
                string[] columns = QuestionCsvSchema.GetColumnsWithFormat();
                string columnName = exception.ColumnIndex >= 0 && exception.ColumnIndex < columns.Length
                    ? columns[exception.ColumnIndex]
                    : "column " + (exception.ColumnIndex + 1).ToString(CultureInfo.InvariantCulture);
                errors.Add(new QuestionCsvValidationError(
                    exception.LineNumber,
                    columnName,
                    exception.QuestionId,
                    exception.Message));
                return new QuestionCsvValidationResult(questions, errors);
            }

            // 12列だけの従来のCSVも読めるよう、列がそれより多いときだけ出題形式の列を求める。
            int requiredColumnCount = QuestionCsvSchema.GetColumns().Length;
            bool hasFormatColumns =
                records.Count > 0 && records[0].Fields.Count > requiredColumnCount;
            string[] expectedColumns = hasFormatColumns
                ? QuestionCsvSchema.GetColumnsWithFormat()
                : QuestionCsvSchema.GetColumns();
            int firstChoiceColumn = Array.IndexOf(expectedColumns, "choice1");
            int correctIndexColumn = Array.IndexOf(expectedColumns, "correctIndex");
            int explanationColumn = Array.IndexOf(expectedColumns, "explanation");
            int difficultyColumn = Array.IndexOf(expectedColumns, "difficulty");
            if (records.Count == 0)
            {
                errors.Add(new QuestionCsvValidationError(1, "header", null, "CSVヘッダーがありません。"));
                return new QuestionCsvValidationResult(questions, errors);
            }

            CsvRecord header = records[0];
            bool validHeader = header.Fields.Count == expectedColumns.Length;
            if (!validHeader)
            {
                errors.Add(new QuestionCsvValidationError(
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
                    errors.Add(new QuestionCsvValidationError(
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
                errors.Add(new QuestionCsvValidationError(
                    header.LineNumber,
                    expectedColumns[i],
                    null,
                    "必須ヘッダーがありません。"));
            }

            if (!validHeader)
            {
                return new QuestionCsvValidationResult(questions, errors);
            }

            if (records.Count == 1)
            {
                errors.Add(new QuestionCsvValidationError(2, "id", null, "問題データがありません。"));
                return new QuestionCsvValidationResult(questions, errors);
            }

            HashSet<string> questionIds = new HashSet<string>(StringComparer.Ordinal);
            Dictionary<string, string> unitSubjects = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int recordIndex = 1; recordIndex < records.Count; recordIndex++)
            {
                CsvRecord record = records[recordIndex];
                string questionId = record.Fields.Count > 0 ? record.Fields[0] : null;
                int errorCountBeforeRecord = errors.Count;

                if (record.Fields.Count != expectedColumns.Length)
                {
                    errors.Add(new QuestionCsvValidationError(
                        record.LineNumber,
                        "columns",
                        questionId,
                        "列数が不正です。期待値は " + expectedColumns.Length.ToString(CultureInfo.InvariantCulture)
                        + " 列ですが、実際は " + record.Fields.Count.ToString(CultureInfo.InvariantCulture) + " 列です。"));
                }

                string[] values = new string[expectedColumns.Length];
                for (int columnIndex = 0; columnIndex < expectedColumns.Length; columnIndex++)
                {
                    values[columnIndex] = columnIndex < record.Fields.Count
                        ? record.Fields[columnIndex]
                        : string.Empty;
                    if (columnIndex < requiredColumnCount &&
                        string.IsNullOrWhiteSpace(values[columnIndex]))
                    {
                        errors.Add(new QuestionCsvValidationError(
                            record.LineNumber,
                            expectedColumns[columnIndex],
                            questionId,
                            "必須値が空です。"));
                    }
                }

                if (!string.IsNullOrWhiteSpace(questionId) && !questionIds.Add(questionId))
                {
                    errors.Add(new QuestionCsvValidationError(
                        record.LineNumber,
                        "id",
                        questionId,
                        "問題IDが重複しています。"));
                }

                bool subjectIsDefined = !string.IsNullOrWhiteSpace(values[1])
                    && SubjectDefinition.TryGetById(values[1], out _);
                if (!string.IsNullOrWhiteSpace(values[1]) && !subjectIsDefined)
                {
                    errors.Add(new QuestionCsvValidationError(
                        record.LineNumber,
                        "subjectId",
                        questionId,
                        "未定義の科目コードです。"));
                }

                if (subjectIsDefined && !string.IsNullOrWhiteSpace(values[2]))
                {
                    string assignedSubjectId;
                    if (unitSubjects.TryGetValue(values[2], out assignedSubjectId))
                    {
                        // 同じ単元IDの問題行は許可し、科目の割当が異なる場合だけ不整合にする。
                        if (!string.Equals(assignedSubjectId, values[1], StringComparison.Ordinal))
                        {
                            errors.Add(new QuestionCsvValidationError(
                                record.LineNumber,
                                "unitId",
                                questionId,
                                "同じ単元IDを複数の科目に割り当てることはできません。"));
                        }
                    }
                    else
                    {
                        unitSubjects.Add(values[2], values[1]);
                    }
                }

                int correctIndex = 0;
                if (!string.IsNullOrWhiteSpace(values[correctIndexColumn])
                    && (!int.TryParse(values[correctIndexColumn], NumberStyles.None, CultureInfo.InvariantCulture, out correctIndex)
                        || correctIndex < QuestionCsvSchema.MINIMUM_CORRECT_INDEX
                        || correctIndex > QuestionCsvSchema.MAXIMUM_CORRECT_INDEX))
                {
                    errors.Add(new QuestionCsvValidationError(
                        record.LineNumber,
                        "correctIndex",
                        questionId,
                        "正解番号は " + QuestionCsvSchema.MINIMUM_CORRECT_INDEX.ToString(CultureInfo.InvariantCulture)
                        + "～" + QuestionCsvSchema.MAXIMUM_CORRECT_INDEX.ToString(CultureInfo.InvariantCulture)
                        + " の整数で指定してください。"));
                }

                int difficulty = 0;
                if (!string.IsNullOrWhiteSpace(values[difficultyColumn])
                    && (!int.TryParse(values[difficultyColumn], NumberStyles.None, CultureInfo.InvariantCulture, out difficulty)
                        || difficulty < QuestionCsvSchema.MINIMUM_DIFFICULTY
                        || difficulty > QuestionCsvSchema.MAXIMUM_DIFFICULTY))
                {
                    errors.Add(new QuestionCsvValidationError(
                        record.LineNumber,
                        "difficulty",
                        questionId,
                        "難易度は " + QuestionCsvSchema.MINIMUM_DIFFICULTY.ToString(CultureInfo.InvariantCulture)
                        + "～" + QuestionCsvSchema.MAXIMUM_DIFFICULTY.ToString(CultureInfo.InvariantCulture)
                        + " の整数で指定してください。"));
                }

                string[] choices = new string[QuestionCsvSchema.CHOICE_COUNT];
                Array.Copy(values, firstChoiceColumn, choices, 0, choices.Length);
                QuestionFormat format = QuestionFormat.Single;
                int correctIndex2 = 0;
                string[] statements = new string[0];
                if (hasFormatColumns)
                {
                    FormatReader formatReader = new FormatReader(
                        values, requiredColumnCount, record.LineNumber, questionId, errors);
                    format = formatReader.Read(
                        choices, correctIndex, out correctIndex2, out statements);
                }

                if (errors.Count == errorCountBeforeRecord)
                {
                    questions.Add(new QuestionData
                    {
                        id = values[0],
                        subjectId = values[1],
                        unitId = values[2],
                        questionText = values[3],
                        choices = choices,
                        correctIndex = correctIndex,
                        explanation = values[explanationColumn],
                        difficulty = difficulty,
                        format = format,
                        correctIndex2 = correctIndex2,
                        statements = statements
                    });
                }
            }

            return new QuestionCsvValidationResult(questions, errors);
        }

        private static List<CsvRecord> ParseRecords(string text)
        {
            List<CsvRecord> records = new List<CsvRecord>();
            List<string> fields = new List<string>();
            StringBuilder field = new StringBuilder();
            int lineNumber = 1;
            int recordLineNumber = 1;
            int fieldIndex = 0;
            // 引用セル内では区切り文字を値として扱い、AfterQuoteでは次の区切り/改行だけを認める。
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
                            // CRLFは値に両文字を保持しつつ、物理行数は1行分だけ進める。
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
                    records.Add(new CsvRecord(recordLineNumber, fields));
                    fields = new List<string>();
                    field.Clear();
                    state = CsvFieldState.Start;
                    fieldIndex = 0;
                    if (character == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
                    {
                        index++;
                    }

                    // 引用セル内で追跡した物理行数から、次レコードの開始行を設定する。
                    lineNumber++;
                    recordLineNumber = lineNumber;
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
                        throw CreateParseException(
                            "引用符はセルの先頭に置いてください。",
                            lineNumber,
                            fieldIndex,
                            fields,
                            field);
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
                records.Add(new CsvRecord(recordLineNumber, fields));
            }

            return records;
        }

        private static CsvParseException CreateParseException(
            string message,
            int lineNumber,
            int fieldIndex,
            IList<string> fields,
            StringBuilder field,
            char? unexpectedCharacter = null)
        {
            string questionId = fields.Count > 0
                ? fields[0]
                : fieldIndex == 0 ? field.ToString() : null;
            if (unexpectedCharacter.HasValue)
            {
                message += " 不正な文字 '" + unexpectedCharacter.Value + "'。";
            }

            return new CsvParseException(message, lineNumber, fieldIndex, questionId);
        }

        private sealed class CsvRecord
        {
            public int LineNumber { get; private set; }
            public List<string> Fields { get; private set; }

            public CsvRecord(int lineNumber, IList<string> fields)
            {
                LineNumber = lineNumber;
                Fields = new List<string>(fields);
            }
        }

        private enum CsvFieldState
        {
            // 引用符で始まるセルと通常セルを分け、閉じ引用符直後の不正文字も検出する。
            Start,
            Unquoted,
            Quoted,
            AfterQuote
        }

        private sealed class CsvParseException : Exception
        {
            public int LineNumber { get; private set; }
            public int ColumnIndex { get; private set; }
            public string QuestionId { get; private set; }

            public CsvParseException(string message, int lineNumber, int columnIndex, string questionId)
                : base(message)
            {
                LineNumber = lineNumber;
                ColumnIndex = columnIndex;
                QuestionId = questionId;
            }
        }
    }
}
