using System;
using System.Globalization;
using StudyRPG.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StudyRPG.Presentation
{
    /// <summary>回答前に、連続正解と必殺技のゲージ、ライバルの予告、3つの作戦ボタンを表示します。</summary>
    public sealed class UiBattleTactics : MonoBehaviour
    {
        private const string SELECTED_PREFIX = "✓ ";
        private const string USED_UP_TEXT = "使いきりました";

        private static readonly BattleTactic[] Tactics =
            { BattleTactic.Special, BattleTactic.Guard, BattleTactic.Bold };

        [SerializeField] private TextMeshProUGUI _playerComboLabel;
        [SerializeField] private TextMeshProUGUI _playerGaugeLabel;
        [SerializeField] private Image _rivalFace;
        [SerializeField] private TextMeshProUGUI _rivalComboLabel;
        [SerializeField] private TextMeshProUGUI _rivalGaugeLabel;
        [SerializeField] private Button[] _buttons;
        [SerializeField] private Image[] _edges;
        [SerializeField] private Image[] _faces;
        [SerializeField] private TextMeshProUGUI[] _labels;
        [SerializeField] private TextMeshProUGUI[] _details;

        /// <summary>Prefab生成時に、自分とライバルの状態を表示する部品を登録します。</summary>
        public void ConfigureStates(
            TextMeshProUGUI playerComboLabel,
            TextMeshProUGUI playerGaugeLabel,
            Image rivalFace,
            TextMeshProUGUI rivalComboLabel,
            TextMeshProUGUI rivalGaugeLabel)
        {
            _playerComboLabel = playerComboLabel;
            _playerGaugeLabel = playerGaugeLabel;
            _rivalFace = rivalFace;
            _rivalComboLabel = rivalComboLabel;
            _rivalGaugeLabel = rivalGaugeLabel;
        }

        /// <summary>Prefab生成時に、必殺技、まもり、強気の順でボタンと部品を登録します。</summary>
        public void ConfigureButtons(
            Button[] buttons,
            Image[] edges,
            Image[] faces,
            TextMeshProUGUI[] labels,
            TextMeshProUGUI[] details)
        {
            _buttons = buttons;
            _edges = edges;
            _faces = faces;
            _labels = labels;
            _details = details;
        }

        /// <summary>作戦のボタンを押したときの処理を設定します。</summary>
        public void Bind(Action<BattleTactic> onSelected)
        {
            for (int index = 0; index < _buttons.Length; index++)
            {
                BattleTactic tactic = Tactics[index];
                _buttons[index].onClick.AddListener(delegate { onSelected(tactic); });
            }
        }

        /// <summary>現在の問題で使える作戦と、双方の状態を表示します。ライバルの答えに関わる情報は扱いません。</summary>
        public void Show(BattleSession session)
        {
            BattleBalanceConfig config = session.BalanceConfig;
            int maximum = config.SpecialGaugeMaximum;
            bool isRivalSpecialComing = session.IsRivalSpecialComing;
            _playerComboLabel.text = GetComboText(session.ComboCount);
            _playerGaugeLabel.text = GetGaugeText(session.SpecialGauge, maximum);
            _rivalComboLabel.text = GetComboText(session.RivalComboCount);
            _rivalGaugeLabel.text = isRivalSpecialComing
                ? "この問題で必殺技！"
                : GetGaugeText(session.RivalSpecialGauge, maximum);
            _rivalGaugeLabel.color = isRivalSpecialComing ? UiPalette.WrongText : UiPalette.Ink;
            _rivalGaugeLabel.fontStyle = isRivalSpecialComing ? FontStyles.Bold : FontStyles.Normal;
            _rivalFace.color = isRivalSpecialComing ? UiPalette.WrongFace : UiPalette.CardWhite;

            ShowButton(
                session,
                0,
                "必殺技",
                session.SpecialGauge >= maximum
                    ? "正解なら" + GetMultiplierText(config.SpecialDamagePercentage)
                    : "あと" + (maximum - session.SpecialGauge) + "問正解で使用可");
            ShowButton(
                session,
                1,
                "まもり 残り" + session.RemainingGuardCount,
                session.RemainingGuardCount > 0 ? "両者ダメージなし" : USED_UP_TEXT);
            ShowButton(
                session,
                2,
                "強気 残り" + session.RemainingBoldCount,
                session.RemainingBoldCount > 0
                    ? "正解も不正解も" + GetMultiplierText(config.BoldDamagePercentage)
                    : USED_UP_TEXT);
        }

        /// <summary>選択中、選択可能、使用不可を、色と印とボタンの状態で見分けられるようにします。</summary>
        private void ShowButton(BattleSession session, int index, string label, string detail)
        {
            bool isSelected = session.Tactic == Tactics[index];
            bool canSelect = session.CanSelectTactic(Tactics[index]);
            Color textColor = isSelected
                ? Color.white
                : canSelect ? UiPalette.SubText : UiPalette.MutedInk;
            _buttons[index].interactable = canSelect;
            _edges[index].color = isSelected
                ? UiPalette.MainEdge
                : canSelect ? UiPalette.SubEdge : UiPalette.DimmedEdge;
            _faces[index].color = isSelected ? UiPalette.MainBottom : Color.white;
            _labels[index].color = textColor;
            _details[index].color = textColor;
            _labels[index].text = (isSelected ? SELECTED_PREFIX : "") + label;
            _details[index].text = detail;
        }

        /// <summary>連続正解の数を短い文にします。</summary>
        private static string GetComboText(int comboCount)
        {
            return comboCount == 0 ? "連続正解 なし" : comboCount + "連続正解中";
        }

        /// <summary>必殺技のゲージを、たまった数だけ塗った丸で表します。</summary>
        private static string GetGaugeText(int gauge, int maximum)
        {
            return "必殺技 " + new string('●', gauge) + new string('○', maximum - gauge);
        }

        /// <summary>割合（%）を「1.5倍」の形にします。</summary>
        private static string GetMultiplierText(int percentage)
        {
            return (percentage / 100m).ToString("0.##", CultureInfo.InvariantCulture) + "倍";
        }
    }
}
