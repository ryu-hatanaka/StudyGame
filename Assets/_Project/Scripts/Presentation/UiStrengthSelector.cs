using System;
using StudyRPG.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StudyRPG.Presentation
{
    /// <summary>ライバルの強さを3つのボタンから1つ選ぶ欄です。</summary>
    public sealed class UiStrengthSelector : MonoBehaviour
    {
        private const string SELECTED_PREFIX = "✓ ";

        [SerializeField] private Button[] _buttons;
        [SerializeField] private Image[] _edges;
        [SerializeField] private Image[] _faces;
        [SerializeField] private TextMeshProUGUI[] _labels;

        /// <summary>Prefab生成時に、強さの順でボタンと部品を登録します。</summary>
        public void Configure(
            Button[] buttons,
            Image[] edges,
            Image[] faces,
            TextMeshProUGUI[] labels)
        {
            _buttons = buttons;
            _edges = edges;
            _faces = faces;
            _labels = labels;
        }

        /// <summary>初期の強さを表示し、選び直したときの処理を設定します。</summary>
        public void Bind(RivalStrength current, Action<RivalStrength> onSelected)
        {
            Show(current);
            for (int index = 0; index < _buttons.Length; index++)
            {
                RivalStrength strength = (RivalStrength)index;
                _buttons[index].onClick.AddListener(delegate
                {
                    GameAudio.Play(SoundId.Button);
                    Show(strength);
                    onSelected(strength);
                });
            }
        }

        /// <summary>強さの表示名を返します。</summary>
        public static string GetDisplayName(RivalStrength strength)
        {
            switch (strength)
            {
                case RivalStrength.Easy:
                    return "やさしい";
                case RivalStrength.Normal:
                    return "ふつう";
                case RivalStrength.Hard:
                    return "つよい";
                default:
                    throw new ArgumentOutOfRangeException(nameof(strength));
            }
        }

        /// <summary>選択中のボタンを、色と印の両方で見分けられるようにします。</summary>
        private void Show(RivalStrength selected)
        {
            for (int index = 0; index < _buttons.Length; index++)
            {
                bool isSelected = index == (int)selected;
                _edges[index].color = isSelected ? UiPalette.MainEdge : UiPalette.SubEdge;
                _faces[index].color = isSelected ? UiPalette.MainBottom : Color.white;
                _labels[index].color = isSelected ? Color.white : UiPalette.SubText;
                _labels[index].text =
                    (isSelected ? SELECTED_PREFIX : "") + GetDisplayName((RivalStrength)index);
            }
        }
    }
}
