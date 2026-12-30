using System;
using StudyRPG.Application;
using StudyRPG.Domain;
using StudyRPG.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace StudyRPG.Presentation
{
    /// <summary>Catalogとセーブを初期化し、成功時にホームへ進みます。</summary>
    public sealed class AppBootstrapper : MonoBehaviour
    {
        private const string LOADING_MESSAGE = "準備しています…";
        private const string SAVE_LOAD_FAILURE_MESSAGE =
            "セーブデータを読み込めませんでした。\n「再試行」を押して、\nもう一度お試しください。";
        private const string STARTUP_FAILURE_MESSAGE =
            "ゲームの準備ができませんでした。\n「再試行」を押して、\nもう一度お試しください。";

        [SerializeField] private QuestionCatalogAsset _questionCatalog;
        [SerializeField] private SoundCatalogAsset _soundCatalog;
        [SerializeField] private TMP_FontAsset _japaneseFont;
        [SerializeField] private Font _japaneseSourceFont;
        [SerializeField] private Sprite _bootstrapBackground;
        [SerializeField] private Sprite _bootstrapHero;
        [SerializeField] private Sprite _bootstrapRainbow;
        [SerializeField] private ScreenUiPrefab _screenPrefab;

        private TextMeshProUGUI _statusText;
        private Button _retryButton;
        private Button _quitButton;
        private TMP_FontAsset _resolvedJapaneseFont;

        /// <summary>起動画面を構築して初期化を開始します。</summary>
        private void Start()
        {
            GameAudio.Initialize(_soundCatalog);
            _resolvedJapaneseFont = ResolveJapaneseFont();
            ScreenUiBuilder ui = ScreenUiBuilder.Create(
                "BootstrapCanvas",
                _resolvedJapaneseFont,
                _screenPrefab);
            ui.SetBackgroundSprite("back_ground_b.png", _bootstrapBackground);
            ui.AddPanel("BootstrapCard");
            ui.AddImage(
                "BootstrapHero",
                "mascot_study.png",
                _bootstrapHero);
            ui.AddImage(
                "BootstrapRainbow",
                "decoration_cloud.png",
                _bootstrapRainbow);
            ui.AddLabel("BootstrapTitle", GameFlowScreenPresenter.GAME_TITLE);
            _statusText = ui.AddLabel(
                "BootstrapStatus",
                LOADING_MESSAGE);
            _retryButton = ui.AddButton(
                "BootstrapRetryButton",
                "再試行",
                RetryInitialization);
            _quitButton = ui.AddButton(
                "BootstrapQuitButton",
                "終了",
                UnityEngine.Application.Quit);
            _retryButton.gameObject.SetActive(false);
            _quitButton.gameObject.SetActive(false);

            TryInitialize();
        }

        /// <summary>初期化を再実行し、失敗時は原因と回復操作を表示します。</summary>
        private void RetryInitialization()
        {
            _retryButton.gameObject.SetActive(false);
            _quitButton.gameObject.SetActive(false);
            _statusText.text = LOADING_MESSAGE;
            TryInitialize();
        }

        /// <summary>Catalogとセーブデータの準備を確認し、実行時状態を初期化します。</summary>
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
                int newBadgeCount = AwardBadgesFromProgress(saveData);
                GameFlowRuntime.Initialize(_questionCatalog, saveData, _resolvedJapaneseFont);
                if (newBadgeCount > 0)
                {
                    GameFlowRuntime.SetHomeNotice(
                        "バッジを" + newBadgeCount + "個獲得しました。「バッジ」で見られます。");
                }

                SceneNavigator.Load(GameFlowScreenPresenter.HOME_SCENE_NAME);
            }
            catch (SaveException exception)
            {
                ShowInitializationFailure(SAVE_LOAD_FAILURE_MESSAGE, exception);
            }
            catch (InvalidOperationException exception)
            {
                ShowInitializationFailure(STARTUP_FAILURE_MESSAGE, exception);
            }
        }

        /// <summary>これまでの記録で条件を満たしているバッジを付与し、新しく付いた数を返します。</summary>
        private int AwardBadgesFromProgress(SaveData saveData)
        {
            int newBadgeCount = new BadgeService().AwardNewBadges(
                saveData,
                _questionCatalog.Questions,
                _questionCatalog.Units,
                null,
                DateTime.UtcNow).Count;
            if (newBadgeCount > 0)
            {
                try
                {
                    new SaveRepository().Save(saveData);
                }
                catch (SaveException exception)
                {
                    // 次の保存で一緒に残るため、バッジを保存できないだけで起動は止めない。
                    Debug.LogException(exception);
                }
            }

            return newBadgeCount;
        }

        /// <summary>利用者向けの説明と回復操作を表示し、詳しい原因はログへ残します。</summary>
        private void ShowInitializationFailure(string message, Exception exception)
        {
            Debug.LogException(exception);
            _statusText.text = message;
            _retryButton.gameObject.SetActive(true);
            _quitButton.gameObject.SetActive(true);
        }

        /// <summary>欠けた保存済みアトラスを避け、ソースフォントから実行時Font Assetを用意します。</summary>
        private TMP_FontAsset ResolveJapaneseFont()
        {
            if (HasUsableAtlas(_japaneseFont))
            {
                return _japaneseFont;
            }

            Font sourceFont = _japaneseSourceFont;
            if (sourceFont == null && _japaneseFont != null)
            {
                sourceFont = _japaneseFont.sourceFontFile;
            }

            if (sourceFont == null)
            {
                return _japaneseFont;
            }

            TMP_FontAsset runtimeFont = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                90,
                9,
                GlyphRenderMode.SDFAA,
                2048,
                2048,
                AtlasPopulationMode.Dynamic,
                true);
            if (!HasUsableAtlas(runtimeFont))
            {
                throw new InvalidOperationException("日本語フォントの実行時アトラスを作成できませんでした。");
            }

            runtimeFont.name = "NotoSansJP Runtime";
            return runtimeFont;
        }

        /// <summary>マテリアルと先頭アトラステクスチャが参照可能か確認します。</summary>
        private static bool HasUsableAtlas(TMP_FontAsset fontAsset)
        {
            if (fontAsset == null || fontAsset.material == null)
            {
                return false;
            }

            Texture2D[] atlasTextures = fontAsset.atlasTextures;
            return atlasTextures != null &&
                atlasTextures.Length > 0 &&
                atlasTextures[0] != null;
        }
    }
}
