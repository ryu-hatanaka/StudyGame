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
        [SerializeField] private QuestionCatalogAsset _questionCatalog;
        [SerializeField] private TMP_FontAsset _japaneseFont;
        [SerializeField] private Font _japaneseSourceFont;
        [SerializeField] private Sprite _bootstrapBackground;
        [SerializeField] private Sprite _bootstrapHero;
        [SerializeField] private Sprite _bootstrapRainbow;

        private TextMeshProUGUI _statusText;
        private Button _retryButton;
        private Button _quitButton;
        private TMP_FontAsset _resolvedJapaneseFont;

        /// <summary>起動画面を構築して初期化を開始します。</summary>
        private void Start()
        {
            _resolvedJapaneseFont = ResolveJapaneseFont();
            ScreenUiBuilder ui = ScreenUiBuilder.Create("BootstrapCanvas", _resolvedJapaneseFont);
            ui.SetBackgroundSprite(
                RequireSprite(_bootstrapBackground, "起動画面背景"),
                new Color(0.82f, 0.9f, 0.96f, 1f));
            ui.AddPanel("BootstrapCard", 0.46f, 960f, 900f, Color.white);
            ui.AddImage(
                "BootstrapHero",
                RequireSprite(_bootstrapHero, "起動画面の主役イラスト"),
                0.5f,
                0.86f,
                new Vector2(180f, 180f));
            ui.AddImage(
                "BootstrapRainbow",
                RequireSprite(_bootstrapRainbow, "起動画面の虹"),
                0.82f,
                0.86f,
                new Vector2(150f, 105f));
            ui.AddLabel("Study RPG", 0.7f, 100f, 64);
            _statusText = ui.AddLabel("初期化しています…", 0.52f, 220f, 40);
            _retryButton = ui.AddButton("再試行", 0.34f, 132f, RetryInitialization);
            _quitButton = ui.AddButton("終了", 0.23f, 132f, UnityEngine.Application.Quit);
            _retryButton.gameObject.SetActive(false);
            _quitButton.gameObject.SetActive(false);

            TryInitialize();
        }

        /// <summary>Bootstrapシーンに割り当てた必須イラストを検証します。</summary>
        private static Sprite RequireSprite(Sprite sprite, string assetName)
        {
            if (sprite == null)
            {
                throw new InvalidOperationException(
                    assetName + "のSprite参照が設定されていません。");
            }

            return sprite;
        }

        /// <summary>初期化を再実行し、失敗時は原因と回復操作を表示します。</summary>
        private void RetryInitialization()
        {
            _retryButton.gameObject.SetActive(false);
            _quitButton.gameObject.SetActive(false);
            _statusText.text = "初期化しています…";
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
                GameFlowRuntime.Initialize(_questionCatalog, saveData, _resolvedJapaneseFont);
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

        /// <summary>初期化に失敗した理由と回復操作を表示します。</summary>
        private void ShowInitializationFailure(string reason)
        {
            _statusText.text = "初期化に失敗しました。\n" + reason;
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
