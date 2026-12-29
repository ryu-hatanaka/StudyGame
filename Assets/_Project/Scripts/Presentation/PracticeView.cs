using System;
using StudyRPG.Application;
using StudyRPG.Domain;
using StudyRPG.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StudyRPG.Presentation
{
    /// <summary>バトル画面のPrefabから対戦の部品を隠し、練習の問題、正解、解説を表示します。</summary>
    internal sealed class PracticeView
    {
        private static readonly string[] BattleOnlyElements =
        {
            "BattlePlayerHp",
            "BattleEnemyHp",
            "BattlePlayerHpGauge",
            "BattleEnemyHpGauge",
            "BattleStage",
            "BattleNextButton",
            "BattleFinishButton",
            "BattleBackButton",
            "BattleHelpButton"
        };

        private static readonly string[] ConfirmationElements =
        {
            "AbortConfirmationCard",
            "BattleAbortTitle",
            "BattleAbortDescription",
            "BattleAbortYesButton",
            "BattleAbortNoButton"
        };

        private readonly ScreenUiBuilder _ui;
        private readonly TextMeshProUGUI _titleText;
        private readonly TextMeshProUGUI _progressText;
        private readonly TextMeshProUGUI _scoreText;
        private readonly UiGauge _progressGauge;
        private readonly TextMeshProUGUI _questionText;
        private readonly TextMeshProUGUI _feedbackText;
        private readonly TextMeshProUGUI _expText;
        private readonly TextMeshProUGUI _explanationText;
        private readonly Button _nextButton;
        private readonly Button[] _choiceButtons = new Button[QuestionCsvSchema.CHOICE_COUNT];
        private readonly UiChoiceButton[] _choiceViews =
            new UiChoiceButton[QuestionCsvSchema.CHOICE_COUNT];

        /// <summary>練習で使う部品だけを表示し、操作を結び付けます。</summary>
        public PracticeView(
            Sprite background,
            ScreenUiPrefab screenPrefab,
            Action<int> onChoiceSelected,
            Action onNext,
            Action onEnd,
            Action onEndConfirmed,
            Action onEndCancelled)
        {
            _ui = ScreenUiBuilder.Create(
                "BattleCanvas",
                GameFlowRuntime.JapaneseFont,
                screenPrefab);
            _ui.SetBackgroundSprite("back_ground_b.png", background);
            SetActive(BattleOnlyElements, false);

            _titleText = _ui.AddLabel("BattleTitle", "");
            _progressText = _ui.AddLabel("BattleProgress", "");
            _scoreText = _ui.AddLabel("PracticeScore", "");
            _scoreText.gameObject.SetActive(true);
            _progressGauge = _ui.Get<UiGauge>("PracticeProgressGauge");
            _progressGauge.gameObject.SetActive(true);
            _progressGauge.SetValue(0d, 1d);
            _questionText = _ui.AddScrollableLabel("Problem", "");
            _feedbackText = _ui.AddLabel("BattleFeedback", "");
            _expText = _ui.AddLabel("BattleDamageDetail", "");
            _explanationText = _ui.AddScrollableLabel("Explanation", "");
            for (int index = 0; index < _choiceButtons.Length; index++)
            {
                int choiceIndex = index;
                string name = "BattleChoice" + index;
                _choiceButtons[index] =
                    _ui.AddButton(name, "", delegate { onChoiceSelected(choiceIndex); });
                _choiceViews[index] = _ui.Get<UiChoiceButton>(name);
            }

            _nextButton = _ui.AddButton("PracticeNextButton", "次の問題へ", onNext);
            _ui.AddButton("PracticeEndButton", "終える", onEnd).gameObject.SetActive(true);
            _ui.AddPanel("AbortConfirmationCard").raycastTarget = true;
            _ui.AddLabel("BattleAbortTitle", "ここで練習を終えますか？");
            _ui.AddLabel("BattleAbortDescription", "");
            _ui.AddButton("BattleAbortYesButton", "", onEndConfirmed);
            _ui.AddButton("BattleAbortNoButton", "練習を続ける", onEndCancelled);
            SetActive(ConfirmationElements, false);
        }

        /// <summary>今の問題と選択肢、ここまでの正解数を表示します。</summary>
        public void ShowQuestion(PracticeSession session)
        {
            QuestionData question = session.CurrentQuestion;
            SubjectDefinition subject;
            _titleText.text = SubjectDefinition.TryGetById(question.subjectId, out subject)
                ? "練習：" + subject.DisplayName
                : "練習";
            _progressText.text =
                (session.CurrentQuestionIndex + 1) + " / " + session.Questions.Count;
            ShowScore(session);
            SetFeedbackVisible(false);
            _questionText.text = question.questionText;
            for (int index = 0; index < _choiceButtons.Length; index++)
            {
                bool hasChoice = index < question.choices.Length;
                _choiceViews[index].ShowChoice(hasChoice ? question.choices[index] : "");
                _choiceButtons[index].gameObject.SetActive(hasChoice);
                _choiceButtons[index].interactable = true;
            }
        }

        /// <summary>選んだ答えの正誤、正解の選択肢、解説を表示します。</summary>
        public void ShowAnswer(PracticeSession session, int selectedIndex, bool isCorrect)
        {
            QuestionData question = session.CurrentQuestion;
            for (int index = 0; index < _choiceButtons.Length; index++)
            {
                _choiceButtons[index].interactable = false;
                if (index == question.correctIndex)
                {
                    _choiceViews[index].ShowCorrect();
                }
                else if (index == selectedIndex)
                {
                    _choiceViews[index].ShowWrong();
                }
                else
                {
                    _choiceViews[index].ShowDimmed();
                }
            }

            ShowScore(session);
            SetFeedbackVisible(true);
            _ui.AddPanel("FeedbackCardFace").color =
                isCorrect ? UiPalette.CorrectFace : UiPalette.WrongFace;
            _feedbackText.text = isCorrect ? "正解！" : "不正解";
            _feedbackText.color = isCorrect ? UiPalette.CorrectText : UiPalette.WrongText;
            _expText.text = isCorrect
                ? "EXP +" + ProgressService.PRACTICE_CORRECT_EXP
                : "復習の対象に入りました";
            _explanationText.text =
                (isCorrect
                    ? ""
                    : "正解: " + (question.correctIndex + 1) + ". " +
                        question.choices[question.correctIndex] + "\n") +
                "解説: " + question.explanation;
            _nextButton.GetComponentInChildren<TextMeshProUGUI>(true).text =
                session.IsFinished ? "結果を見る" : "次の問題へ";
        }

        /// <summary>保存できなかったことを、スクロールできる解説欄の先頭へ表示します。</summary>
        public void ShowSaveFailure(string message)
        {
            _explanationText.text =
                "学習記録の保存に失敗しました: " + message + "\n\n" + _explanationText.text;
        }

        /// <summary>答えた分が残ることを添えて、終える確認を表示します。</summary>
        public void ShowConfirmation(int answeredCount)
        {
            SetActive(ConfirmationElements, true);
            _ui.AddLabel(
                "BattleAbortDescription",
                answeredCount == 0
                    ? "まだ1問も答えていません。"
                    : "答えた" + answeredCount + "問は記録済みです。");
            _ui.Get<Button>("BattleAbortYesButton")
                .GetComponentInChildren<TextMeshProUGUI>(true).text =
                answeredCount == 0 ? "ホームへ戻る" : "終えて結果を見る";
        }

        /// <summary>終える確認を閉じます。</summary>
        public void HideConfirmation()
        {
            SetActive(ConfirmationElements, false);
        }

        /// <summary>ここまでの正解数と、全体のうち答えた割合を表示します。</summary>
        private void ShowScore(PracticeSession session)
        {
            _scoreText.text = "正解 " + session.CorrectCount + " / " + session.AnsweredCount + " 問";
            _progressGauge.AnimateValue(session.AnsweredCount, session.Questions.Count);
        }

        /// <summary>回答前はマスコット、回答後は解説と次へ進むボタンを表示します。</summary>
        private void SetFeedbackVisible(bool isVisible)
        {
            SetActive(
                new[] { "FeedbackCard", "BattleFeedback", "BattleDamageDetail", "Explanation", "PracticeNextButton" },
                isVisible);
            SetActive(new[] { "PracticeStage" }, !isVisible);
        }

        /// <summary>名前で指定した部品の表示をまとめて切り替えます。</summary>
        private void SetActive(string[] names, bool isActive)
        {
            for (int index = 0; index < names.Length; index++)
            {
                _ui.Get<RectTransform>(names[index]).gameObject.SetActive(isActive);
            }
        }
    }
}
