using System;
using System.Collections.Generic;
using StudyRPG.Application;
using StudyRPG.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StudyRPG.Presentation
{
    /// <summary>バトル画面のテキスト、選択肢、中断確認を生成し表示します。</summary>
    internal sealed class BattleView
    {
        private readonly TextMeshProUGUI _titleText;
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
        private readonly UiChoiceButton[] _choiceViews;
        private readonly UiGauge _playerHpGauge;
        private readonly UiGauge _enemyHpGauge;
        private readonly int _playerMaxHp;
        private readonly int _enemyMaxHp;
        private readonly GameObject _stage;
        private readonly UiRivalThinking _rivalThinking;
        private readonly UiBattleTactics _tactics;
        private readonly TextMeshProUGUI _damageText;
        private readonly GameObject _feedbackCard;
        private readonly GameObject _explanationScroll;
        private readonly Image _feedbackFace;
        private ScreenUiBuilder _ui;
        private bool _nextButtonWasVisible;
        private bool _finishButtonWasVisible;

        private BattleView(
            TextMeshProUGUI titleText,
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
            Button[] choiceButtons,
            UiChoiceButton[] choiceViews,
            UiGauge playerHpGauge,
            UiGauge enemyHpGauge,
            int playerMaxHp,
            int enemyMaxHp,
            GameObject stage,
            UiRivalThinking rivalThinking,
            UiBattleTactics tactics,
            TextMeshProUGUI damageText,
            GameObject feedbackCard,
            GameObject explanationScroll,
            Image feedbackFace)
        {
            _titleText = titleText;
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
            _choiceViews = choiceViews;
            _playerHpGauge = playerHpGauge;
            _enemyHpGauge = enemyHpGauge;
            _playerMaxHp = playerMaxHp;
            _enemyMaxHp = enemyMaxHp;
            _stage = stage;
            _rivalThinking = rivalThinking;
            _tactics = tactics;
            _damageText = damageText;
            _feedbackCard = feedbackCard;
            _explanationScroll = explanationScroll;
            _feedbackFace = feedbackFace;
        }

        /// <summary>バトル画面の共通レイアウトを生成します。</summary>
        public static BattleView Create(
            string battleTitle,
            Sprite battleBackground,
            ScreenUiPrefab screenPrefab,
            Action onBack,
            Action onNext,
            Action onFinish,
            Action<int> onChoiceSelected,
            Action<BattleTactic> onTacticSelected,
            string abortConfirmLabel,
            Action onAbortConfirmed,
            Action onAbortCancelled,
            int playerMaxHp,
            int enemyMaxHp)
        {
            ScreenUiBuilder ui = ScreenUiBuilder.Create(
                "BattleCanvas",
                GameFlowRuntime.JapaneseFont,
                screenPrefab);
            ui.SetBackgroundSprite("back_ground_b.png", battleBackground);

            ui.AddPanel("BattleHeaderCard");
            TextMeshProUGUI titleText = ui.AddLabel("BattleTitle", battleTitle);
            TextMeshProUGUI progressText = ui.AddLabel("BattleProgress", "問題 1 / 1");
            TextMeshProUGUI playerHpText = ui.AddLabel("BattlePlayerHp", "あなた HP 100");
            TextMeshProUGUI enemyHpText = ui.AddLabel("BattleEnemyHp", "ライバル HP 100");
            ui.AddPanel("QuestionCard");
            TextMeshProUGUI questionText = ui.AddScrollableLabel("Problem", "");

            GameObject stage = ui.Get<RectTransform>("BattleStage").gameObject;
            UiBattleTactics tactics = ui.Get<UiBattleTactics>("BattleStage");
            tactics.Bind(onTacticSelected);
            GameObject feedbackCard = ui.AddPanel("FeedbackCard").gameObject;
            Image feedbackFace = ui.AddPanel("FeedbackCardFace");
            TextMeshProUGUI feedbackText = ui.AddLabel("BattleFeedback", "");
            TextMeshProUGUI damageText = ui.AddLabel("BattleDamageDetail", "");
            TextMeshProUGUI explanationText = ui.AddScrollableLabel("Explanation", "");

            Button[] choiceButtons = new Button[QuestionCsvSchema.CHOICE_COUNT];
            UiChoiceButton[] choiceViews = new UiChoiceButton[choiceButtons.Length];
            for (int index = 0; index < choiceButtons.Length; index++)
            {
                int choiceIndex = index;
                choiceButtons[index] = ui.AddButton(
                    "BattleChoice" + index,
                    "",
                    delegate
                    {
                        if (choiceButtons[choiceIndex].interactable)
                        {
                            onChoiceSelected(choiceIndex);
                        }
                    });
                choiceViews[index] = ui.Get<UiChoiceButton>("BattleChoice" + index);
            }

            Button nextButton = ui.AddButton("BattleNextButton", "次の問題へ", onNext);
            nextButton.gameObject.SetActive(false);

            Button finishButton = ui.AddButton(
                "BattleFinishButton",
                "戦闘結果を確認",
                onFinish);
            finishButton.gameObject.SetActive(false);

            Button backButton = ui.AddButton("BattleBackButton", "バトルを中断", onBack);

            Image abortPanel = ui.AddPanel("AbortConfirmationCard");
            abortPanel.raycastTarget = true;
            abortPanel.gameObject.SetActive(false);
            TextMeshProUGUI confirmTitle = ui.AddLabel(
                "BattleAbortTitle",
                "バトルを中断しますか？");
            TextMeshProUGUI confirmDescription =
                ui.AddLabel(
                    "BattleAbortDescription",
                    "中断した戦闘の進捗は記録されません。");
            Button abortYesButton = ui.AddButton(
                "BattleAbortYesButton",
                abortConfirmLabel,
                onAbortConfirmed);
            Button abortNoButton = ui.AddButton(
                "BattleAbortNoButton",
                "バトルに戻る",
                onAbortCancelled);

            confirmTitle.gameObject.SetActive(false);
            confirmDescription.gameObject.SetActive(false);
            abortYesButton.gameObject.SetActive(false);
            abortNoButton.gameObject.SetActive(false);

            TextMeshProUGUI[] confirmLabels =
                { confirmTitle, confirmDescription };
            // 開始時は満タンから表示し、Prefabの仮の長さから伸びる動きを見せない。
            UiGauge playerHpGauge = ui.Get<UiGauge>("BattlePlayerHpGauge");
            UiGauge enemyHpGauge = ui.Get<UiGauge>("BattleEnemyHpGauge");
            playerHpGauge.SetValue(playerMaxHp, playerMaxHp);
            enemyHpGauge.SetValue(enemyMaxHp, enemyMaxHp);
            BattleView view = new BattleView(
                titleText,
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
                choiceButtons,
                choiceViews,
                playerHpGauge,
                enemyHpGauge,
                playerMaxHp,
                enemyMaxHp,
                stage,
                ui.Get<UiRivalThinking>("RivalStateCard"),
                tactics,
                damageText,
                feedbackCard,
                ui.Get<ScrollRect>("Explanation").gameObject,
                feedbackFace);
            view._ui = ui;
            return view;
        }

        /// <summary>案内と「あそび方」を同じ画面へ結び付けるための、UIの組み立て役を取得します。</summary>
        public ScreenUiBuilder Ui
        {
            get { return _ui; }
        }

        /// <summary>対戦の案内で示す場所にある部品を返します。</summary>
        public RectTransform[] GetGuideTargets(GuideTarget target)
        {
            switch (target)
            {
                case GuideTarget.Choices:
                    return Array.ConvertAll(
                        _choiceButtons,
                        delegate(Button button) { return (RectTransform)button.transform; });
                case GuideTarget.Hp:
                    return new[] { _ui.Get<RectTransform>("BattleHeaderCard") };
                case GuideTarget.PlayerState:
                    return new[] { _ui.Get<RectTransform>("PlayerStateCard") };
                case GuideTarget.RivalState:
                    return new[] { _ui.Get<RectTransform>("RivalStateCard") };
                case GuideTarget.Guard:
                    return new[] { _ui.Get<RectTransform>("TacticButton1") };
                case GuideTarget.Bold:
                    return new[] { _ui.Get<RectTransform>("TacticButton2") };
                default:
                    throw new ArgumentOutOfRangeException(nameof(target));
            }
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
            ShowHp(playerHp, enemyHp);
            SetFeedbackVisible(false);
            _rivalThinking.Restart();
            _questionText.text = questionText;
            _feedbackText.text = "";
            _explanationText.text = "";
            _nextButton.gameObject.SetActive(false);
            _finishButton.gameObject.SetActive(false);
            _backButton.gameObject.SetActive(true);

            for (int index = 0; index < _choiceButtons.Length; index++)
            {
                string choiceText = index < choices.Length ? choices[index] : "";
                _choiceViews[index].ShowChoice(choiceText);
                _choiceButtons[index].gameObject.SetActive(index < choices.Length);
                _choiceButtons[index].interactable = true;
            }
        }

        /// <summary>問題ごとに変わる見出しを表示します。</summary>
        public void ShowTitle(string title)
        {
            _titleText.text = title;
        }

        /// <summary>連続正解、必殺技のゲージ、選んでいる作戦を表示します。</summary>
        public void ShowTactics(BattleSession session)
        {
            _tactics.Show(session);
        }

        /// <summary>回答確定後は全選択肢を無効化し、ライバルの答え、ダメージの内訳、解説、誤答時は正解の選択肢も表示します。</summary>
        public void ShowAnswerFeedback(
            BattleAnswerResult answer,
            string[] choices,
            int correctIndex,
            int selectedIndex,
            string explanation)
        {
            bool isCorrect = answer.IsCorrect;
            SetChoicesInteractable(false);
            _backButton.gameObject.SetActive(false);
            ShowHp(answer.PlayerHp, answer.EnemyHp);
            ShowChoiceResults(correctIndex, selectedIndex);
            _choiceViews[answer.RivalChoiceIndex].ShowRivalAnswer();
            SetFeedbackVisible(true);
            _feedbackFace.color = isCorrect ? UiPalette.CorrectFace : UiPalette.WrongFace;
            _feedbackText.text = GetFeedbackTitle(isCorrect, answer.IsRivalCorrect);
            _damageText.text = GetDamageDetail(answer);
            _feedbackText.color = isCorrect
                ? new Color(0.12f, 0.48f, 0.25f)
                : new Color(0.68f, 0.17f, 0.2f);
            string correctAnswer = isCorrect
                ? ""
                : "正解: " + (correctIndex + 1) + ". " + choices[correctIndex] + "\n";
            _explanationText.text = correctAnswer + "解説: " + explanation;
            _nextButton.gameObject.SetActive(true);
        }

        /// <summary>自分とライバルの正誤の組み合わせを、短い見出しにします。</summary>
        private static string GetFeedbackTitle(bool isCorrect, bool isRivalCorrect)
        {
            if (isCorrect)
            {
                return isRivalCorrect ? "正解！ライバルも正解" : "正解！あなただけ正解";
            }

            return isRivalCorrect ? "不正解！ライバルは正解" : "不正解！ライバルも不正解";
        }

        /// <summary>どちらが何ダメージを受けたかと、増えた理由を文にします。</summary>
        private static string GetDamageDetail(BattleAnswerResult answer)
        {
            if (answer.Tactic == BattleTactic.Guard)
            {
                return "まもりで、どちらもダメージなし";
            }

            if (answer.DamageToRival > 0)
            {
                return "ライバルに " + answer.DamageToRival + " ダメージ" +
                    GetDamageReasons(
                        answer.ComboBonus,
                        answer.Tactic == BattleTactic.Special,
                        answer.Tactic == BattleTactic.Bold);
            }

            if (answer.DamageToPlayer > 0)
            {
                return "あなたに " + answer.DamageToPlayer + " ダメージ" +
                    GetDamageReasons(
                        answer.RivalComboBonus,
                        answer.IsRivalCorrect && answer.IsRivalSpecialUsed,
                        answer.Tactic == BattleTactic.Bold);
            }

            return answer.IsRivalSpecialUsed
                ? "ライバルの必殺技は外れ、ダメージなし"
                : "どちらもダメージなし";
        }

        /// <summary>コンボ、必殺技、強気のうち、ダメージを増やしたものをかっこ書きにします。</summary>
        private static string GetDamageReasons(int comboBonus, bool isSpecial, bool isBold)
        {
            List<string> reasons = new List<string>();
            if (comboBonus > 0)
            {
                reasons.Add("コンボ+" + comboBonus);
            }

            if (isSpecial)
            {
                reasons.Add("必殺技");
            }

            if (isBold)
            {
                reasons.Add("強気");
            }

            return reasons.Count == 0 ? "" : "（" + string.Join("・", reasons) + "）";
        }

        /// <summary>HPを数字とゲージの両方で表示し、ゲージは短く動かします。</summary>
        private void ShowHp(int playerHp, int enemyHp)
        {
            _playerHpText.text = "あなた HP " + playerHp;
            _enemyHpText.text = "ライバル HP " + enemyHp;
            _playerHpGauge.AnimateValue(playerHp, _playerMaxHp);
            _enemyHpGauge.AnimateValue(enemyHp, _enemyMaxHp);
        }

        /// <summary>正解、誤って選んだ答え、それ以外を選択肢ごとに見分けられるようにします。</summary>
        private void ShowChoiceResults(int correctIndex, int selectedIndex)
        {
            for (int index = 0; index < _choiceViews.Length; index++)
            {
                if (index == correctIndex)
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
        }

        /// <summary>回答前はマスコット、回答後は解説カードを同じ場所に表示します。</summary>
        private void SetFeedbackVisible(bool isVisible)
        {
            _feedbackCard.SetActive(isVisible);
            _explanationScroll.SetActive(isVisible);
            _damageText.gameObject.SetActive(isVisible);
            _stage.SetActive(!isVisible);
        }

        /// <summary>最後の回答では次問ボタンを隠して終了ボタンへ切り替え、勝敗とダメージの内訳を表示します。</summary>
        public void ShowBattleFinished(BattleResult result)
        {
            SetChoicesInteractable(false);
            _backButton.gameObject.SetActive(false);
            _nextButton.gameObject.SetActive(false);
            _finishButton.gameObject.SetActive(true);
            string outcome = result.isVictory ? "勝利！" : result.isDraw ? "引き分け！" : "敗北！";
            _feedbackText.text = outcome + "　" + _feedbackText.text;
            _feedbackText.color = result.isVictory
                ? new Color(0.12f, 0.48f, 0.25f)
                : result.isDraw ? UiPalette.Ink : new Color(0.68f, 0.17f, 0.2f);
        }

        /// <summary>1行分の正誤表示に重ならないよう、学習日付の保存失敗をスクロールできる解説欄の先頭へ表示します。</summary>
        public void ShowSaveFailure(string message)
        {
            _explanationText.text =
                "学習記録の保存に失敗しました: " + message + "\n\n" + _explanationText.text;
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
