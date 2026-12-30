using System;
using System.Globalization;
using StudyRPG.Domain;
using StudyRPG.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StudyRPG.Presentation
{
    /// <summary>ホームの上に開く設定です。音の設定と、進捗のリセットと、リセット前への復元を確認付きで行います。</summary>
    internal sealed class HomeSettingsOverlay
    {
        private static readonly string[] PageNames =
        {
            "SettingsMenuPage",
            "SettingsResetPage",
            "SettingsHoldPage",
            "SettingsRestorePage"
        };

        private readonly ScreenUiBuilder _ui;
        private readonly GameObject _overlay;
        private readonly TextMeshProUGUI _statusText;

        /// <summary>設定の各ページへ、表示内容と操作を結び付けます。</summary>
        public HomeSettingsOverlay(ScreenUiBuilder ui)
        {
            _ui = ui;
            _overlay = ui.Get<RectTransform>("SettingsOverlay").gameObject;
            ui.AddButton("HomeSettingsButton", "設定", Open);

            ui.AddLabel("SettingsMenuTitle", "設定");
            new SoundSettingsPanel(ui, GameAudio.Settings);
            ui.AddButton("SettingsResetButton", "進捗をリセット", OpenResetPage);
            _statusText = ui.AddLabel("SettingsStatus", "");
            ui.AddButton("SettingsCloseButton", "閉じる", Close);

            ui.AddLabel("SettingsResetTitle", "進捗をリセットしますか？");
            ui.AddLabel(
                "SettingsResetBody",
                "次の記録がすべて消えます。\n" +
                "・レベル（今は" + GameFlowRuntime.SaveData.player.level + "）とEXP\n" +
                "・問題ごとの学習履歴と復習の対象\n" +
                "・科目の習熟度\n" +
                "・単元のクリア\n" +
                "・連続学習の日数\n" +
                "・獲得したバッジ\n" +
                "直前の記録は控えに残り、設定から戻せます。");
            ui.AddButton("SettingsResetCancelButton", "やめる", OpenMenuPage);
            ui.AddButton(
                "SettingsResetNextButton",
                "リセットへ進む",
                delegate { ShowPage("SettingsHoldPage", "SettingsHoldCancelButton"); });

            ui.AddLabel("SettingsHoldTitle", "本当にリセットしますか？");
            ui.AddLabel(
                "SettingsHoldBody",
                "下のボタンを" + UiHoldButton.HOLD_SECONDS + "秒間押し続けると、\n進捗をリセットします。");
            ui.AddButton("SettingsHoldButton", "長押しでリセット", delegate { });
            ui.Get<UiHoldButton>("SettingsHoldButton").Bind(ResetProgress);
            ui.AddButton("SettingsHoldCancelButton", "やめる", OpenMenuPage);

            DateTime resetTime;
            bool hasBackup = new SaveRepository().TryGetLatestResetTime(out resetTime);
            string resetTimeText =
                resetTime.ToString("yyyy/MM/dd HH:mm", CultureInfo.InvariantCulture);
            ui.AddButton(
                "SettingsRestoreButton",
                "リセット前に戻す",
                delegate { ShowPage("SettingsRestorePage", "SettingsRestoreCancelButton"); })
                .interactable = hasBackup;
            ui.AddLabel(
                "SettingsRestoreTime",
                hasBackup ? "控え: " + resetTimeText + " のリセット前" : "リセット前の控えはありません。");
            ui.AddLabel("SettingsRestoreTitle", "リセット前に戻しますか？");
            ui.AddLabel(
                "SettingsRestoreBody",
                resetTimeText + " にリセットする前の記録へ戻します。\n\n" +
                "今の記録（レベル" + GameFlowRuntime.SaveData.player.level +
                "）は置き換わります。\n今の記録も控えのファイルに残しますが、ゲームの中からは戻せません。");
            ui.AddButton("SettingsRestoreCancelButton", "やめる", OpenMenuPage);
            ui.AddButton("SettingsRestoreConfirmButton", "この記録に戻す", RestoreProgress);
            _overlay.SetActive(false);
        }

        /// <summary>設定を最初のページで開きます。</summary>
        private void Open()
        {
            _statusText.text = "";
            _overlay.SetActive(true);
            OpenMenuPage();
        }

        /// <summary>設定を閉じます。</summary>
        private void Close()
        {
            _overlay.SetActive(false);
        }

        /// <summary>最初のページを表示します。</summary>
        private void OpenMenuPage()
        {
            ShowPage("SettingsMenuPage", "SettingsCloseButton");
        }

        /// <summary>消える記録を説明する、1段階目の確認を表示します。</summary>
        private void OpenResetPage()
        {
            _statusText.text = "";
            ShowPage("SettingsResetPage", "SettingsResetCancelButton");
        }

        /// <summary>1ページだけを表示し、キーやコントローラーの選択を安全な側のボタンへ置きます。</summary>
        private void ShowPage(string pageName, string selectedButtonName)
        {
            for (int index = 0; index < PageNames.Length; index++)
            {
                _ui.Get<RectTransform>(PageNames[index]).gameObject.SetActive(
                    string.Equals(PageNames[index], pageName, StringComparison.Ordinal));
            }

            EventSystem.current.SetSelectedGameObject(
                _ui.Get<Button>(selectedButtonName).gameObject);
        }

        /// <summary>控えを残してから進捗をリセットし、ホームを開き直します。</summary>
        private void ResetProgress()
        {
            ReplaceProgress(
                delegate
                {
                    return new SaveRepository().ResetProgress(GameFlowRuntime.SaveData, DateTime.Now);
                },
                "進捗をリセットしました。設定から戻せます。",
                "リセットできませんでした。記録はそのままです。");
        }

        /// <summary>直近のリセット前の進捗へ戻し、ホームを開き直します。</summary>
        private void RestoreProgress()
        {
            ReplaceProgress(
                delegate { return new SaveRepository().RestoreLatestReset(GameFlowRuntime.SaveData); },
                "リセット前の記録に戻しました。",
                "戻せませんでした。今の記録はそのままです。");
        }

        /// <summary>保存先の進捗を入れ替えます。失敗したら今の進捗のまま、設定に理由の概要を表示します。</summary>
        private void ReplaceProgress(
            Func<SaveData> replace,
            string successMessage,
            string failureMessage)
        {
            SaveData saveData;
            try
            {
                saveData = replace();
            }
            catch (SaveException exception)
            {
                Debug.LogWarning(failureMessage + " " + exception.Message);
                OpenMenuPage();
                _statusText.text = failureMessage;
                return;
            }

            GameFlowRuntime.ReplaceSaveData(saveData);
            GameFlowRuntime.SetHomeNotice(successMessage);
            SceneNavigator.Load(GameFlowScreenPresenter.HOME_SCENE_NAME);
        }
    }
}
