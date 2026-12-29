using System;

namespace StudyRPG.Domain
{
    /// <summary>問題文、選択肢、正解、解説など1問分のデータを保持します。</summary>
    [Serializable]
    public sealed class QuestionData
    {
        public string id;
        public string subjectId;
        public string unitId;
        public string questionText;
        public string[] choices;
        public int correctIndex;
        public string explanation;
        public int difficulty;
        public QuestionFormat format;

        /// <summary>「2つ選ぶ」問題の、もう1つの正解です。ほかの形式では使いません。</summary>
        public int correctIndex2;

        /// <summary>「○×の組み合わせ」問題の記述です。ほかの形式では空かnullです。</summary>
        public string[] statements;

        /// <summary>回答を確定するために選ぶ数を取得します。</summary>
        public int RequiredChoiceCount
        {
            get { return format == QuestionFormat.PickTwo ? 2 : 1; }
        }

        /// <summary>正解の選択肢を返します。</summary>
        public ChoiceSet GetCorrectChoices()
        {
            return format == QuestionFormat.PickTwo
                ? ChoiceSet.Of(correctIndex, correctIndex2)
                : ChoiceSet.Of(correctIndex);
        }

        /// <summary>必要な数だけ、範囲内の選択肢を選んでいるかを返します。</summary>
        public bool CanAnswer(ChoiceSet selectedChoices)
        {
            return selectedChoices.Count == RequiredChoiceCount &&
                selectedChoices.IsWithin(choices.Length);
        }
    }
}
