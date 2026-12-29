namespace StudyRPG.Domain
{
    /// <summary>問題の答え方を表します。値は問題Catalogへ保存されるため、順番を変えません。</summary>
    public enum QuestionFormat
    {
        /// <summary>5つの選択肢から1つ選びます。</summary>
        Single = 0,

        /// <summary>5つの選択肢から、正しいものを2つ選びます。</summary>
        PickTwo = 1,

        /// <summary>複数の記述の正誤について、正しい○×の組み合わせを1つ選びます。</summary>
        TrueFalse = 2
    }
}
