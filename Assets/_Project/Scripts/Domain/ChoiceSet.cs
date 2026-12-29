using System;

namespace StudyRPG.Domain
{
    /// <summary>選んだ選択肢の番号を、選んだ順番に関係なく保持します。</summary>
    public readonly struct ChoiceSet : IEquatable<ChoiceSet>
    {
        private const int MAXIMUM_INDEX = 30;

        private readonly int _bits;

        /// <summary>番号ごとのビットから作成します。</summary>
        private ChoiceSet(int bits)
        {
            _bits = bits;
        }

        /// <summary>選んだ数を取得します。</summary>
        public int Count
        {
            get
            {
                int count = 0;
                for (int bits = _bits; bits != 0; bits &= bits - 1)
                {
                    count++;
                }

                return count;
            }
        }

        /// <summary>最も小さい番号を取得します。何も選んでいなければ-1です。</summary>
        public int First
        {
            get
            {
                for (int index = 0; index <= MAXIMUM_INDEX; index++)
                {
                    if (Contains(index))
                    {
                        return index;
                    }
                }

                return -1;
            }
        }

        /// <summary>指定した番号だけを選んだ状態を作成します。扱えない番号は含めません。</summary>
        public static ChoiceSet Of(params int[] choiceIndexes)
        {
            int bits = 0;
            foreach (int choiceIndex in choiceIndexes)
            {
                bits |= GetBit(choiceIndex);
            }

            return new ChoiceSet(bits);
        }

        /// <summary>指定した番号を選んでいるかを返します。</summary>
        public bool Contains(int choiceIndex)
        {
            return (_bits & GetBit(choiceIndex)) != 0;
        }

        /// <summary>指定した番号の選択と取り消しを切り替えた、新しい状態を返します。</summary>
        public ChoiceSet Toggle(int choiceIndex)
        {
            return new ChoiceSet(_bits ^ GetBit(choiceIndex));
        }

        /// <summary>すべての番号が、指定した選択肢の数に収まるかを返します。</summary>
        public bool IsWithin(int choiceCount)
        {
            return _bits >> choiceCount == 0;
        }

        /// <summary>同じ番号の組み合わせかを返します。</summary>
        public bool Equals(ChoiceSet other)
        {
            return _bits == other._bits;
        }

        /// <summary>同じ番号の組み合わせかを返します。</summary>
        public override bool Equals(object obj)
        {
            return obj is ChoiceSet && Equals((ChoiceSet)obj);
        }

        /// <summary>組み合わせに対応するハッシュ値を返します。</summary>
        public override int GetHashCode()
        {
            return _bits;
        }

        /// <summary>番号に対応するビットを返します。扱えない番号なら0です。</summary>
        private static int GetBit(int choiceIndex)
        {
            return choiceIndex < 0 || choiceIndex > MAXIMUM_INDEX ? 0 : 1 << choiceIndex;
        }
    }
}
