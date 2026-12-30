using System;
using StudyRPG.Domain;
using TMPro;
using UnityEngine.UI;

namespace StudyRPG.Presentation
{
    /// <summary>設定の中の、BGMと効果音のオン・オフと音量です。変えるとすぐに反映して保存します。</summary>
    internal sealed class SoundSettingsPanel
    {
        private const string MUSIC_NAME = "SettingsMusic";
        private const string EFFECT_NAME = "SettingsEffect";

        private readonly ScreenUiBuilder _ui;
        private readonly SoundSettings _settings;

        /// <summary>今の設定を表示し、操作を結び付けます。効果音は、変えるたびに正解の音で試し聞きできます。</summary>
        public SoundSettingsPanel(ScreenUiBuilder ui, SoundSettings settings)
        {
            _ui = ui;
            _settings = settings;
            Bind(
                MUSIC_NAME,
                "BGM",
                delegate { _settings.isMusicOn = !_settings.isMusicOn; },
                delegate(bool isUp)
                {
                    _settings.musicVolume = SoundSettings.StepVolume(_settings.musicVolume, isUp);
                },
                delegate { });
            Bind(
                EFFECT_NAME,
                "効果音",
                delegate { _settings.isEffectOn = !_settings.isEffectOn; },
                delegate(bool isUp)
                {
                    _settings.effectVolume = SoundSettings.StepVolume(_settings.effectVolume, isUp);
                },
                delegate { GameAudio.Play(SoundId.Correct); });
            _ui.AddLabel("SettingsSoundNote", "練習中は、どちらも鳴りません。");
            Show();
        }

        /// <summary>1行分の見出しと、オン・オフ、下げる、上げるのボタンを結び付けます。</summary>
        private void Bind(
            string name,
            string title,
            Action toggle,
            Action<bool> changeVolume,
            Action preview)
        {
            _ui.AddLabel(name + "Label", title);
            _ui.AddButton(name + "ToggleButton", "", delegate { Apply(toggle, preview); });
            _ui.AddButton(
                name + "DownButton", "−", delegate { Apply(delegate { changeVolume(false); }, preview); });
            _ui.AddButton(
                name + "UpButton", "＋", delegate { Apply(delegate { changeVolume(true); }, preview); });
        }

        /// <summary>設定を変え、鳴り方と表示へ反映してから試し聞きの音を鳴らします。</summary>
        private void Apply(Action change, Action preview)
        {
            change();
            GameAudio.ApplySettings();
            Show();
            preview();
        }

        /// <summary>BGMと効果音の今の設定を表示します。</summary>
        private void Show()
        {
            ShowRow(MUSIC_NAME, _settings.isMusicOn, _settings.musicVolume);
            ShowRow(EFFECT_NAME, _settings.isEffectOn, _settings.effectVolume);
        }

        /// <summary>1行分のオン・オフと音量を表示します。オフの間と端の値では、音量のボタンを押せなくします。</summary>
        private void ShowRow(string name, bool isOn, int volume)
        {
            _ui.Get<Button>(name + "ToggleButton").GetComponentInChildren<TextMeshProUGUI>(true).text =
                isOn ? "✓ オン" : "オフ";
            _ui.AddLabel(name + "Value", isOn ? volume + "%" : "－");
            _ui.Get<UiGauge>(name + "Gauge").SetValue(isOn ? volume : 0, SoundSettings.MAX_VOLUME);
            _ui.Get<Button>(name + "DownButton").interactable = isOn && volume > 0;
            _ui.Get<Button>(name + "UpButton").interactable = isOn && volume < SoundSettings.MAX_VOLUME;
        }
    }
}
