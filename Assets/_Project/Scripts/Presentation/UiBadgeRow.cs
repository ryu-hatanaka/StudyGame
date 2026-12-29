using System;
using System.Globalization;
using StudyRPG.Application;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StudyRPG.Presentation
{
    /// <summary>バッジ一覧の1行に、絵柄、条件、進み具合または獲得日を表示します。</summary>
    public sealed class UiBadgeRow : MonoBehaviour
    {
        private static readonly Color LockedIconColor = new Color(0.35f, 0.35f, 0.4f, 0.35f);

        [SerializeField] private Image _face;
        [SerializeField] private Image _medal;
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _nameLabel;
        [SerializeField] private TextMeshProUGUI _conditionLabel;
        [SerializeField] private TextMeshProUGUI _valueLabel;
        [SerializeField] private UiGauge _gauge;

        /// <summary>Prefab生成時に、行の部品を登録します。</summary>
        public void Configure(
            Image face,
            Image medal,
            Image icon,
            TextMeshProUGUI nameLabel,
            TextMeshProUGUI conditionLabel,
            TextMeshProUGUI valueLabel,
            UiGauge gauge)
        {
            _face = face;
            _medal = medal;
            _icon = icon;
            _nameLabel = nameLabel;
            _conditionLabel = conditionLabel;
            _valueLabel = valueLabel;
            _gauge = gauge;
        }

        /// <summary>獲得済みなら色付きの絵柄と獲得日を、未獲得なら灰色の絵柄と進み具合を表示します。</summary>
        public void Show(BadgeStatus badge, Sprite icon)
        {
            _icon.sprite = icon;
            _icon.color = badge.IsEarned ? Color.white : LockedIconColor;
            _medal.color = badge.IsEarned ? UiPalette.BadgeGold : UiPalette.DimmedEdge;
            _face.color = badge.IsEarned ? UiPalette.CardWhite : UiPalette.DimmedFace;
            _nameLabel.text = badge.Name;
            _nameLabel.color = badge.IsEarned ? UiPalette.TitlePink : UiPalette.MutedInk;
            _conditionLabel.text = badge.Condition;
            _valueLabel.text = badge.IsEarned
                ? "獲得 " + GetLocalDate(badge.EarnedAtUtc)
                : badge.CurrentValue + " / " + badge.TargetValue;
            _gauge.gameObject.SetActive(!badge.IsEarned);
            _gauge.SetValue(badge.CurrentValue, badge.TargetValue);
        }

        /// <summary>保存されたUTC時刻を端末の日付にします。読めない値なら空にします。</summary>
        private static string GetLocalDate(string utcText)
        {
            DateTime utcTime;
            return DateTime.TryParse(
                utcText,
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out utcTime)
                    ? utcTime.ToLocalTime().ToString("yyyy/MM/dd", CultureInfo.InvariantCulture)
                    : "";
        }
    }
}
