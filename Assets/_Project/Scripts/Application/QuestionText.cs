using System.Collections.Generic;
using StudyRPG.Domain;

namespace StudyRPG.Application
{
    /// <summary>問題の形式に合わせて、記述、選択肢、正解を画面に出す文にします。</summary>
    public static class QuestionText
    {
        /// <summary>記述の番号を「A」「B」の形で返します。</summary>
        public static string GetStatementLabel(int statementIndex)
        {
            return ((char)('A' + statementIndex)).ToString();
        }

        /// <summary>「○×の組み合わせ」問題で、指定した記述の正しい○×を返します。</summary>
        public static char GetCorrectMark(QuestionData question, int statementIndex)
        {
            return question.choices[question.correctIndex][statementIndex];
        }

        /// <summary>選択肢を1行の文で返します。「○×の組み合わせ」なら「A○ B×」の形にします。</summary>
        public static string GetChoiceText(QuestionData question, int choiceIndex)
        {
            string choice = question.choices[choiceIndex];
            if (question.format != QuestionFormat.TrueFalse)
            {
                return choice;
            }

            string[] marks = new string[choice.Length];
            for (int index = 0; index < marks.Length; index++)
            {
                marks[index] = GetStatementLabel(index) + choice[index];
            }

            return string.Join(" ", marks);
        }

        /// <summary>正解の選択肢を返します。正解が2つなら2行になります。</summary>
        /// <param name="order">画面に出ている並びです。指定すると、画面と同じ番号を付けて画面の順に並べます。</param>
        public static string GetCorrectAnswer(QuestionData question, ChoiceOrder order = null)
        {
            ChoiceSet correctChoices = question.GetCorrectChoices();
            List<string> lines = new List<string>();
            for (int position = 0; position < question.choices.Length; position++)
            {
                int choiceIndex = order == null ? position : order.GetChoiceIndex(position);
                if (correctChoices.Contains(choiceIndex))
                {
                    string number = order == null ? "" : (position + 1) + ". ";
                    lines.Add("正解: " + number + GetChoiceText(question, choiceIndex));
                }
            }

            return string.Join("\n", lines);
        }

        /// <summary>振り返りに載せる、問題文、記述と正しい○×、正解、解説を返します。並びは出題のたびに変わるため、番号は付けません。</summary>
        public static string GetReview(QuestionData question)
        {
            List<string> lines = new List<string> { "・" + question.questionText };
            if (question.format == QuestionFormat.TrueFalse)
            {
                for (int index = 0; index < question.statements.Length; index++)
                {
                    lines.Add(
                        GetStatementLabel(index) + GetCorrectMark(question, index) + " " +
                        question.statements[index]);
                }
            }

            lines.Add(GetCorrectAnswer(question));
            lines.Add("解説: " + question.explanation);
            return string.Join("\n", lines);
        }
    }
}
