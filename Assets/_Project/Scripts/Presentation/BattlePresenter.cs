using System;
using System.Collections.Generic;
using StudyRPG.Application;
using StudyRPG.Domain;
using StudyRPG.Infrastructure;
using UnityEngine;

namespace StudyRPG.Presentation
{
    /// <summary>BattleSessionとBattleViewを接続して回答判定と画面遷移を制御します。</summary>
    public sealed class BattlePresenter : MonoBehaviour
    {
        public const string UNIT_SELECT_SCENE_NAME = "UnitSelect";
        public const string RESULT_SCENE_NAME = "Result";

        [SerializeField] private Sprite _battleBackground;

        private BattleService _battleService;
        private BattleSession _battleSession;
        private BattleView _battleView;
        private bool _isAnswerLocked;
        private bool _isAbortConfirmationVisible;
        private bool _isFinishHandled;

        /// <summary>現在のバトルモードに応じた問題でセッションを開始します。</summary>
        private void Start()
        {
            if (!GameFlowRuntime.IsInitialized)
            {
                SceneNavigator.Load(GameFlowScreenPresenter.BOOTSTRAP_SCENE_NAME);
                return;
            }

            BattleMode battleMode = GameFlowRuntime.CurrentBattleMode;
            string unitId = GameFlowRuntime.Flow.SelectedUnitId;
            IReadOnlyList<QuestionData> questions;
            if (battleMode == BattleMode.Review)
            {
                questions = new ReviewService().GetQuestionsForReview(
                    GameFlowRuntime.Catalog.Questions,
                    GameFlowRuntime.SaveData.questionHistories);
                unitId = "復習戦";
            }
            else
            {
                string subjectId = GameFlowRuntime.Flow.SelectedSubjectId;
                questions =
                    GameFlowRuntime.Catalog.GetBySubjectAndUnit(subjectId, unitId);
            }

            if (questions.Count == 0)
            {
                SceneNavigator.Load(
                    battleMode == BattleMode.Review
                        ? GameFlowScreenPresenter.HOME_SCENE_NAME
                        : UNIT_SELECT_SCENE_NAME);
                return;
            }

            _battleService = new BattleService();
            _battleSession = _battleService.CreateSession(questions, battleMode);
            GameFlowRuntime.SetBattle(_battleSession);

            _battleView = BattleView.Create(
                battleMode == BattleMode.Review ? "復習戦" : unitId + " バトル",
                _battleBackground,
                ShowAbortConfirmation,
                AdvanceToNextQuestion,
                ShowBattleFinish,
                OnChoiceSelected,
                AbortBattle,
                HideAbortConfirmation);

            ShowCurrentQuestion();
        }

        /// <summary>システムの戻る操作でも中断確認を表示します。</summary>
        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && !_isFinishHandled)
            {
                if (_isAbortConfirmationVisible)
                {
                    HideAbortConfirmation();
                }
                else
                {
                    ShowAbortConfirmation();
                }
            }
        }

        /// <summary>現在の問題とHPをバトル画面へ表示します。</summary>
        private void ShowCurrentQuestion()
        {
            QuestionData question = _battleSession.CurrentQuestion;
            if (question == null)
            {
                ShowBattleFinish();
                return;
            }

            _isAnswerLocked = false;
            _battleView.ShowQuestion(
                question.questionText,
                question.choices,
                _battleSession.CurrentQuestionIndex,
                _battleSession.Questions.Count,
                _battleSession.PlayerHp,
                _battleSession.EnemyHp);
        }

        /// <summary>選択肢をBattleServiceへ渡し、二重回答を画面とセッションの両方で防止します。</summary>
        public void OnChoiceSelected(int choiceIndex)
        {
            if (_isAnswerLocked || _isAbortConfirmationVisible)
            {
                return;
            }

            _isAnswerLocked = true;
            BattleAnswerResult answer = _battleService.Answer(_battleSession, choiceIndex);
            if (!answer.IsAccepted)
            {
                _isAnswerLocked = false;
                return;
            }

            QuestionData currentQuestion = _battleSession.Questions[
                _battleSession.CurrentQuestionIndex];
            _battleView.ShowAnswerFeedback(
                answer.IsCorrect,
                currentQuestion.explanation,
                answer.PlayerHp,
                answer.EnemyHp);

            if (_battleSession.IsFinished)
            {
                BattleResult result = _battleSession.Result;
                if (result != null)
                {
                    GameFlowRuntime.SetPendingBattleResult(result);
                }
                _battleView.ShowBattleFinished(
                    result != null && result.isVictory,
                    result == null ? 0 : result.correctCount);
            }

            RecordAcceptedAnswerStudyDay();
        }

        /// <summary>初回の確定回答日を端末ローカル日付で保存します。</summary>
        private void RecordAcceptedAnswerStudyDay()
        {
            bool wasUpdated = new DailyProgressService().RecordStudyDay(
                GameFlowRuntime.SaveData.dailyProgress,
                DateTime.Now);
            if (!wasUpdated)
            {
                return;
            }

            try
            {
                new SaveRepository().Save(GameFlowRuntime.SaveData);
            }
            catch (SaveException exception)
            {
                Debug.LogException(exception);
                _battleView.ShowSaveFailure(exception.Message);
            }
        }

        /// <summary>回答ロック中で未終了なら次の問題へ進みます。</summary>
        private void AdvanceToNextQuestion()
        {
            if (_isAnswerLocked &&
                !_battleSession.IsFinished &&
                _battleSession.AdvanceToNextQuestion())
            {
                ShowCurrentQuestion();
            }
        }

        /// <summary>戦闘中断確認を表示します。</summary>
        private void ShowAbortConfirmation()
        {
            if (_isFinishHandled)
            {
                return;
            }

            _isAbortConfirmationVisible = true;
            _battleView.ShowAbortConfirmation();
        }

        /// <summary>中断確認を閉じて現在の回答操作へ戻します。</summary>
        private void HideAbortConfirmation()
        {
            _isAbortConfirmationVisible = false;
            _battleView.HideAbortConfirmation(
                !_isAnswerLocked);
        }

        /// <summary>中断を確定して単元選択へ戻します。</summary>
        private void AbortBattle()
        {
            SceneNavigator.Load(UNIT_SELECT_SCENE_NAME);
        }

        /// <summary>戦闘終了結果を保持し、重複遷移が起きないように一度だけ処理します。</summary>
        private void ShowBattleFinish()
        {
            if (_isFinishHandled)
            {
                return;
            }

            BattleResult result = _battleSession.Result;
            if (result == null)
            {
                return;
            }

            _isFinishHandled = true;
            GameFlowRuntime.SetPendingBattleResult(result);
            SceneNavigator.Load(RESULT_SCENE_NAME);
        }
    }
}
