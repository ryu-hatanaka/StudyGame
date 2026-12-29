using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StudyRPG.Presentation
{
    /// <summary>バトルの選択肢の状態を、色、記号、文字で表示します。</summary>
    public sealed class UiChoiceButton : MonoBehaviour
    {
        private const string CORRECT_MARK = "○ 正解";
        private const string SELECTED_CORRECT_MARK = "○ あなたの答え";
        private const string SELECTED_MARK = "✓ 選択中";
        private const string WRONG_MARK = "× あなたの答え";
        private const float LABEL_RIGHT_MARGIN = 24f;
        private const float MARKED_LABEL_RIGHT_MARGIN = 316f;
        private const float STACK_OFFSET = 27f;
        private const float MARK_CENTER_Y = -63f;

        [SerializeField] private Image _edge;
        [SerializeField] private Image _face;
        [SerializeField] private Image _badge;
        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private TextMeshProUGUI _markLabel;
        [SerializeField] private RectTransform _rivalBadge;

        /// <summary>Prefab生成時に、状態で色や文字が変わる部品を登録します。</summary>
        public void Configure(
            Image edge,
            Image face,
            Image badge,
            TextMeshProUGUI label,
            TextMeshProUGUI markLabel)
        {
            _edge = edge;
            _face = face;
            _badge = badge;
            _label = label;
            _markLabel = markLabel;
        }

        /// <summary>Prefab生成時に、ライバルが選んだことを示す札を登録します。</summary>
        public void ConfigureRival(RectTransform rivalBadge)
        {
            _rivalBadge = rivalBadge;
        }

        /// <summary>ライバルが選んだ答えに札を付け、自分の印があれば上下に並べます。</summary>
        public void ShowRivalAnswer()
        {
            bool hasMark = _markLabel.gameObject.activeSelf;
            _rivalBadge.gameObject.SetActive(true);
            SetCenterY(_rivalBadge, hasMark ? MARK_CENTER_Y - STACK_OFFSET : MARK_CENTER_Y);
            SetCenterY(_markLabel.rectTransform, MARK_CENTER_Y + STACK_OFFSET);
            SetLabelRightMargin(MARKED_LABEL_RIGHT_MARGIN);
        }

        /// <summary>回答前の選択肢として本文を表示します。</summary>
        public void ShowChoice(string choiceText)
        {
            _label.text = choiceText;
            Apply(UiPalette.SubEdge, Color.white, UiPalette.ChoiceBadge, UiPalette.Ink, "");
        }

        /// <summary>まだ回答を確定していない、選んだ選択肢として表示します。</summary>
        public void ShowSelected()
        {
            Apply(
                UiPalette.MainEdge,
                UiPalette.SelectedFace,
                UiPalette.MainBottom,
                UiPalette.Ink,
                SELECTED_MARK);
        }

        /// <summary>正解の選択肢として表示します。</summary>
        /// <param name="showsOwnAnswer">正解が2つあり、自分もこの選択肢を選んだことを示すならtrueです。</param>
        public void ShowCorrect(bool showsOwnAnswer = false)
        {
            Apply(
                UiPalette.CorrectEdge,
                UiPalette.CorrectFace,
                UiPalette.CorrectEdge,
                UiPalette.CorrectText,
                showsOwnAnswer ? SELECTED_CORRECT_MARK : CORRECT_MARK);
        }

        /// <summary>選んだが誤りだった選択肢として表示します。</summary>
        public void ShowWrong()
        {
            Apply(
                UiPalette.WrongEdge,
                UiPalette.WrongFace,
                UiPalette.WrongEdge,
                UiPalette.WrongText,
                WRONG_MARK);
        }

        /// <summary>正解でも回答でもない選択肢として控えめに表示します。</summary>
        public void ShowDimmed()
        {
            Apply(
                UiPalette.DimmedEdge,
                UiPalette.DimmedFace,
                UiPalette.DimmedBadge,
                UiPalette.MutedInk,
                "");
        }

        /// <summary>枠、面、番号、文字、印をまとめて切り替え、印がある間は本文の幅を狭めます。</summary>
        private void Apply(Color edge, Color face, Color badge, Color text, string mark)
        {
            _edge.color = edge;
            _face.color = face;
            _badge.color = badge;
            _label.color = text;
            _markLabel.color = text;
            _markLabel.text = mark;

            bool hasMark = mark.Length > 0;
            _markLabel.gameObject.SetActive(hasMark);
            _rivalBadge.gameObject.SetActive(false);
            SetCenterY(_markLabel.rectTransform, MARK_CENTER_Y);
            SetLabelRightMargin(hasMark ? MARKED_LABEL_RIGHT_MARGIN : LABEL_RIGHT_MARGIN);
        }

        /// <summary>印と重ならないよう、本文の右側の余白を変えます。</summary>
        private void SetLabelRightMargin(float margin)
        {
            RectTransform labelRect = _label.rectTransform;
            labelRect.offsetMax = new Vector2(-margin, labelRect.offsetMax.y);
        }

        /// <summary>左上を基準に置いた要素の、縦の中心位置を設定します。</summary>
        private static void SetCenterY(RectTransform rect, float centerY)
        {
            rect.anchoredPosition = new Vector2(
                rect.anchoredPosition.x,
                centerY + rect.sizeDelta.y * 0.5f);
        }
    }
}
