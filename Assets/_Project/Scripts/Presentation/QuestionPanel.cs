using System;
using System.Text;
using StudyRPG.Application;
using StudyRPG.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StudyRPG.Presentation
{
    /// <summary>対戦と練習で共通の、問題文、選択肢、「回答する」ボタンを、問題の形式に合わせて表示します。選択肢を並べ替えるのはこの中だけで、外とは問題データの選択肢番号でやり取りします。</summary>
    internal sealed class QuestionPanel
    {
        private const float QUESTION_FONT_SIZE = 48f;
        private const float PICK_TWO_FONT_SIZE = 44f;
        private const float SHORT_LIST_FONT_SIZE = 40f;
        private const float LONG_LIST_FONT_SIZE = 34f;
        private const int LONG_LIST_COUNT = 4;
        private const float NEXT_GUARD_SECONDS = 0.4f;

        // 問題文の欄の位置と大きさ。下向きを正とした、左上からの座標です。
        private static readonly Rect QuestionArea = new Rect(72f, 296f, 936f, 250f);
        private static readonly Rect PickTwoArea = new Rect(72f, 344f, 936f, 214f);
        private static readonly Rect StatementArea = new Rect(62f, 278f, 956f, 288f);

        private readonly ScrollRect _problemScroll;
        private readonly TextMeshProUGUI _problemText;
        private readonly GameObject _hintBadge;
        private readonly TextMeshProUGUI _hintText;
        private readonly Button _confirmButton;
        private readonly Button[] _choiceButtons = new Button[QuestionCsvSchema.CHOICE_COUNT];
        private readonly UiChoiceButton[] _choiceViews =
            new UiChoiceButton[QuestionCsvSchema.CHOICE_COUNT];
        private QuestionData _question;
        private ChoiceOrder _choiceOrder;
        private float _nextGuardEndTime;

        /// <summary>画面の部品へ、選択と回答の操作を結び付けます。</summary>
        public QuestionPanel(
            ScreenUiBuilder ui,
            Action<int> onChoiceSelected,
            Action onAnswerConfirmed)
        {
            _problemText = ui.AddScrollableLabel("Problem", "");
            _problemScroll = ui.Get<ScrollRect>("Problem");
            _hintBadge = ui.AddPanel("AnswerHintBadge").gameObject;
            _hintText = ui.AddLabel("AnswerHintLabel", "");
            _confirmButton = ui.AddButton("AnswerConfirmButton", "回答する", onAnswerConfirmed);
            for (int index = 0; index < _choiceButtons.Length; index++)
            {
                int position = index;
                string name = "BattleChoice" + index;
                _choiceButtons[index] =
                    ui.AddButton(name, "", delegate { onChoiceSelected(_choiceOrder.GetChoiceIndex(position)); });
                _choiceViews[index] = ui.Get<UiChoiceButton>(name);
            }
        }

        /// <summary>今選んでいる選択肢です。「2つ選ぶ」問題で使います。</summary>
        public ChoiceSet SelectedChoices { get; private set; }

        /// <summary>「回答する」を続けて押した指で次へ進まないよう、回答した直後だけtrueです。</summary>
        public bool IsNextGuarded
        {
            get { return Time.unscaledTime < _nextGuardEndTime; }
        }

        /// <summary>選択肢の位置を案内で示すための、すべての選択肢を取得します。</summary>
        public RectTransform[] GetChoiceTransforms()
        {
            return Array.ConvertAll(
                _choiceButtons,
                delegate(Button button) { return (RectTransform)button.transform; });
        }

        /// <summary>画面と同じ番号を付けた、正解の文を返します。</summary>
        public string GetCorrectAnswer()
        {
            return QuestionText.GetCorrectAnswer(_question, _choiceOrder);
        }

        /// <summary>新しい問題を、何も選んでいない状態で表示します。選択肢の並びはここで1回だけ決めます。</summary>
        public void Show(QuestionData question)
        {
            _question = question;
            _choiceOrder = ChoiceOrder.CreateShuffled(question.choices.Length);
            SelectedChoices = default(ChoiceSet);
            _hintBadge.SetActive(question.format == QuestionFormat.PickTwo);
            ShowProblem(false);
            for (int index = 0; index < _choiceButtons.Length; index++)
            {
                _choiceButtons[index].gameObject.SetActive(index < question.choices.Length);
            }

            RefreshSelection();
            SetInteractable(true);
        }

        /// <summary>「2つ選ぶ」問題の選択を切り替えます。2つ選んだ後は、取り消すまでほかの選択肢を選べません。</summary>
        public void ToggleChoice(int choiceIndex)
        {
            if (choiceIndex < 0 ||
                choiceIndex >= _question.choices.Length ||
                (!SelectedChoices.Contains(choiceIndex) &&
                    SelectedChoices.Count >= _question.RequiredChoiceCount))
            {
                return;
            }

            SelectedChoices = SelectedChoices.Toggle(choiceIndex);
            RefreshSelection();
        }

        /// <summary>回答前の選択肢を押せるかを切り替えます。「回答する」は、押せる間だけ表示します。</summary>
        public void SetInteractable(bool isInteractable)
        {
            for (int index = 0; index < _choiceButtons.Length; index++)
            {
                _choiceButtons[index].interactable = isInteractable;
            }

            _confirmButton.gameObject.SetActive(
                isInteractable && _question != null && _question.format == QuestionFormat.PickTwo);
        }

        /// <summary>選択肢ごとの正誤と、「○×の組み合わせ」なら記述ごとの正しい○×を表示します。</summary>
        public void ShowResult(ChoiceSet selectedChoices)
        {
            SetInteractable(false);
            bool isPickTwo = _question.format == QuestionFormat.PickTwo;
            _nextGuardEndTime = isPickTwo ? Time.unscaledTime + NEXT_GUARD_SECONDS : 0f;
            ChoiceSet correctChoices = _question.GetCorrectChoices();
            for (int position = 0; position < _choiceOrder.Count; position++)
            {
                int choiceIndex = _choiceOrder.GetChoiceIndex(position);
                bool isSelected = selectedChoices.Contains(choiceIndex);
                if (correctChoices.Contains(choiceIndex))
                {
                    _choiceViews[position].ShowCorrect(isPickTwo && isSelected);
                }
                else if (isSelected)
                {
                    _choiceViews[position].ShowWrong();
                }
                else
                {
                    _choiceViews[position].ShowDimmed();
                }
            }

            if (isPickTwo)
            {
                _hintText.text = "正解は2つ";
            }

            ShowProblem(true);
        }

        /// <summary>ライバルが選んだすべての選択肢に札を付けます。</summary>
        public void ShowRivalChoices(ChoiceSet rivalChoices)
        {
            for (int position = 0; position < _choiceOrder.Count; position++)
            {
                if (rivalChoices.Contains(_choiceOrder.GetChoiceIndex(position)))
                {
                    _choiceViews[position].ShowRivalAnswer();
                }
            }
        }

        /// <summary>選んだ選択肢、まだ選べる選択肢、残りの数を表示します。</summary>
        private void RefreshSelection()
        {
            bool isFull = SelectedChoices.Count >= _question.RequiredChoiceCount;
            for (int position = 0; position < _choiceOrder.Count; position++)
            {
                int choiceIndex = _choiceOrder.GetChoiceIndex(position);
                _choiceViews[position].ShowChoice(GetChoiceText(choiceIndex));
                if (SelectedChoices.Contains(choiceIndex))
                {
                    _choiceViews[position].ShowSelected();
                }
                else if (isFull)
                {
                    _choiceViews[position].ShowDimmed();
                }
            }

            _hintText.text = isFull
                ? "2つ選びました（もう一度押すと取り消し）"
                : "2つ選ぶ（あと" + (_question.RequiredChoiceCount - SelectedChoices.Count) + "つ）";
            _confirmButton.interactable = isFull;
        }

        /// <summary>問題文を形式に合う大きさで表示し、記述があれば下に並べます。</summary>
        private void ShowProblem(bool showsMarks)
        {
            Rect area = _question.format == QuestionFormat.PickTwo
                ? PickTwoArea
                : _question.format == QuestionFormat.TrueFalse ? StatementArea : QuestionArea;
            RectTransform scroll = (RectTransform)_problemScroll.transform;
            scroll.anchoredPosition = new Vector2(area.x, -area.y);
            scroll.sizeDelta = area.size;
            _problemText.fontSize = _question.format == QuestionFormat.PickTwo
                ? PICK_TWO_FONT_SIZE
                : QUESTION_FONT_SIZE;
            _problemText.text = _question.format == QuestionFormat.TrueFalse
                ? GetStatementText(showsMarks)
                : _question.questionText;
            RectTransform content = _problemScroll.content;
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, 0f);
        }

        /// <summary>問題文と記述を1つの文章にします。答えた後は、記述の前に正しい○×を付けます。</summary>
        private string GetStatementText(bool showsMarks)
        {
            float questionSize = _question.statements.Length >= LONG_LIST_COUNT
                ? LONG_LIST_FONT_SIZE
                : SHORT_LIST_FONT_SIZE;
            StringBuilder text = new StringBuilder();
            text.Append("<size=").Append(questionSize).Append('>')
                .Append(_question.questionText).Append("</size><size=30>");
            for (int index = 0; index < _question.statements.Length; index++)
            {
                text.Append("\n<b>").Append(QuestionText.GetStatementLabel(index));
                if (showsMarks)
                {
                    text.Append(QuestionText.GetCorrectMark(_question, index));
                }

                text.Append("</b><indent=60>").Append(_question.statements[index]).Append("</indent>");
            }

            return text.Append("</size>").ToString();
        }

        /// <summary>選択肢の本文を返します。「○×の組み合わせ」では、記述ごとに列をそろえます。</summary>
        private string GetChoiceText(int choiceIndex)
        {
            string choice = _question.choices[choiceIndex];
            if (_question.format != QuestionFormat.TrueFalse)
            {
                return choice;
            }

            const int COLUMN_WIDTH = 140;
            StringBuilder text = new StringBuilder();
            for (int index = 0; index < choice.Length; index++)
            {
                text.Append("<pos=").Append(index * COLUMN_WIDTH).Append("><size=32>")
                    .Append(QuestionText.GetStatementLabel(index))
                    .Append("</size> <size=48>").Append(choice[index]).Append("</size>");
            }

            return text.ToString();
        }
    }
}
