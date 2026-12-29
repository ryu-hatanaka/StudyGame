using System.Collections.Generic;
using StudyRPG.Application;
using UnityEngine;

namespace StudyRPG.Presentation
{
    /// <summary>ホームの上に開く、獲得済みと未獲得のバッジの一覧です。</summary>
    internal sealed class HomeBadgeOverlay
    {
        private readonly GameObject _overlay;
        private readonly Transform _list;
        private readonly UiBadgeRow _rowTemplate;
        private readonly UiBadgeIcons _icons;
        private readonly IReadOnlyList<BadgeStatus> _badges;
        private bool _hasRows;

        /// <summary>獲得数をホームのボタンへ表示し、一覧の開閉を結び付けます。</summary>
        public HomeBadgeOverlay(ScreenUiBuilder ui)
        {
            _badges = new BadgeService().GetStatuses(
                GameFlowRuntime.SaveData,
                GameFlowRuntime.Catalog.Questions,
                GameFlowRuntime.Catalog.Units);
            int earnedCount = 0;
            for (int index = 0; index < _badges.Count; index++)
            {
                if (_badges[index].IsEarned)
                {
                    earnedCount++;
                }
            }

            _overlay = ui.Get<RectTransform>("BadgeOverlay").gameObject;
            _icons = ui.Get<UiBadgeIcons>("BadgeOverlay");
            _list = ui.CreateVerticalList("BadgeList");
            _rowTemplate = ui.Get<UiBadgeRow>("BadgeRowTemplate");
            ui.AddButton("HomeBadgeButton", "バッジ", Open);
            ui.AddLabel("HomeBadgeCount", earnedCount + " / " + _badges.Count);
            ui.AddLabel("BadgeOverlayTitle", "バッジ");
            ui.AddLabel(
                "BadgeOverlaySummary",
                _badges.Count + "個のうち " + earnedCount + "個を獲得");
            ui.AddButton("BadgeCloseButton", "閉じる", delegate { _overlay.SetActive(false); });
            _overlay.SetActive(false);
        }

        /// <summary>一覧を開きます。行は初めて開いたときに作ります。</summary>
        private void Open()
        {
            _overlay.SetActive(true);
            if (_hasRows)
            {
                return;
            }

            _hasRows = true;
            for (int index = 0; index < _badges.Count; index++)
            {
                UiBadgeRow row = Object.Instantiate(_rowTemplate, _list, false);
                row.gameObject.SetActive(true);
                row.Show(_badges[index], _icons.GetIcon(_badges[index]));
            }
        }
    }
}
