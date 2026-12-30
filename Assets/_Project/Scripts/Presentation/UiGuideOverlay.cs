using System;
using System.Collections;
using StudyRPG.Application;
using StudyRPG.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StudyRPG.Presentation
{
    /// <summary>「はじめての案内」のカードを出し、必要なら画面の一部だけを明るく残して示します。</summary>
    public sealed class UiGuideOverlay : MonoBehaviour
    {
        private const float SCREEN_HEIGHT = 1920f;
        private const float SCREEN_MARGIN = 20f;
        private const float SPOT_PADDING = 10f;
        private const float SPOT_FRAME_WIDTH = 8f;
        private const float CARD_GAP = 24f;
        private const float SHADE_EXTENT = 3000f;
        private const float CLOSE_GUARD_SECONDS = 0.35f;

        [SerializeField] private GameObject _content;
        [SerializeField] private RectTransform _card;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _body;
        [SerializeField] private TextMeshProUGUI _page;
        [SerializeField] private Button _skipButton;
        [SerializeField] private Button _nextButton;
        [SerializeField] private TextMeshProUGUI _nextLabel;
        [SerializeField] private Image _picture;
        [SerializeField] private Sprite[] _pictures;
        [SerializeField] private RectTransform[] _shades;
        [SerializeField] private RectTransform[] _frames;

        private GuideRun _run;
        private Func<GuideTarget, RectTransform[]> _findTargets;
        private Action _onClosed;
        private Vector2 _cardPosition;
        private Vector2 _nextPosition;
        private bool _isBound;

        /// <summary>案内を表示している間だけtrueです。</summary>
        public bool IsOpen
        {
            get { return _run != null; }
        }

        /// <summary>Prefabの部品への参照を設定します。影は上下左右、枠も上下左右の順です。</summary>
        public void Configure(
            GameObject content,
            RectTransform card,
            TextMeshProUGUI title,
            TextMeshProUGUI body,
            TextMeshProUGUI page,
            Button skipButton,
            Button nextButton,
            Image picture,
            Sprite[] pictures,
            RectTransform[] shades,
            RectTransform[] frames)
        {
            _content = content;
            _card = card;
            _title = title;
            _body = body;
            _page = page;
            _skipButton = skipButton;
            _nextButton = nextButton;
            _nextLabel = nextButton.GetComponentInChildren<TextMeshProUGUI>(true);
            _picture = picture;
            _pictures = pictures;
            _shades = shades;
            _frames = frames;
        }

        /// <summary>案内を最初の1枚から表示します。終わると一度だけ通知します。</summary>
        public void Show(
            GuideRun run,
            Func<GuideTarget, RectTransform[]> findTargets,
            Action onClosed)
        {
            if (!_isBound)
            {
                _isBound = true;
                _cardPosition = _card.anchoredPosition;
                _nextPosition = ((RectTransform)_nextButton.transform).anchoredPosition;
                _skipButton.onClick.AddListener(Skip);
                _nextButton.onClick.AddListener(MoveNext);
            }

            StopAllCoroutines();
            _run = run ?? throw new ArgumentNullException(nameof(run));
            _findTargets = findTargets;
            _onClosed = onClosed;
            gameObject.SetActive(true);
            _content.SetActive(true);
            ShowPage();
        }

        /// <summary>戻る操作で1枚前へ戻ります。最初の1枚では案内を閉じます。</summary>
        public void MoveBack()
        {
            if (IsOpen)
            {
                GameAudio.Play(SoundId.Back);
                _run.MoveBack();
                ShowPageOrClose();
            }
        }

        /// <summary>次の1枚を表示するか、最後なら閉じます。</summary>
        private void MoveNext()
        {
            if (IsOpen)
            {
                GameAudio.Play(SoundId.Button);
                _run.MoveNext();
                ShowPageOrClose();
            }
        }

        /// <summary>残りを飛ばして閉じます。</summary>
        private void Skip()
        {
            if (IsOpen)
            {
                GameAudio.Play(SoundId.Back);
                _run.Skip();
                ShowPageOrClose();
            }
        }

        /// <summary>案内が続いていれば今の1枚を表示し、終わっていれば閉じます。</summary>
        private void ShowPageOrClose()
        {
            if (_run.IsFinished)
            {
                Close();
            }
            else
            {
                ShowPage();
            }
        }

        /// <summary>今の1枚の文章、枚数、ボタン、示す場所を表示します。</summary>
        private void ShowPage()
        {
            GuidePage page = _run.CurrentPage;
            bool hasManyPages = _run.PageCount > 1;
            _title.text = page.Title;
            _body.text = page.Body;
            _page.text = hasManyPages ? (_run.PageIndex + 1) + " / " + _run.PageCount : "";
            _picture.sprite = _pictures[_run.PageIndex % _pictures.Length];
            _nextLabel.text = !_run.IsLastPage ? "次へ" : hasManyPages ? "はじめる" : "わかりました";
            _skipButton.gameObject.SetActive(!_run.IsLastPage);

            // スキップがない最後の1枚では、残ったボタンを中央へ寄せる。
            RectTransform next = (RectTransform)_nextButton.transform;
            next.anchoredPosition = _run.IsLastPage
                ? new Vector2((_card.rect.width - next.rect.width) * 0.5f, _nextPosition.y)
                : _nextPosition;
            ShowTarget(page.Target);
            EventSystem.current.SetSelectedGameObject(_nextButton.gameObject);
        }

        /// <summary>示す場所だけを明るく残し、カードをその下か上へ置きます。場所の指定がなければ全体を暗くします。</summary>
        private void ShowTarget(GuideTarget target)
        {
            bool hasTarget = target != GuideTarget.None;
            for (int index = 0; index < _shades.Length; index++)
            {
                _shades[index].gameObject.SetActive(hasTarget || index == 0);
                _frames[index].gameObject.SetActive(hasTarget);
            }

            if (!hasTarget)
            {
                Place(
                    _shades[0],
                    -SHADE_EXTENT,
                    -SHADE_EXTENT,
                    2f * SHADE_EXTENT + SCREEN_HEIGHT,
                    2f * SHADE_EXTENT + SCREEN_HEIGHT);
                _card.anchoredPosition = _cardPosition;
                return;
            }

            Rect spot = GetBounds(_findTargets(target));
            float width = 2f * SHADE_EXTENT + spot.width;
            Place(_shades[0], spot.xMin - SHADE_EXTENT, spot.yMin - SHADE_EXTENT, width, SHADE_EXTENT);
            Place(_shades[1], spot.xMin - SHADE_EXTENT, spot.yMax, width, SHADE_EXTENT);
            Place(_shades[2], spot.xMin - SHADE_EXTENT, spot.yMin, SHADE_EXTENT, spot.height);
            Place(_shades[3], spot.xMax, spot.yMin, SHADE_EXTENT, spot.height);
            Place(_frames[0], spot.xMin, spot.yMin, spot.width, SPOT_FRAME_WIDTH);
            Place(_frames[1], spot.xMin, spot.yMax - SPOT_FRAME_WIDTH, spot.width, SPOT_FRAME_WIDTH);
            Place(_frames[2], spot.xMin, spot.yMin, SPOT_FRAME_WIDTH, spot.height);
            Place(_frames[3], spot.xMax - SPOT_FRAME_WIDTH, spot.yMin, SPOT_FRAME_WIDTH, spot.height);

            float below = spot.yMax + CARD_GAP;
            float top = below + _card.rect.height <= SCREEN_HEIGHT - SCREEN_MARGIN
                ? below
                : spot.yMin - CARD_GAP - _card.rect.height;
            _card.anchoredPosition = new Vector2(_cardPosition.x, -top);
        }

        /// <summary>複数の部品を囲む範囲を、左上を原点とする下向きの座標で返します。</summary>
        private Rect GetBounds(RectTransform[] targets)
        {
            Vector3[] corners = new Vector3[4];
            float left = float.MaxValue;
            float top = float.MaxValue;
            float right = float.MinValue;
            float bottom = float.MinValue;
            foreach (RectTransform target in targets)
            {
                target.GetWorldCorners(corners);
                Vector3 bottomLeft = transform.InverseTransformPoint(corners[0]);
                Vector3 topRight = transform.InverseTransformPoint(corners[2]);
                left = Mathf.Min(left, bottomLeft.x);
                top = Mathf.Min(top, -topRight.y);
                right = Mathf.Max(right, topRight.x);
                bottom = Mathf.Max(bottom, -bottomLeft.y);
            }

            return Rect.MinMaxRect(
                left - SPOT_PADDING,
                top - SPOT_PADDING,
                right + SPOT_PADDING,
                bottom + SPOT_PADDING);
        }

        /// <summary>左上を原点として、位置と大きさを設定します。</summary>
        private static void Place(RectTransform rect, float left, float top, float width, float height)
        {
            rect.anchoredPosition = new Vector2(left, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        /// <summary>案内を閉じます。続けて押した指が下のボタンに当たらないよう、短い間だけ入力を受け止めます。</summary>
        private void Close()
        {
            Action onClosed = _onClosed;
            _run = null;
            _onClosed = null;
            _content.SetActive(false);
            EventSystem.current.SetSelectedGameObject(null);
            StartCoroutine(HideAfterGuard());
            if (onClosed != null)
            {
                onClosed();
            }
        }

        /// <summary>少し待ってから、入力を受け止める面を消します。</summary>
        private IEnumerator HideAfterGuard()
        {
            yield return new WaitForSecondsRealtime(CLOSE_GUARD_SECONDS);
            gameObject.SetActive(false);
        }
    }
}
