using System;
using System.Collections.Generic;
using System.Globalization;
using StudyRPG.Domain;

namespace StudyRPG.Editor
{
    public static partial class QuestionCsvParser
    {
        /// <summary>1行分の出題形式の列を読み、形式ごとの決まりに合わない値を報告します。</summary>
        private sealed class FormatReader
        {
            private const int SECOND_CORRECT_OFFSET = 1;
            private const int FIRST_STATEMENT_OFFSET = 2;

            private readonly string[] _values;
            private readonly int _firstColumn;
            private readonly int _lineNumber;
            private readonly string _questionId;
            private readonly List<QuestionCsvValidationError> _errors;
            private readonly string[] _columns = QuestionCsvSchema.GetColumnsWithFormat();

            /// <summary>読む行、出題形式の最初の列、エラーの追加先を指定します。</summary>
            public FormatReader(
                string[] values,
                int firstColumn,
                int lineNumber,
                string questionId,
                List<QuestionCsvValidationError> errors)
            {
                _values = values;
                _firstColumn = firstColumn;
                _lineNumber = lineNumber;
                _questionId = questionId;
                _errors = errors;
            }

            /// <summary>形式を返し、もう1つの正解と記述を読み取ります。</summary>
            public QuestionFormat Read(
                string[] choices,
                int correctIndex,
                out int correctIndex2,
                out string[] statements)
            {
                correctIndex2 = 0;
                statements = new string[0];
                switch (_values[_firstColumn])
                {
                    case QuestionCsvSchema.SINGLE_FORMAT:
                        RequireEmpty(SECOND_CORRECT_OFFSET);
                        RequireNoStatements();
                        return QuestionFormat.Single;
                    case QuestionCsvSchema.PICK_TWO_FORMAT:
                        correctIndex2 = ReadSecondCorrectIndex(correctIndex);
                        RequireNoStatements();
                        return QuestionFormat.PickTwo;
                    case QuestionCsvSchema.TRUE_FALSE_FORMAT:
                        RequireEmpty(SECOND_CORRECT_OFFSET);
                        statements = ReadStatements();
                        ValidateMarks(choices, statements.Length);
                        return QuestionFormat.TrueFalse;
                    default:
                        AddError(
                            _firstColumn,
                            "出題形式は " + QuestionCsvSchema.SINGLE_FORMAT + "、" +
                            QuestionCsvSchema.PICK_TWO_FORMAT + "、" +
                            QuestionCsvSchema.TRUE_FALSE_FORMAT + " のどれかで指定してください。");
                        return QuestionFormat.Single;
                }
            }

            /// <summary>「2つ選ぶ」問題の、1つ目より大きい2つ目の正解番号を読みます。</summary>
            private int ReadSecondCorrectIndex(int correctIndex)
            {
                int value;
                int column = _firstColumn + SECOND_CORRECT_OFFSET;
                if (!int.TryParse(
                        _values[column], NumberStyles.None, CultureInfo.InvariantCulture, out value) ||
                    value > QuestionCsvSchema.MAXIMUM_CORRECT_INDEX ||
                    value <= correctIndex)
                {
                    AddError(
                        column,
                        "2つ目の正解番号は、correctIndex より大きい " +
                        QuestionCsvSchema.MAXIMUM_CORRECT_INDEX.ToString(CultureInfo.InvariantCulture) +
                        " 以下の整数で指定してください。");
                    return 0;
                }

                return value;
            }

            /// <summary>3つまたは4つの記述を読みます。最後の記述だけは空欄にできます。</summary>
            private string[] ReadStatements()
            {
                List<string> statements = new List<string>();
                for (int index = 0; index < QuestionCsvSchema.MAXIMUM_STATEMENT_COUNT; index++)
                {
                    int column = _firstColumn + FIRST_STATEMENT_OFFSET + index;
                    if (!string.IsNullOrWhiteSpace(_values[column]))
                    {
                        statements.Add(_values[column]);
                    }
                    else if (index < QuestionCsvSchema.MINIMUM_STATEMENT_COUNT)
                    {
                        AddError(column, "記述が空です。");
                    }
                }

                return statements.ToArray();
            }

            /// <summary>選択肢が、記述と同じ数の○×だけで、互いに違うことを確認します。</summary>
            private void ValidateMarks(string[] choices, int statementCount)
            {
                HashSet<string> usedChoices = new HashSet<string>(StringComparer.Ordinal);
                int firstChoiceColumn = Array.IndexOf(_columns, "choice1");
                for (int index = 0; index < choices.Length; index++)
                {
                    string marks = choices[index].Trim(
                        QuestionCsvSchema.TRUE_MARK, QuestionCsvSchema.FALSE_MARK);
                    if (choices[index].Length != statementCount || marks.Length > 0)
                    {
                        AddError(
                            firstChoiceColumn + index,
                            "選択肢は、記述と同じ数の○(U+25CB)と×(U+00D7)だけで指定してください。");
                    }
                    else if (!usedChoices.Add(choices[index]))
                    {
                        AddError(firstChoiceColumn + index, "同じ○×の選択肢が重複しています。");
                    }
                }
            }

            /// <summary>すべての記述の列が空であることを確認します。</summary>
            private void RequireNoStatements()
            {
                for (int index = 0; index < QuestionCsvSchema.MAXIMUM_STATEMENT_COUNT; index++)
                {
                    RequireEmpty(FIRST_STATEMENT_OFFSET + index);
                }
            }

            /// <summary>この形式で使わない列が空であることを確認します。</summary>
            private void RequireEmpty(int offset)
            {
                if (!string.IsNullOrWhiteSpace(_values[_firstColumn + offset]))
                {
                    AddError(_firstColumn + offset, "この出題形式では空欄にしてください。");
                }
            }

            /// <summary>行番号、列名、問題IDを付けてエラーを追加します。</summary>
            private void AddError(int column, string message)
            {
                _errors.Add(new QuestionCsvValidationError(
                    _lineNumber, _columns[column], _questionId, message));
            }
        }
    }
}
