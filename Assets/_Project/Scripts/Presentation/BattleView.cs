using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StudyRPG.Presentation
{
    /// <summary>バトル画面のテキスト、選択肢、中断確認を生成し表示します。</summary>
    internal sealed class BattleView
    {
        private readonly TextMeshProUGUI _progressText;
        private readonly TextMeshProUGUI _playerHpText;
        private readonly TextMeshProUGUI _enemyHpText;
        private readonly TextMeshProUGUI _questionText;
        private readonly TextMeshProUGUI _feedbackText;
        private readonly TextMeshProUGUI _explanationText;
        private readonly Button _backButton;
        private readonly Button _nextButton;
        private readonly Button _finishButton;
        private readonly Button _abortYesButton;
        private readonly Button _abortNoButton;
        private readonly Image _abortPanel;
        private readonly TextMeshProUGUI[] _confirmLabels;
        private readonly Button[] _choiceButtons;
        private bool _nextButtonWasVisible;
        private bool _finishButtonWasVisible;

        private BattleView(
            TextMeshProUGUI progressText,
            TextMeshProUGUI playerHpText,
            TextMeshProUGUI enemyHpText,
            TextMeshProUGUI questionText,
            TextMeshProUGUI feedbackText,
            TextMeshProUGUI explanationText,
            Button backButton,
            Button nextButton,
            Button finishButton,
            Button abortYesButton,
            Button abortNoButton,
            Image abortPanel,
            TextMeshProUGUI[] confirmLabels,
            Button[] choiceButtons)
        {
            _progressText = progressText;
            _playerHpText = playerHpText;
            _enemyHpText = enemyHpText;
            _questionText = questionText;
            _feedbackText = feedbackText;
            _explanationText = explanationText;
            _backButton = backButton;
            _nextButton = nextButton;
            _finishButton = finishButton;
            _abortYesButton = abortYesButton;
            _abortNoButton = abortNoButton;
            _abortPanel = abortPanel;
            _confirmLabels = confirmLabels;
            _choiceButtons = choiceButtons;
        }

        /// <summary>バトル画面の共通レイアウトを生成します。</summary>
        public static BattleView Create(
            string battleTitle,
            Sprite battleBackground,
            Action onBack,
            Action onNext,
            Action onFinish,
            Action<int> onChoiceSelected,
            Action onAbortConfirmed,
            Action onAbortCancelled)
        {
            ScreenUiBuilder ui = ScreenUiBuilder.Create(
                "BattleCanvas",
                GameFlowRuntime.JapaneseFont);
            ui.SetBackgroundSprite(
                battleBackground,
                new Color(0.82f, 0.9f, 0.96f, 1f));

            ui.AddPanel("BattleHeaderCard", 0.8f, 960f, 330f, Color.white);
            ui.AddLabel(battleTitle, 0.94f, 90f, 46);
            TextMeshProUGUI progressText = ui.AddLabel("問題 1 / 1", 0.86f, 60f, 34);
            TextMeshProUGUI playerHpText = ui.AddLabel("味方 HP 100", 0.79f, 58f, 34);
            TextMeshProUGUI enemyHpText = ui.AddLabel("敵 HP 100", 0.73f, 58f, 34);
            ui.AddPanel("QuestionCard", 0.58f, 1010f, 410f, Color.white);
            TextMeshProUGUI questionText = ui.AddScrollableLabel("Problem", 0.48f, 0.68f, 38);

            ui.AddPanel("FeedbackCard", 0.425f, 960f, 160f, Color.white);
            TextMeshProUGUI feedbackText = ui.AddLabel("", 0.45f, 60f, 34);
            feedbackText.color = new Color(0.16f, 0.2f, 0.31f, 1f);
            TextMeshProUGUI explanationText = ui.AddScrollableLabel("Explanation", 0.38f, 0.42f, 30);

            Button[] choiceButtons = new Button[4];
            float[] choiceAnchors = { 0.34f, 0.268f, 0.196f, 0.124f };
            for (int index = 0; index < choiceButtons.Length; index++)
            {
                int choiceIndex = index;
                choiceButtons[index] = ui.AddButton(
                    "",
                    choiceAnchors[index],
                    132f,
                    delegate
                    {
                        if (choiceButtons[choiceIndex].interactable)
                        {
                            onChoiceSelected(choiceIndex);
                        }
                    });
            }

            Button nextButton = ui.AddButton("次の問題へ", 0.04f, 132f, onNext);
            nextButton.gameObject.SetActive(false);

            Button finishButton = ui.AddButton("戦闘結果を確認", 0.04f, 132f, onFinish);
            finishButton.gameObject.SetActive(false);

            Button backButton = ui.AddButton("バトルを中断", 0.04f, 132f, onBack);

            Image abortPanel = ui.AddPanel(
                "AbortConfirmationCard",
                0.5f,
                1010f,
                1700f,
                new Color(1f, 1f, 1f, 0.98f));
            abortPanel.raycastTarget = true;
            abortPanel.gameObject.SetActive(false);
            TextMeshProUGUI confirmTitle = ui.AddLabel("バトルを中断しますか？", 0.63f, 160f, 44);
            TextMeshProUGUI confirmDescription =
                ui.AddLabel("中断した戦闘の進捗は記録されません。", 0.52f, 100f, 32);
            Button abortYesButton =
                ui.AddButton("中断して単元選択へ", 0.42f, 132f, onAbortConfirmed);
            Button abortNoButton =
                ui.AddButton("バトルに戻る", 0.31f, 132f, onAbortCancelled);

            confirmTitle.gameObject.SetActive(false);
            confirmDescription.gameObject.SetActive(false);
            abortYesButton.gameObject.SetActive(false);
            abortNoButton.gameObject.SetActive(false);

            TextMeshProUGUI[] confirmLabels =
                { confirmTitle, confirmDescription };
            return new BattleView(
                progressText,
                playerHpText,
                enemyHpText,
                questionText,
                feedbackText,
                explanationText,
                backButton,
                nextButton,
                finishButton,
                abortYesButton,
                abortNoButton,
                abortPanel,
                confirmLabels,
                choiceButtons);
        }

        /// <summary>現在の問題文、進行状況、選択肢を表示します。</summary>
        public void ShowQuestion(
            string questionText,
            string[] choices,
            int questionNumber,
            int questionCount,
            int playerHp,
            int enemyHp)
        {
            _progressText.text = "問題 " + (questionNumber + 1) + " / " + questionCount;
            _playerHpText.text = "味方 HP " + playerHp;
            _enemyHpText.text = "敵 HP " + enemyHp;
            _questionText.text = questionText;
            _feedbackText.text = "";
            _feedbackText.color = new Color(0.16f, 0.2f, 0.31f, 1f);
            _explanationText.text = "";
            _nextButton.gameObject.SetActive(false);
            _finishButton.gameObject.SetActive(false);
            _backButton.gameObject.SetActive(true);

            for (int index = 0; index < _choiceButtons.Length; index++)
            {
                string choiceText = index < choices.Length ? choices[index] : "";
                TextMeshProUGUI label = _choiceButtons[index].GetComponentInChildren<TextMeshProUGUI>();
                label.text = (index + 1) + ". " + choiceText;
                _choiceButtons[index].gameObject.SetActive(index < choices.Length);
                _choiceButtons[index].interactable = true;
            }
        }

        /// <summary>回答確定後は全選択肢を無効化し、正誤と解説を表示します。</summary>
        public void ShowAnswerFeedback(
            bool isCorrect,
            string explanation,
            int playerHp,
            int enemyHp)
        {
            SetChoicesInteractable(false);
            _backButton.gameObject.SetActive(false);
            _playerHpText.text = "味方 HP " + playerHp;
            _enemyHpText.text = "敵 HP " + enemyHp;
            _feedbackText.text = isCorrect ? "正解！弱点ヒット！" : "不正解！味方がダメージ！";
            _feedbackText.color = isCorrect
                ? new Color(0.12f, 0.48f, 0.25f)
                : new Color(0.68f, 0.17f, 0.2f);
            _explanationText.text = "解説\n" + explanation;
            _nextButton.gameObject.SetActive(true);
        }

        /// <summary>最後の回答では次問ボタンを隠して終了ボタンへ切り替えます。</summary>
        public void ShowBattleFinished(bool isVictory, int correctCount)
        {
            SetChoicesInteractable(false);
            _backButton.gameObject.SetActive(false);
            _nextButton.gameObject.SetActive(false);
            _finishButton.gameObject.SetActive(true);
            _feedbackText.text = isVictory
                ? "勝利！正解 " + correctCount + " 問"
                : "敗北！正解 " + correctCount + " 問";
            _feedbackText.color = isVictory
                ? new Color(0.12f, 0.48f, 0.25f)
                : new Color(0.68f, 0.17f, 0.2f);
        }

        /// <summary>学習日付の保存失敗を回答結果と併せて表示します。</summary>
        public void ShowSaveFailure(string message)
        {
            _feedbackText.text += "\n学習記録の保存に失敗しました: " + message;
            _feedbackText.color = new Color(0.68f, 0.17f, 0.2f);
        }

        /// <summary>戻る操作に確認パネルを表示します。</summary>
        public void ShowAbortConfirmation()
        {
            _nextButtonWasVisible = _nextButton.gameObject.activeSelf;
            _finishButtonWasVisible = _finishButton.gameObject.activeSelf;
            SetChoicesInteractable(false);
            _backButton.gameObject.SetActive(false);
            _nextButton.gameObject.SetActive(false);
            _finishButton.gameObject.SetActive(false);
            _abortPanel.gameObject.SetActive(true);
            for (int index = 0; index < _confirmLabels.Length; index++)
            {
                _confirmLabels[index].gameObject.SetActive(true);
            }
            _abortYesButton.gameObject.SetActive(true);
            _abortNoButton.gameObject.SetActive(true);
        }

        /// <summary>中断確認を閉じてバトル操作を再表示します。</summary>
        public void HideAbortConfirmation(bool choicesShouldBeInteractable)
        {
            _backButton.gameObject.SetActive(choicesShouldBeInteractable);
            for (int index = 0; index < _confirmLabels.Length; index++)
            {
                _confirmLabels[index].gameObject.SetActive(false);
            }
            _abortYesButton.gameObject.SetActive(false);
            _abortNoButton.gameObject.SetActive(false);
            _abortPanel.gameObject.SetActive(false);
            _nextButton.gameObject.SetActive(_nextButtonWasVisible);
            _finishButton.gameObject.SetActive(_finishButtonWasVisible);
            SetChoicesInteractable(choicesShouldBeInteractable);
        }

        private void SetChoicesInteractable(bool isInteractable)
        {
            for (int index = 0; index < _choiceButtons.Length; index++)
            {
                if (_choiceButtons[index].gameObject.activeSelf)
                {
                    _choiceButtons[index].interactable = isInteractable;
                }
            }
        }
    }
}
