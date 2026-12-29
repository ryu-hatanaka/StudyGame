using UnityEngine;

namespace StudyRPG.Presentation
{
    /// <summary>1080x1920の縦長レイアウトを、端末のSafe Area中央へ比率を保って収めます。</summary>
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private const float DESIGN_WIDTH = 1080f;
        private const float DESIGN_HEIGHT = 1920f;

        private RectTransform _rectTransform;
        private RectTransform _parentRectTransform;
        private Rect _lastSafeArea;
        private Vector2 _lastParentSize;
        private int _lastScreenWidth;
        private int _lastScreenHeight;

        /// <summary>Safe Area用のRectTransformを取得して初期適用します。</summary>
        private void Start()
        {
            _rectTransform = GetComponent<RectTransform>();
            _parentRectTransform = transform.parent as RectTransform;
            ApplySafeArea();
        }

        /// <summary>Safe Area、画面サイズ、Canvasサイズのいずれかが変わったときだけ再配置します。</summary>
        private void Update()
        {
            if (_parentRectTransform == null)
            {
                return;
            }

            if (_lastSafeArea != Screen.safeArea ||
                _lastScreenWidth != Screen.width ||
                _lastScreenHeight != Screen.height ||
                _lastParentSize != _parentRectTransform.rect.size)
            {
                ApplySafeArea();
            }
        }

        /// <summary>縦長の設計領域をSafe Areaに収まる最大の大きさで中央へ配置します。</summary>
        private void ApplySafeArea()
        {
            if (_rectTransform == null || _parentRectTransform == null ||
                Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }

            Rect safeArea = Screen.safeArea;
            Vector2 parentSize = _parentRectTransform.rect.size;
            float safeWidth = parentSize.x * safeArea.width / Screen.width;
            float safeHeight = parentSize.y * safeArea.height / Screen.height;
            if (safeWidth <= 0f || safeHeight <= 0f)
            {
                return;
            }

            Vector2 center = new Vector2(
                safeArea.center.x / Screen.width,
                safeArea.center.y / Screen.height);
            float scale = Mathf.Min(safeWidth / DESIGN_WIDTH, safeHeight / DESIGN_HEIGHT);

            // 各要素は1080x1920での縦アンカーと固定高さを併用するため、枠の比率を変えると重なる。
            _rectTransform.anchorMin = center;
            _rectTransform.anchorMax = center;
            _rectTransform.anchoredPosition = Vector2.zero;
            _rectTransform.sizeDelta = new Vector2(DESIGN_WIDTH, DESIGN_HEIGHT);
            _rectTransform.localScale = new Vector3(scale, scale, 1f);

            _lastSafeArea = safeArea;
            _lastParentSize = parentSize;
            _lastScreenWidth = Screen.width;
            _lastScreenHeight = Screen.height;
        }
    }
}
