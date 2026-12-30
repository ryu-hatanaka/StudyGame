using System;
using System.Collections.Generic;
using StudyRPG.Application;
using StudyRPG.Domain;
using StudyRPG.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StudyRPG.Presentation
{
    /// <summary>戦闘結果を保存済み進捗へ反映し、リザルトと誤答解説を表示します。</summary>
    public sealed class ResultPresenter : MonoBehaviour
    {
        public const string BATTLE_SCENE_NAME = "Battle";
        public const string UNIT_SELECT_SCENE_NAME = "UnitSelect";
        public const string HOME_SCENE_NAME = "Home";

        private const float CENTERED_HOME_BUTTON_LEFT = 296f;

        // 1つの文章欄に表示できる文字数には上限があるため、全問の練習では先頭だけを載せる。
        private const int MAX_REVIEW_COUNT = 40;

        [SerializeField] private Sprite _resultBackground;
        [SerializeField] private ScreenUiPrefab _screenPrefab;

        private TextMeshProUGUI _statusText;
        private string _saveFailureDetail = "";

        /// <summary>一度だけ進捗へ反映し、再戦・単元選択・Homeへ遷移できるUIを構築します。</summary>
        private void Start()
        {
            if (!GameFlowRuntime.IsInitialized)
            {
                SceneNavigator.Load(GameFlowScreenPresenter.BOOTSTRAP_SCENE_NAME);
                return;
            }

            PracticeRun practiceRun = GameFlowRuntime.FinishedPractice;
            if (practiceRun != null)
            {
                BuildPracticeResult(practiceRun);
                return;
            }

            BattleResult battleResult = GameFlowRuntime.PendingBattleResult;
            if (battleResult == null)
            {
                SceneNavigator.Load(UNIT_SELECT_SCENE_NAME);
                return;
            }

            ScreenUiBuilder ui = ScreenUiBuilder.Create(
                "ResultCanvas",
                GameFlowRuntime.JapaneseFont,
                _screenPrefab);
            ui.SetBackgroundSprite("back_ground_a.png", _resultBackground);

            ui.AddPanel("ResultTitleCard");
            ui.Get<RectTransform>("ResultVictoryMascot").gameObject.SetActive(
                battleResult.isVictory);
            ui.Get<RectTransform>("ResultDefeatMascot").gameObject.SetActive(
                !battleResult.isVictory);
            TextMeshProUGUI title = ui.AddLabel(
                "ResultTitle",
                battleResult.isVictory ? "勝利" : battleResult.isDraw ? "引き分け" : "敗北");
            title.color = battleResult.isVictory
                ? new Color(0.12f, 0.48f, 0.25f, 1f)
                : battleResult.isDraw
                    ? UiPalette.Ink
                    : new Color(0.68f, 0.17f, 0.2f, 1f);
            ui.AddPanel("ResultSummaryCard");
            int answeredCount = battleResult.answeredQuestionIds == null
                ? 0
                : battleResult.answeredQuestionIds.Length;
            ui.AddLabel(
                "ResultCorrectCount",
                "あなた " + battleResult.correctCount + " / " + answeredCount +
                "　ライバル " + battleResult.rivalCorrectCount + " / " + answeredCount);
            ui.AddLabel(
                "ResultBattleMode",
                "正解数　" + GetQuestionSourceName(battleResult) +
                "（" + UiStrengthSelector.GetDisplayName(
                    GameFlowRuntime.CurrentRivalStrength) + "）");

            GameObject statusCard = ui.AddPanel("ResultStatusCard").gameObject;
            _statusText = ui.AddLabel("ResultStatus", "");
            TextMeshProUGUI gainedExpLabel = ui.AddLabel("ResultGainedExp", "");
            TextMeshProUGUI levelLabel = ui.AddLabel("ResultLevel", "");
            TextMeshProUGUI levelUpLabel = ui.AddLabel("ResultLevelUp", "");
            gainedExpLabel.gameObject.SetActive(false);
            levelLabel.gameObject.SetActive(false);
            UiGauge expGauge = ui.Get<UiGauge>("ResultExpGauge");
            GameObject levelUpBadge = ui.AddPanel("ResultLevelUpBadge").gameObject;
            levelUpLabel.gameObject.SetActive(false);
            levelUpBadge.SetActive(false);
            expGauge.gameObject.SetActive(false);
            IReadOnlyList<BadgeStatus> newBadges;
            ProgressApplyResult applyResult = ApplyProgress(battleResult, out newBadges);
            ShowNewBadges(ui, newBadges);
            GameAudio.EnterResult(
                SoundRules.GetBattleResultSounds(
                    battleResult,
                    applyResult != null && applyResult.LevelResult.LevelUps > 0,
                    newBadges.Count > 0),
                MusicId.Home);
            statusCard.SetActive(applyResult == null);
            if (applyResult != null)
            {
                expGauge.gameObject.SetActive(true);
                expGauge.SetValue(
                    applyResult.LevelResult.Exp,
                    LevelProgression.GetRequiredExp(applyResult.LevelResult.Level));
                gainedExpLabel.text = "獲得EXP " + applyResult.GainedExp;
                gainedExpLabel.gameObject.SetActive(true);
                levelLabel.text =
                    "レベル " + applyResult.LevelResult.Level +
                    "　EXP " + applyResult.LevelResult.Exp +
                    " / " + LevelProgression.GetRequiredExp(applyResult.LevelResult.Level);
                levelLabel.gameObject.SetActive(true);
                if (applyResult.LevelResult.LevelUps > 0)
                {
                    levelUpLabel.text =
                        "レベルアップ！ +" + applyResult.LevelResult.LevelUps;
                    levelUpLabel.gameObject.SetActive(true);
                    levelUpBadge.SetActive(true);
                }
            }

            TextMeshProUGUI explanationLabel =
                ui.AddScrollableLabel(
                    "IncorrectReview",
                    _saveFailureDetail + BuildIncorrectAnswerReview(battleResult.incorrectQuestionIds));
            explanationLabel.gameObject.SetActive(true);

            ui.AddButton("ResultRetryButton", "もう一度バトル", RetryBattle);
            Button unitSelectButton =
                ui.AddButton("ResultUnitSelectButton", "単元選択へ", OpenUnitSelect);
            RectTransform homeButton =
                (RectTransform)ui.AddButton("ResultHomeButton", "ホームへ", OpenHome).transform;
            if (battleResult.battleMode == BattleMode.Random)
            {
                // ランダム出題は単元を選ばないため、戻り先をホームだけにして中央へ置く。
                unitSelectButton.gameObject.SetActive(false);
                homeButton.anchoredPosition =
                    new Vector2(CENTERED_HOME_BUTTON_LEFT, homeButton.anchoredPosition.y);
            }
        }

        /// <summary>練習の正解数、正答率、EXP、間違えた問題と、解き直しの操作を表示します。進捗は回答ごとに保存済みです。</summary>
        private void BuildPracticeResult(PracticeRun practiceRun)
        {
            GameAudio.EnterSilence();
            PracticeSession session = practiceRun.Session;
            PlayerProgress player = GameFlowRuntime.SaveData.player;
            long requiredExp = LevelProgression.GetRequiredExp(player.level);
            ScreenUiBuilder ui = ScreenUiBuilder.Create(
                "ResultCanvas",
                GameFlowRuntime.JapaneseFont,
                _screenPrefab);
            ui.SetBackgroundSprite("back_ground_a.png", _resultBackground);
            ui.Get<RectTransform>("ResultVictoryMascot").gameObject.SetActive(true);
            ui.Get<RectTransform>("ResultDefeatMascot").gameObject.SetActive(false);
            ui.AddLabel("ResultTitle", "練習おわり");
            ui.AddLabel(
                "ResultCorrectCount",
                "正解 " + session.CorrectCount + " / " + session.AnsweredCount +
                "　正答率 " + session.CorrectPercentage + "%");
            ui.AddLabel(
                "ResultBattleMode",
                "練習　" + GameFlowRuntime.PracticeRequest.GetDisplayName(GameFlowRuntime.Catalog));
            ui.AddPanel("ResultStatusCard").gameObject.SetActive(false);
            ui.AddLabel("ResultStatus", "");
            ui.AddLabel("ResultGainedExp", "獲得EXP " + practiceRun.GainedExp);
            ui.AddLabel(
                "ResultLevel",
                "レベル " + player.level + "　EXP " + player.exp + " / " + requiredExp);
            ui.Get<UiGauge>("ResultExpGauge").SetValue(player.exp, requiredExp);
            bool hasLevelUp = practiceRun.LevelUps > 0;
            ui.AddPanel("ResultLevelUpBadge").gameObject.SetActive(hasLevelUp);
            ui.AddLabel("ResultLevelUp", "レベルアップ！ +" + practiceRun.LevelUps)
                .gameObject.SetActive(hasLevelUp);
            ShowNewBadges(ui, practiceRun.NewBadges);
            ui.AddScrollableLabel(
                "IncorrectReview",
                BuildIncorrectAnswerReview(session.IncorrectQuestionIds));

            int incorrectCount = session.IncorrectQuestionIds.Count;
            ui.AddButton(
                "ResultRetryButton",
                incorrectCount == 0
                    ? "間違えた問題はありません"
                    : "間違えた問題だけもう一度（" + incorrectCount + "問）",
                delegate
                {
                    StartPractice(GameFlowRuntime.PracticeRequest.CreateRetry(
                        session.IncorrectQuestionIds));
                }).interactable = incorrectCount > 0;
            ui.AddButton(
                "ResultUnitSelectButton",
                "同じ範囲をもう一度",
                delegate { StartPractice(GameFlowRuntime.PracticeRequest); });
            ui.AddButton("ResultHomeButton", "ホームへ", OpenHome);
        }

        /// <summary>指定した範囲で練習を始めます。</summary>
        private static void StartPractice(PracticeRequest request)
        {
            GameFlowRuntime.SetPractice(request);
            SceneNavigator.Load(BATTLE_SCENE_NAME);
        }

        /// <summary>新しく獲得したバッジがあれば、最初の1つと残りの数を短く知らせます。</summary>
        private static void ShowNewBadges(
            ScreenUiBuilder ui,
            IReadOnlyList<BadgeStatus> newBadges)
        {
            GameObject card = ui.AddPanel("ResultBadgeCard").gameObject;
            card.SetActive(newBadges.Count > 0);
            if (newBadges.Count == 0)
            {
                return;
            }

            ui.AddPanel("ResultBadgePicture").sprite =
                ui.Get<UiBadgeIcons>("ResultBadgeCard").GetIcon(newBadges[0]);
            ui.AddLabel("ResultBadgeCaption", "バッジ獲得！");
            ui.AddLabel(
                "ResultBadgeName",
                newBadges[0].Name +
                (newBadges.Count == 1 ? "" : "\nほか" + (newBadges.Count - 1) + "個"));
        }

        /// <summary>どこから出題したかを、モードに合わせて返します。</summary>
        private static string GetQuestionSourceName(BattleResult battleResult)
        {
            if (battleResult.battleMode == BattleMode.Review)
            {
                return "復習問題";
            }

            if (battleResult.battleMode == BattleMode.Random)
            {
                SubjectDefinition subject;
                return "ランダム出題 " + (SubjectDefinition.TryGetById(
                    GameFlowRuntime.RandomSubjectId,
                    out subject)
                        ? subject.DisplayName
                        : "全科目");
            }

            return "単元 " + (string.IsNullOrEmpty(battleResult.unitId)
                ? "不明"
                : GameFlowRuntime.Catalog.GetUnitDisplayName(battleResult.unitId));
        }

        /// <summary>進捗、新しいバッジ、セーブへの反映を試行し、保存失敗を画面へ通知します。</summary>
        private ProgressApplyResult ApplyProgress(
            BattleResult battleResult,
            out IReadOnlyList<BadgeStatus> newBadges)
        {
            newBadges = Array.Empty<BadgeStatus>();
            try
            {
                ProgressService progressService = new ProgressService();
                ProgressApplyResult result =
                    progressService.Apply(
                        GameFlowRuntime.SaveData,
                        battleResult,
                        DateTime.UtcNow);
                newBadges = new BadgeService().AwardNewBadges(
                    GameFlowRuntime.SaveData,
                    GameFlowRuntime.Catalog.Questions,
                    GameFlowRuntime.Catalog.Units,
                    battleResult,
                    DateTime.UtcNow);
                new SaveRepository().Save(GameFlowRuntime.SaveData);
                return result;
            }
            catch (SaveException exception)
            {
                Debug.LogException(exception);
                if (_statusText != null)
                {
                    _statusText.text = "進捗の保存に失敗しました。";
                }

                // 理由は長くなり得るため、1行分のカードではなくスクロールできる振り返り欄へ出す。
                _saveFailureDetail = "保存に失敗した理由: " + exception.Message + "\n\n";
                return null;
            }
        }

        /// <summary>誤答した問題の重複を除き、問題文と解説の振り返り文字列を作成します。</summary>
        private static string BuildIncorrectAnswerReview(
            IReadOnlyList<string> incorrectQuestionIds)
        {
            if (incorrectQuestionIds == null || incorrectQuestionIds.Count == 0)
            {
                return "誤答した問題はありません。";
            }

            List<string> lines = new List<string>();
            lines.Add("誤答の振り返り");
            HashSet<string> shownIds =
                new HashSet<string>(StringComparer.Ordinal);
            IReadOnlyList<QuestionData> allQuestions =
                GameFlowRuntime.Catalog.Questions;

            for (int incorrectIndex = 0;
                 incorrectIndex < incorrectQuestionIds.Count;
                 incorrectIndex++)
            {
                string questionId =
                    incorrectQuestionIds[incorrectIndex];
                if (string.IsNullOrEmpty(questionId) ||
                    !shownIds.Add(questionId))
                {
                    continue;
                }

                if (shownIds.Count > MAX_REVIEW_COUNT)
                {
                    lines.Add(
                        "ほか" + (incorrectQuestionIds.Count - MAX_REVIEW_COUNT) +
                        "問は、解き直しで確認できます。");
                    break;
                }

                QuestionData question =
                    FindQuestion(allQuestions, questionId);
                if (question == null)
                {
                    lines.Add("・問題データが見つかりません: " + questionId);
                }
                else
                {
                    lines.Add(QuestionText.GetReview(question));
                }
            }

            return string.Join("\n\n", lines);
        }

        /// <summary>問題IDからCatalog内の表示・解説に使う問題データを検索します。</summary>
        private static QuestionData FindQuestion(
            IReadOnlyList<QuestionData> questions,
            string questionId)
        {
            for (int index = 0; index < questions.Count; index++)
            {
                QuestionData question = questions[index];
                if (question != null &&
                    string.Equals(question.id, questionId, StringComparison.Ordinal))
                {
                    return question;
                }
            }

            return null;
        }

        /// <summary>現在の選択中バトルを再開します。</summary>
        private static void RetryBattle()
        {
            SceneNavigator.Load(BATTLE_SCENE_NAME);
        }

        /// <summary>単元選択画面へ遷移します。</summary>
        private static void OpenUnitSelect()
        {
            SceneNavigator.Load(UNIT_SELECT_SCENE_NAME);
        }

        /// <summary>ホーム画面へ遷移します。</summary>
        private static void OpenHome()
        {
            SceneNavigator.Load(HOME_SCENE_NAME);
        }
    }
}
