using System;
using StudyRPG.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StudyRPG.Presentation
{
    /// <summary>科目・単元一覧の1行を表示し、選択状態と達成度を反映します。</summary>
    public sealed class UiListRow : MonoBehaviour
    {
        private const string SELECTED_MARK = "✓";

        [SerializeField] private Button _button;
        [SerializeField] private TextMeshProUGUI _titleLabel;
        [SerializeField] private TextMeshProUGUI _detailLabel;
        [SerializeField] private Image _edge;
        [SerializeField] private Image _face;
        [SerializeField] private Image _icon;
        [SerializeField] private UiGauge _gauge;
        [SerializeField] private Image _selectionMark;
        [SerializeField] private TextMeshProUGUI _selectionMarkLabel;
        [SerializeField] private GameObject _badge;

        /// <summary>Prefab生成時に、全行で共通の部品を登録します。</summary>
        public void ConfigureBase(
            Button button,
            TextMeshProUGUI titleLabel,
            TextMeshProUGUI detailLabel,
            Image edge,
            Image face)
        {
            _button = button;
            _titleLabel = titleLabel;
            _detailLabel = detailLabel;
            _edge = edge;
            _face = face;
        }

        /// <summary>Prefab生成時に、科目行のアイコンと習熟度ゲージを登録します。</summary>
        public void ConfigureSubject(Image icon, UiGauge gauge)
        {
            _icon = icon;
            _gauge = gauge;
        }

        /// <summary>Prefab生成時に、単元行の選択印とクリア済みバッジを登録します。</summary>
        public void ConfigureUnit(
            Image selectionMark,
            TextMeshProUGUI selectionMarkLabel,
            GameObject badge)
        {
            _selectionMark = selectionMark;
            _selectionMarkLabel = selectionMarkLabel;
            _badge = badge;
        }

        /// <summary>行の見出し、補足、フォント、押したときの処理を設定します。</summary>
        public void Bind(string title, string detail, TMP_FontAsset font, Action onClick)
        {
            if (font != null)
            {
                TextMeshProUGUI[] labels = GetComponentsInChildren<TextMeshProUGUI>(true);
                for (int index = 0; index < labels.Length; index++)
                {
                    labels[index].font = font;
                }
            }

            _titleLabel.text = title;
            _detailLabel.text = detail;
            _button.onClick.AddListener(delegate
            {
                GameAudio.Play(SoundId.Button);
                onClick();
            });
        }

        /// <summary>科目アイコンと習熟度（0～100）を表示します。</summary>
        public void ShowMastery(Sprite icon, int masteryPercentage)
        {
            _icon.sprite = icon;
            _gauge.SetValue(masteryPercentage, 100d);
        }

        /// <summary>クリア済みバッジの表示を切り替えます。</summary>
        public void SetCleared(bool isCleared)
        {
            _badge.SetActive(isCleared);
        }

        /// <summary>選択中の行を、枠の色と印で見分けられるようにします。</summary>
        public void SetSelected(bool isSelected)
        {
            _edge.color = isSelected ? UiPalette.MainEdge : UiPalette.SubEdge;
            _face.color = isSelected ? new Color32(255, 238, 246, 255) : (Color32)Color.white;
            _selectionMark.color = isSelected ? UiPalette.MainBottom : UiPalette.GaugeTrack;
            _selectionMarkLabel.text = isSelected ? SELECTED_MARK : "";
        }
    }
}
