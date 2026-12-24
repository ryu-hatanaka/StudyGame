using System;
using System.Collections.Generic;
using StudyRPG.Application;
using StudyRPG.Domain;
using StudyRPG.Infrastructure;
using TMPro;
using UnityEngine;

namespace StudyRPG.Presentation
{
    /// <summary>戦闘結果を保存済み進捗へ反映し、リザルトと誤答解説を表示します。</summary>
    public sealed class ResultPresenter : MonoBehaviour
    {
        public const string BATTLE_SCENE_NAME = "Battle";
        public const string UNIT_SELECT_SCENE_NAME = "UnitSelect";
        public const string HOME_SCENE_NAME = "Home";

        [SerializeField] private Sprite _resultBackground;

        private TextMeshProUGUI _statusText;

        /// <summary>一度だけ進捗へ反映し、再戦・単元選択・Homeへ遷移できるUIを構築します。</summary>
        private void Start()
        {
            if (!GameFlowRuntime.IsInitialized)
            {
                SceneNavigator.Load(GameFlowScreenPresenter.BOOTSTRAP_SCENE_NAME);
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
                GameFlowRuntime.JapaneseFont);
            ui.SetBackgroundSprite(
                _resultBackground,
                new Color(0.82f, 0.9f, 0.96f, 1f));

            ui.AddPanel("ResultTitleCard", 0.94f, 920f, 110f, Color.white);
            TextMeshProUGUI title = ui.AddLabel(
                battleResult.isVictory ? "勝利" : "敗北",
                0.94f,
                90f,
                58);
            title.color = battleResult.isVictory
                ? new Color(0.12f, 0.48f, 0.25f, 1f)
                : new Color(0.68f, 0.17f, 0.2f, 1f);
            ui.AddPanel("ResultSummaryCard", 0.7f, 960f, 650f, Color.white);
            ui.AddLabel(
                "正解 " + battleResult.correctCount + " / " +
                (battleResult.answeredQuestionIds == null
                    ? 0
                    : battleResult.answeredQuestionIds.Length),
                0.84f,
                70f,
                40);
            ui.AddLabel(
                battleResult.battleMode == BattleMode.Review
                    ? "復習問題"
                    : "単元 " + (string.IsNullOrEmpty(battleResult.unitId)
                        ? "不明"
                        : battleResult.unitId),
                0.77f,
                60f,
                34);

            ui.AddPanel("ResultStatusCard", 0.32f, 920f, 100f, Color.white);
            _statusText = ui.AddLabel("", 0.32f, 80f, 28);
            ProgressApplyResult applyResult = ApplyProgress(battleResult);
            if (applyResult != null)
            {
                ui.AddLabel(
                    "獲得EXP " + applyResult.GainedExp,
                    0.69f,
                    60f,
                    38);
                ui.AddLabel(
                    "レベル " + applyResult.LevelResult.Level +
                    "　EXP " + applyResult.LevelResult.Exp +
                    " / " + LevelProgression.GetRequiredExp(applyResult.LevelResult.Level),
                    0.62f,
                    60f,
                    36);
                if (applyResult.LevelResult.LevelUps > 0)
                {
                    ui.AddLabel(
                        "レベルアップ！ +" + applyResult.LevelResult.LevelUps,
                        0.55f,
                        60f,
                        38);
                }
            }

            TextMeshProUGUI explanationLabel =
                ui.AddScrollableLabel(
                    BuildIncorrectAnswerReview(battleResult),
                    0.40f,
                    0.53f,
                    28);
            explanationLabel.gameObject.SetActive(true);

            ui.AddButton("もう一度バトル", 0.24f, 132f, RetryBattle);
            ui.AddButton("単元選択へ", 0.17f, 132f, OpenUnitSelect);
            ui.AddButton("ホームへ", 0.10f, 132f, OpenHome);
        }

        /// <summary>進捗とセーブへの反映を試行し、保存失敗を画面へ通知します。</summary>
        private ProgressApplyResult ApplyProgress(BattleResult battleResult)
        {
            try
            {
                ProgressService progressService = new ProgressService();
                ProgressApplyResult result =
                    progressService.Apply(
                        GameFlowRuntime.SaveData,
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
                    _statusText.text = "進捗の保存に失敗しました。\n" + exception.Message;
                }
                return null;
            }
        }

        /// <summary>誤答した問題の重複を除き、問題文と解説の振り返り文字列を作成します。</summary>
        private static string BuildIncorrectAnswerReview(BattleResult battleResult)
        {
            if (battleResult.incorrectQuestionIds == null ||
                battleResult.incorrectQuestionIds.Length == 0)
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
                 incorrectIndex < battleResult.incorrectQuestionIds.Length;
                 incorrectIndex++)
            {
                string questionId =
                    battleResult.incorrectQuestionIds[incorrectIndex];
                if (string.IsNullOrEmpty(questionId) ||
                    !shownIds.Add(questionId))
                {
                    continue;
                }

                QuestionData question =
                    FindQuestion(allQuestions, questionId);
                if (question == null)
                {
                    lines.Add("・問題データが見つかりません: " + questionId);
                }
                else
                {
                    lines.Add(
                        "・" + question.questionText + "\n解説: " +
                        question.explanation);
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
