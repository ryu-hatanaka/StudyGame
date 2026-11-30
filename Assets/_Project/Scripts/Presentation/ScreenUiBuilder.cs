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

        private ScreenUiBuilder(RectTransform safeArea, TMP_FontAsset font)
        {
            _safeArea = safeArea;
            _font = font;
        }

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
            background.color = new Color(0.08f, 0.12f, 0.2f, 1f);
            background.raycastTarget = false;

            RectTransform safeArea = CreateRectTransform("SafeArea", canvasObject.transform);
            safeArea.anchorMin = Vector2.zero;
            safeArea.anchorMax = Vector2.one;
            safeArea.offsetMin = Vector2.zero;
            safeArea.offsetMax = Vector2.zero;
            safeArea.gameObject.AddComponent<SafeAreaFitter>();

            EnsureEventSystem();
            return new ScreenUiBuilder(safeArea, font);
        }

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
            label.color = Color.white;
            label.textWrappingMode = TextWrappingModes.Normal;
            if (_font != null)
            {
                label.font = _font;
            }

            return label;
        }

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
            scrollImage.color = new Color(1f, 1f, 1f, 0.04f);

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
            label.color = Color.white;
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
            listImage.color = new Color(1f, 1f, 1f, 0.04f);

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

        public Button AddListButton(Transform parent, string label, Action onClick)
        {
            Button button = CreateButton("ListItem", parent, label, onClick);
            LayoutElement layout = button.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = 128f;
            layout.preferredHeight = 128f;
            return button;
        }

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
            image.color = new Color(0.16f, 0.34f, 0.55f, 1f);
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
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

        private static RectTransform CreateRectTransform(string objectName, Transform parent)
        {
            GameObject rectObject = new GameObject(objectName, typeof(RectTransform));
            rectObject.transform.SetParent(parent, false);
            return rectObject.GetComponent<RectTransform>();
        }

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
