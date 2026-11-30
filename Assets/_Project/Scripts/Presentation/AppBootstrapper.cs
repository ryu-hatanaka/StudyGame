using System;
using StudyRPG.Application;
using StudyRPG.Domain;
using StudyRPG.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StudyRPG.Presentation
{
    /// <summary>Catalogとセーブを初期化し、成功時にホームへ進みます。</summary>
    public sealed class AppBootstrapper : MonoBehaviour
    {
        [SerializeField] private QuestionCatalogAsset _questionCatalog;
        [SerializeField] private TMP_FontAsset _japaneseFont;

        private TextMeshProUGUI _statusText;
        private Button _retryButton;
        private Button _quitButton;

        /// <summary>起動画面を構築して初期化を開始します。</summary>
        private void Start()
        {
            ScreenUiBuilder ui = ScreenUiBuilder.Create("BootstrapCanvas", _japaneseFont);
            ui.AddLabel("Study RPG", 0.7f, 100f, 64);
            _statusText = ui.AddLabel("初期化しています…", 0.52f, 220f, 40);
            _retryButton = ui.AddButton("再試行", 0.34f, 120f, RetryInitialization);
            _quitButton = ui.AddButton("終了", 0.23f, 120f, UnityEngine.Application.Quit);
            _retryButton.gameObject.SetActive(false);
            _quitButton.gameObject.SetActive(false);

            TryInitialize();
        }

        /// <summary>初期化を再実行し、失敗時は原因と回復操作を表示します。</summary>
        private void RetryInitialization()
        {
            _retryButton.gameObject.SetActive(false);
            _quitButton.gameObject.SetActive(false);
            _statusText.text = "初期化しています…";
            TryInitialize();
        }

        private void TryInitialize()
        {
            try
            {
                if (_questionCatalog == null)
                {
                    throw new InvalidOperationException("問題CatalogがBootstrapシーンに設定されていません。");
                }

                if (_questionCatalog.Questions.Count == 0)
                {
                    throw new InvalidOperationException("問題Catalogに問題がありません。問題データを登録してください。");
                }

                SaveData saveData = new SaveRepository().Load();
                GameFlowRuntime.Initialize(_questionCatalog, saveData, _japaneseFont);
                SceneNavigator.Load(GameFlowScreenPresenter.HOME_SCENE_NAME);
            }
            catch (SaveException exception)
            {
                string reason = exception.Message;
                if (exception.InnerException != null)
                {
                    reason += "\n" + exception.InnerException.Message;
                }

                ShowInitializationFailure(reason);
            }
            catch (InvalidOperationException exception)
            {
                ShowInitializationFailure(exception.Message);
            }
        }

        private void ShowInitializationFailure(string reason)
        {
            _statusText.text = "初期化に失敗しました。\n" + reason;
            _retryButton.gameObject.SetActive(true);
            _quitButton.gameObject.SetActive(true);
        }
    }
}
