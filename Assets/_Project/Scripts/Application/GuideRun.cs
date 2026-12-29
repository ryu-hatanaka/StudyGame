using System;
using System.Collections.Generic;

namespace StudyRPG.Application
{
    /// <summary>1回分の案内で、今どの1枚を見せているかを管理します。</summary>
    public sealed class GuideRun
    {
        private readonly IReadOnlyList<GuidePage> _pages;

        public int PageIndex { get; private set; }
        public bool IsFinished { get; private set; }

        /// <summary>1枚以上の案内を、最初の1枚から始めます。</summary>
        public GuideRun(IReadOnlyList<GuidePage> pages)
        {
            if (pages == null)
            {
                throw new ArgumentNullException(nameof(pages));
            }

            if (pages.Count == 0)
            {
                throw new ArgumentException("案内は1枚以上必要です。", nameof(pages));
            }

            _pages = pages;
        }

        public int PageCount
        {
            get { return _pages.Count; }
        }

        public GuidePage CurrentPage
        {
            get { return _pages[PageIndex]; }
        }

        public bool IsLastPage
        {
            get { return PageIndex == _pages.Count - 1; }
        }

        /// <summary>次の1枚へ進みます。最後の1枚なら案内を終えます。</summary>
        public void MoveNext()
        {
            if (IsLastPage)
            {
                IsFinished = true;
            }
            else
            {
                PageIndex++;
            }
        }

        /// <summary>前の1枚へ戻ります。最初の1枚なら案内を終えます。</summary>
        public void MoveBack()
        {
            if (PageIndex == 0)
            {
                IsFinished = true;
            }
            else
            {
                PageIndex--;
            }
        }

        /// <summary>残りを飛ばして案内を終えます。</summary>
        public void Skip()
        {
            IsFinished = true;
        }
    }
}
