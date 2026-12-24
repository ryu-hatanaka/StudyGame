using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace StudyRPG.Presentation
{
    /// <summary>Safe Area対応Canvasに画面共通のテキスト、ボタン、一覧を生成します。</summary>
    internal sealed class ScreenUiBuilder
    {
        private readonly RectTransform _safeArea;
        private readonly TMP_FontAsset _font;
        private readonly Image _canvasBackground;

        /// <summary>安全領域、フォント、Canvas背景を保持します。</summary>
        private ScreenUiBuilder(
            RectTransform safeArea,
            TMP_FontAsset font,
            Image canvasBackground)
        {
            _safeArea = safeArea;
            _font = font;
            _canvasBackground = canvasBackground;
        }

        /// <summary>Safe Area対応のCanvasと画面UI生成機能を作成します。</summary>
        public static ScreenUiBuilder Create(string canvasName, TMP_FontAsset font)
        {
            GameObject canvasObject = new GameObject(
                canvasName,
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            Image background = canvasObject.AddComponent<Image>();
            background.color = new Color(0.88f, 0.93f, 0.98f, 1f);
            background.raycastTarget = false;

            RectTransform safeArea = CreateRectTransform("SafeArea", canvasObject.transform);
            safeArea.anchorMin = Vector2.zero;
            safeArea.anchorMax = Vector2.one;
            safeArea.offsetMin = Vector2.zero;
            safeArea.offsetMax = Vector2.zero;
            safeArea.gameObject.AddComponent<SafeAreaFitter>();

            EnsureEventSystem();
            return new ScreenUiBuilder(safeArea, font, background);
        }

        /// <summary>Safe Areaの背面に縦横比を維持した背景スプライトを表示します。</summary>
        public void SetBackgroundSprite(Sprite sprite, Color fillColor)
        {
            if (sprite == null)
            {
                throw new ArgumentNullException(nameof(sprite));
            }

            _canvasBackground.color = fillColor;
            GameObject backgroundObject = new GameObject(
                "IllustratedBackground",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            backgroundObject.transform.SetParent(_safeArea.parent, false);

            RectTransform rectTransform = backgroundObject.GetComponent<RectTransform>();
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;

            Image image = backgroundObject.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            backgroundObject.transform.SetAsFirstSibling();
            _safeArea.SetAsLastSibling();
        }

        /// <summary>Safe Area上に読みやすさを支える不透明カードを配置します。</summary>
        public Image AddPanel(
            string name,
            float anchorY,
            float width,
            float height,
            Color color)
        {
            GameObject panelObject = new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            panelObject.transform.SetParent(_safeArea, false);

            RectTransform rectTransform = panelObject.GetComponent<RectTransform>();
            rectTransform.anchorMin = new Vector2(0.5f, anchorY);
            rectTransform.anchorMax = new Vector2(0.5f, anchorY);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.sizeDelta = new Vector2(width, height);

            Image image = panelObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>指定位置とサイズに縦横比を保つスプライトを表示します。</summary>
        public Image AddImage(
            string name,
            Sprite sprite,
            float anchorX,
            float anchorY,
            Vector2 size)
        {
            if (sprite == null)
            {
                throw new ArgumentNullException(nameof(sprite));
            }

            GameObject imageObject = new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            imageObject.transform.SetParent(_safeArea, false);

            RectTransform rectTransform = imageObject.GetComponent<RectTransform>();
            rectTransform.anchorMin = new Vector2(anchorX, anchorY);
            rectTransform.anchorMax = new Vector2(anchorX, anchorY);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.sizeDelta = size;

            Image image = imageObject.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Safe Area上の指定位置に中央揃えのテキストを生成します。</summary>
        public TextMeshProUGUI AddLabel(
            string text,
            float anchorY,
            float height,
            int fontSize)
        {
            GameObject labelObject = new GameObject(
                "Label",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(_safeArea, false);

            RectTransform rectTransform = labelObject.GetComponent<RectTransform>();
            rectTransform.anchorMin = new Vector2(0.5f, anchorY);
            rectTransform.anchorMax = new Vector2(0.5f, anchorY);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.sizeDelta = new Vector2(960f, height);

            TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = fontSize;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.16f, 0.2f, 0.31f, 1f);
            label.textWrappingMode = TextWrappingModes.Normal;
            if (_font != null)
            {
                label.font = _font;
            }

            return label;
        }

        /// <summary>指定位置に操作用ボタンを作り、クリック処理を登録します。</summary>
        public Button AddButton(string label, float anchorY, float height, Action onClick)
        {
            Button button = CreateButton("Button", _safeArea, label, onClick);
            RectTransform rectTransform = button.GetComponent<RectTransform>();
            rectTransform.anchorMin = new Vector2(0.5f, anchorY);
            rectTransform.anchorMax = new Vector2(0.5f, anchorY);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.sizeDelta = new Vector2(900f, height);
            return button;
        }

        /// <summary>可変長テキストをスクロール表示する領域を生成します。</summary>
        public TextMeshProUGUI AddScrollableLabel(
            string name,
            float anchorMinY,
            float anchorMaxY,
            int fontSize)
        {
            GameObject scrollObject = new GameObject(
                name,
                typeof(RectTransform),
                typeof(Image),
                typeof(ScrollRect));
            scrollObject.transform.SetParent(_safeArea, false);
            RectTransform scrollRectTransform = scrollObject.GetComponent<RectTransform>();
            scrollRectTransform.anchorMin = new Vector2(0.08f, anchorMinY);
            scrollRectTransform.anchorMax = new Vector2(0.92f, anchorMaxY);
            scrollRectTransform.offsetMin = Vector2.zero;
            scrollRectTransform.offsetMax = Vector2.zero;

            Image scrollImage = scrollObject.GetComponent<Image>();
            scrollImage.color = new Color(1f, 1f, 1f, 0.98f);

            GameObject viewportObject = new GameObject(
                "Viewport",
                typeof(RectTransform),
                typeof(Image),
                typeof(Mask));
            viewportObject.transform.SetParent(scrollObject.transform, false);
            RectTransform viewportRect = viewportObject.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            viewportObject.GetComponent<Image>().color = Color.white;
            viewportObject.GetComponent<Mask>().showMaskGraphic = false;

            GameObject contentObject = new GameObject(
                "Content",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            contentObject.transform.SetParent(viewportObject.transform, false);
            RectTransform contentRect = contentObject.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.sizeDelta = new Vector2(0f, 0f);

            TextMeshProUGUI label = contentObject.GetComponent<TextMeshProUGUI>();
            label.fontSize = fontSize;
            label.alignment = TextAlignmentOptions.TopLeft;
            label.color = new Color(0.16f, 0.2f, 0.31f, 1f);
            label.textWrappingMode = TextWrappingModes.Normal;
            label.text = "";
            if (_font != null)
            {
                label.font = _font;
            }

            contentRect.offsetMin = new Vector2(24f, 0f);
            contentRect.offsetMax = new Vector2(-24f, 0f);
            ContentSizeFitter sizeFitter = contentObject.AddComponent<ContentSizeFitter>();
            sizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            sizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect scrollRect = scrollObject.GetComponent<ScrollRect>();
            scrollRect.viewport = viewportRect;
            scrollRect.content = contentRect;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;

            return label;
        }

        /// <summary>縦スクロールに対応するレイアウト一覧を生成します。</summary>
        public Transform CreateVerticalList(float topAnchor, float bottomAnchor)
        {
            GameObject listObject = new GameObject(
                "List",
                typeof(RectTransform),
                typeof(Image),
                typeof(ScrollRect));
            listObject.transform.SetParent(_safeArea, false);
            RectTransform listRect = listObject.GetComponent<RectTransform>();
            listRect.anchorMin = new Vector2(0.08f, bottomAnchor);
            listRect.anchorMax = new Vector2(0.92f, topAnchor);
            listRect.offsetMin = Vector2.zero;
            listRect.offsetMax = Vector2.zero;

            Image listImage = listObject.GetComponent<Image>();
            listImage.color = new Color(0.96f, 0.96f, 1f, 0.12f);

            GameObject viewportObject = new GameObject(
                "Viewport",
                typeof(RectTransform),
                typeof(Image),
                typeof(Mask));
            viewportObject.transform.SetParent(listObject.transform, false);
            RectTransform viewportRect = viewportObject.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            viewportObject.GetComponent<Image>().color = Color.white;
            viewportObject.GetComponent<Mask>().showMaskGraphic = false;

            GameObject contentObject = new GameObject("Content", typeof(RectTransform));
            contentObject.transform.SetParent(viewportObject.transform, false);
            RectTransform contentRect = contentObject.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = Vector2.zero;

            VerticalLayoutGroup layout = contentObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 8, 8);
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            contentObject.AddComponent<ContentSizeFitter>().verticalFit =
                ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect scrollRect = listObject.GetComponent<ScrollRect>();
            scrollRect.viewport = viewportRect;
            scrollRect.content = contentRect;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            return contentObject.transform;
        }

        /// <summary>一覧用ボタンを行高132の操作領域で生成します。</summary>
        public Button AddListButton(Transform parent, string label, Action onClick)
        {
            Button button = CreateButton("ListItem", parent, label, onClick);
            LayoutElement layout = button.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = 132f;
            layout.preferredHeight = 132f;
            return button;
        }

        /// <summary>科目アイコン付きの高コントラストな一覧ボタンを生成します。</summary>
        public Button AddListButton(
            Transform parent,
            string label,
            Sprite icon,
            Action onClick)
        {
            if (icon == null)
            {
                throw new ArgumentNullException(nameof(icon));
            }

            Button button = AddListButton(parent, label, onClick);
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.98f, 0.99f, 1f, 1f);
            colors.highlightedColor = new Color(0.91f, 0.93f, 1f, 1f);
            colors.pressedColor = new Color(0.84f, 0.87f, 0.97f, 1f);
            colors.selectedColor = colors.highlightedColor;
            button.colors = colors;
            button.GetComponent<Image>().color = colors.normalColor;

            TextMeshProUGUI buttonLabel = button.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform labelRect = buttonLabel.GetComponent<RectTransform>();
            labelRect.offsetMin = new Vector2(142f, 8f);
            labelRect.offsetMax = new Vector2(-24f, -8f);
            buttonLabel.alignment = TextAlignmentOptions.MidlineLeft;
            buttonLabel.color = new Color(0.14f, 0.2f, 0.32f, 1f);

            GameObject iconObject = new GameObject(
                "Icon",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            iconObject.transform.SetParent(button.transform, false);

            RectTransform iconRect = iconObject.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(20f, 0f);
            iconRect.sizeDelta = new Vector2(100f, 100f);

            Image iconImage = iconObject.GetComponent<Image>();
            iconImage.sprite = icon;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            return button;
        }

        /// <summary>ボタンの外観とラベル、クリック時の処理を設定します。</summary>
        private Button CreateButton(
            string objectName,
            Transform parent,
            string label,
            Action onClick)
        {
            GameObject buttonObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button));
            buttonObject.transform.SetParent(parent, false);

            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.36f, 0.29f, 0.62f, 1f);
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.36f, 0.29f, 0.62f, 1f);
            colors.highlightedColor = new Color(0.46f, 0.37f, 0.71f, 1f);
            colors.pressedColor = new Color(0.28f, 0.22f, 0.51f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(0.34f, 0.33f, 0.39f, 1f);
            colors.fadeDuration = 0.12f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(delegate
            {
                if (onClick != null)
                {
                    onClick();
                }
            });

            TextMeshProUGUI text = AddChildLabel(buttonObject.transform, label);
            text.fontSize = 34f;
            return button;
        }

        /// <summary>ボタン内に親領域へ追従するテキストを作成します。</summary>
        private TextMeshProUGUI AddChildLabel(Transform parent, string text)
        {
            GameObject labelObject = new GameObject(
                "Label",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(parent, false);

            RectTransform rectTransform = labelObject.GetComponent<RectTransform>();
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = new Vector2(24f, 8f);
            rectTransform.offsetMax = new Vector2(-24f, -8f);

            TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.textWrappingMode = TextWrappingModes.Normal;
            if (_font != null)
            {
                label.font = _font;
            }

            return label;
        }

        /// <summary>親Transformの子としてRectTransformを作成します。</summary>
        private static RectTransform CreateRectTransform(string objectName, Transform parent)
        {
            GameObject rectObject = new GameObject(objectName, typeof(RectTransform));
            rectObject.transform.SetParent(parent, false);
            return rectObject.GetComponent<RectTransform>();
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
