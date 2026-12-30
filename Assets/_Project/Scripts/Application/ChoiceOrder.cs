namespace StudyRPG.Application
{
    /// <summary>1回の出題での選択肢の並びです。画面の位置と、問題データの選択肢番号の変換をまとめて扱います。</summary>
    public sealed class ChoiceOrder
    {
        private static readonly IBattleRandomSource DefaultRandomSource = new SystemBattleRandomSource();

        // 画面の位置を添字にした、問題データの選択肢番号。
        private readonly int[] _choiceIndexes;

        /// <summary>位置ごとの選択肢番号から作成します。</summary>
        private ChoiceOrder(int[] choiceIndexes)
        {
            _choiceIndexes = choiceIndexes;
        }

        /// <summary>選択肢の数を取得します。</summary>
        public int Count
        {
            get { return _choiceIndexes.Length; }
        }

        /// <summary>すべての並びが同じ確率になるように混ぜます。</summary>
        /// <param name="randomSource">テストで並びを固定するための乱数です。省略すると標準の乱数を使います。</param>
        public static ChoiceOrder CreateShuffled(
            int choiceCount,
            IBattleRandomSource randomSource = null)
        {
            int[] choiceIndexes = new int[choiceCount];
            for (int index = 0; index < choiceIndexes.Length; index++)
            {
                choiceIndexes[index] = index;
            }

            for (int index = choiceIndexes.Length - 1; index > 0; index--)
            {
                int swapIndex =
                    QuestionSelection.GetRandom(randomSource ?? DefaultRandomSource, index + 1);
                int choiceIndex = choiceIndexes[index];
                choiceIndexes[index] = choiceIndexes[swapIndex];
                choiceIndexes[swapIndex] = choiceIndex;
            }

            return new ChoiceOrder(choiceIndexes);
        }

        /// <summary>画面の位置に出す、問題データの選択肢番号を返します。</summary>
        public int GetChoiceIndex(int position)
        {
            return _choiceIndexes[position];
        }
    }
}
