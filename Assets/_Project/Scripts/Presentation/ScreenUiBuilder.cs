using System;
using StudyRPG.Application;
using StudyRPG.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace StudyRPG.Presentation
{
    /// <summary>画面Prefab内の固定UI要素へ実行時データと操作を結び付けます。</summary>
    internal sealed class ScreenUiBuilder
    {
        private readonly ScreenUiPrefab _screenPrefab;
        private readonly TMP_FontAsset _font;

        /// <summary>画面Prefabと実行時フォントを保持します。</summary>
        private ScreenUiBuilder(ScreenUiPrefab screenPrefab, TMP_FontAsset font)
        {
            _screenPrefab = screenPrefab;
            _font = font;
        }

        /// <summary>ScreenSpaceOverlay Canvasを持つ画面PrefabをSceneへ配置します。</summary>
        public static ScreenUiBuilder Create(
            string canvasName,
            TMP_FontAsset font,
            ScreenUiPrefab screenPrefab)
        {
            if (screenPrefab == null)
            {
                throw new ArgumentNullException(nameof(screenPrefab));
            }

            ScreenUiPrefab instance = UnityEngine.Object.Instantiate(screenPrefab);
            instance.name = canvasName;

            Canvas canvas = instance.GetComponent<Canvas>();
            if (canvas == null || canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                throw new InvalidOperationException(
                    "画面PrefabにScreenSpaceOverlay Canvasがありません: " + screenPrefab.name);
            }

            if (instance.GetComponent<CanvasScaler>() == null ||
                instance.GetComponent<GraphicRaycaster>() == null)
            {
                throw new InvalidOperationException(
                    "画面PrefabにCanvasScalerまたはGraphicRaycasterがありません: " +
                    screenPrefab.name);
            }

            if (instance.SafeArea.GetComponent<SafeAreaFitter>() == null)
            {
                throw new InvalidOperationException(
                    "画面PrefabのSafeAreaにSafeAreaFitterがありません: " + screenPrefab.name);
            }

            if (font != null)
            {
                TextMeshProUGUI[] labels =
                    instance.GetComponentsInChildren<TextMeshProUGUI>(true);
                for (int index = 0; index < labels.Length; index++)
                {
                    labels[index].font = font;
                }
            }

            EnsureEventSystem();
            return new ScreenUiBuilder(instance, font);
        }

        /// <summary>Prefab背景を優先し、欠落時は画面と参照元を含む診断を返します。</summary>
        public void SetBackgroundSprite(
            string expectedSpriteName,
            Sprite fallbackSprite)
        {
            Image image = _screenPrefab.IllustratedBackground;
            if (image.sprite == null)
            {
                if (fallbackSprite == null)
                {
                    throw CreateMissingSpriteException(
                        "IllustratedBackground",
                        expectedSpriteName,
                        image.sprite,
                        fallbackSprite);
                }

                image.sprite = fallbackSprite;
            }
        }

        /// <summary>Prefab内の読みやすさを支える不透明カードを取得します。</summary>
        public Image AddPanel(string name)
        {
            return _screenPrefab.GetImage(name);
        }

        /// <summary>Prefab内の名前付き要素から、ゲージや選択肢などの専用コンポーネントを取得します。</summary>
        public T Get<T>(string name)
            where T : Component
        {
            return _screenPrefab.GetElement<T>(name);
        }

        /// <summary>Prefab画像を優先し、欠落時は要素名と参照元を含む診断を返します。</summary>
        public Image AddImage(
            string name,
            string expectedSpriteName,
            Sprite fallbackSprite)
        {
            Image image = _screenPrefab.GetImage(name);
            if (image.sprite == null)
            {
                if (fallbackSprite == null)
                {
                    throw CreateMissingSpriteException(
                        name,
                        expectedSpriteName,
                        image.sprite,
                        fallbackSprite);
                }

                image.sprite = fallbackSprite;
            }

            return image;
        }

        /// <summary>Prefab内の固定テキストへ表示内容を設定します。</summary>
        public TextMeshProUGUI AddLabel(string name, string text)
        {
            TextMeshProUGUI label = _screenPrefab.GetLabel(name);
            label.text = text;
            if (_font != null)
            {
                label.font = _font;
            }

            return label;
        }

        /// <summary>Prefab内の固定ボタンへ表示内容、押したときの音、クリック処理を設定します。</summary>
        public Button AddButton(string name, string labelText, Action onClick)
        {
            if (onClick == null)
            {
                throw new ArgumentNullException(nameof(onClick));
            }

            Button button = _screenPrefab.GetButton(name);
            TextMeshProUGUI label =
                button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label == null)
            {
                throw new InvalidOperationException(
                    "Prefab内のボタンにTextMeshProUGUIラベルがありません: " + name);
            }

            label.text = labelText;
            if (_font != null)
            {
                label.font = _font;
            }

            SoundId? sound = SoundRules.GetButtonSound(name);
            button.onClick.AddListener(delegate
            {
                if (sound != null)
                {
                    GameAudio.Play(sound.Value);
                }

                onClick();
            });
            return button;
        }

        /// <summary>Prefab内の可変長テキストを表示するScrollRectを初期化します。</summary>
        public TextMeshProUGUI AddScrollableLabel(string name, string text)
        {
            TextMeshProUGUI label = _screenPrefab.GetScrollableLabel(name);
            label.text = text;
            if (_font != null)
            {
                label.font = _font;
            }

            return label;
        }

        /// <summary>Prefab内の縦スクロール一覧Contentを取得します。</summary>
        public Transform CreateVerticalList(string name)
        {
            return _screenPrefab.GetListContent(name);
        }

        /// <summary>科目アイコンをPrefabから優先し、未設定時はScene参照を使います。</summary>
        public Sprite GetSubjectIcon(int index, Sprite[] fallbackIcons)
        {
            return _screenPrefab.GetSubjectIcon(
                GetScreenName(),
                index,
                fallbackIcons);
        }

        /// <summary>単元一覧用の行PrefabをContentへ追加します。</summary>
        public UiListRow AddUnitRow(
            Transform parent,
            string title,
            string detail,
            Action onClick)
        {
            return CreateListRow(
                parent,
                title,
                detail,
                onClick,
                _screenPrefab.UnitListItemPrefab);
        }

        /// <summary>科目一覧用のアイコンとゲージ付き行PrefabをContentへ追加します。</summary>
        public UiListRow AddSubjectRow(
            Transform parent,
            string title,
            string detail,
            Action onClick)
        {
            return CreateListRow(
                parent,
                title,
                detail,
                onClick,
                _screenPrefab.SubjectListItemPrefab);
        }

        /// <summary>反復行Prefabを複製してテキストと入力を結び付けます。</summary>
        private UiListRow CreateListRow(
            Transform parent,
            string title,
            string detail,
            Action onClick,
            Button rowPrefab)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }
            if (onClick == null)
            {
                throw new ArgumentNullException(nameof(onClick));
            }

            UiListRow row = UnityEngine.Object
                .Instantiate(rowPrefab, parent, false)
                .GetComponent<UiListRow>();
            if (row == null)
            {
                throw new InvalidOperationException(
                    "一覧行PrefabにUiListRowがありません: " + rowPrefab.name);
            }

            row.Bind(title, detail, _font, onClick);
            return row;
        }

        /// <summary>Sprite欠落時に画面、UI要素、参照元、期待ファイル名を示す例外を作ります。</summary>
        private InvalidOperationException CreateMissingSpriteException(
            string elementName,
            string expectedSpriteName,
            Sprite prefabSprite,
            Sprite sceneSprite)
        {
            string prefabReference = prefabSprite == null
                ? "未設定"
                : prefabSprite.name;
            string sceneReference = sceneSprite == null
                ? "未設定"
                : sceneSprite.name;

            return new InvalidOperationException(
                "Sprite参照がありません: 画面=" + GetScreenName() +
                ", 要素=" + elementName +
                ", 参照=Prefab(" + prefabReference + ")/Scene(" +
                sceneReference + ")" +
                ", Sprite=" + expectedSpriteName);
        }

        /// <summary>生成済みCanvas名から画面名を取得します。</summary>
        private string GetScreenName()
        {
            const string CANVAS_SUFFIX = "Canvas";
            string instanceName = _screenPrefab.name;
            if (instanceName.EndsWith(CANVAS_SUFFIX, StringComparison.Ordinal))
            {
                return instanceName.Substring(
                    0,
                    instanceName.Length - CANVAS_SUFFIX.Length);
            }

            return instanceName;
        }

        /// <summary>UI操作に必要なEventSystemがない場合だけ生成します。</summary>
        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            GameObject eventSystemObject = new GameObject(
                "EventSystem",
                typeof(EventSystem),
                typeof(InputSystemUIInputModule));
            eventSystemObject.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
    }
}
