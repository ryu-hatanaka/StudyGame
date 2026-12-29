using System;
using System.Collections.Generic;
using StudyRPG.Application;
using StudyRPG.Domain;
using StudyRPG.Infrastructure;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StudyRPG.Presentation
{
    /// <summary>BattleSessionとBattleViewを接続して回答判定と画面遷移を制御します。</summary>
    public sealed class BattlePresenter : MonoBehaviour
    {
        public const string UNIT_SELECT_SCENE_NAME = "UnitSelect";
        public const string RESULT_SCENE_NAME = "Result";

        [SerializeField] private Sprite _battleBackground;
        [SerializeField] private ScreenUiPrefab _screenPrefab;

        private BattleService _battleService;
        private BattleSession _battleSession;
        private BattleView _battleView;
        private UiGuideOverlay _guide;
        private HelpOverlay _help;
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
            if (battleMode == BattleMode.Practice)
            {
                enabled = false;
                gameObject.AddComponent<PracticePresenter>()
                    .Initialize(_battleBackground, _screenPrefab);
                return;
            }

            string unitId = GameFlowRuntime.Flow.SelectedUnitId;
            IReadOnlyList<QuestionData> questions;
            if (battleMode == BattleMode.Review)
            {
                questions = new ReviewService().GetQuestionsForReview(
                    GameFlowRuntime.Catalog.Questions,
                    GameFlowRuntime.SaveData.questionHistories);
                unitId = "復習戦";
            }
            else if (battleMode == BattleMode.Random)
            {
                string randomSubjectId = GameFlowRuntime.RandomSubjectId;
                questions = randomSubjectId == null
                    ? GameFlowRuntime.Catalog.Questions
                    : GameFlowRuntime.Catalog.GetBySubject(randomSubjectId);
            }
            else
            {
                string subjectId = GameFlowRuntime.Flow.SelectedSubjectId;
                questions =
                    GameFlowRuntime.Catalog.GetBySubjectAndUnit(subjectId, unitId);
            }

            if (questions.Count == 0)
            {
                SceneNavigator.Load(GetReturnSceneName(battleMode));
                return;
            }

            _battleService = new BattleService();
            _battleSession = _battleService.CreateSession(
                questions,
                battleMode,
                GameFlowRuntime.CurrentRivalStrength);
            GameFlowRuntime.SetBattle(_battleSession);

            _battleView = BattleView.Create(
                GetBattleTitle(battleMode, unitId),
                _battleBackground,
                _screenPrefab,
                ShowAbortConfirmation,
                AdvanceToNextQuestion,
                ShowBattleFinish,
                OnChoiceSelected,
                OnTacticSelected,
                battleMode == BattleMode.Normal
                    ? "中断して単元選択へ"
                    : "中断してホームへ",
                AbortBattle,
                HideAbortConfirmation,
                _battleSession.PlayerHp,
                _battleSession.EnemyHp);

            ShowCurrentQuestion();
            _help = new HelpOverlay(
                _battleView.Ui,
                "BattleHelpButton",
                "？",
                "対戦のあそび方",
                GuideContent.CreateBattleTopics(_battleSession.BalanceConfig),
                null);
            _guide = _battleView.Ui.Get<UiGuideOverlay>("GuideOverlay");
            GuideLauncher.ShowOnce(
                _guide,
                GuideService.BATTLE_ID,
                GuideContent.CreateBattlePages(_battleSession.BalanceConfig),
                _battleView.GetGuideTargets);
        }

        /// <summary>案内か「あそび方」を読んでいる間はtrueです。その間は対戦を進めません。</summary>
        private bool IsReadingGuide
        {
            get
            {
                return (_guide != null && _guide.IsOpen) ||
                    (_help != null && _help.IsOpen);
            }
        }

        /// <summary>モードに合う見出しを返します。ランダム出題では問題ごとに科目名を付けて表示し直します。</summary>
        private static string GetBattleTitle(BattleMode battleMode, string unitId)
        {
            switch (battleMode)
            {
                case BattleMode.Review:
                    return "復習戦";
                case BattleMode.Random:
                    return "ランダム";
                default:
                    return GameFlowRuntime.Catalog.GetUnitDisplayName(unitId) + " バトル";
            }
        }

        /// <summary>通常戦は単元選択、復習戦とランダム出題はホームを戻り先として返します。</summary>
        private static string GetReturnSceneName(BattleMode battleMode)
        {
            return battleMode == BattleMode.Normal
                ? UNIT_SELECT_SCENE_NAME
                : GameFlowScreenPresenter.HOME_SCENE_NAME;
        }

        /// <summary>システムの戻る操作を受け取ります。</summary>
        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null &&
                keyboard.escapeKey.wasPressedThisFrame &&
                !_isFinishHandled)
            {
                HandleBack();
            }
        }

        /// <summary>案内は1枚戻り、「あそび方」は閉じます。どちらも開いていなければ、中断確認を開閉します。</summary>
        public void HandleBack()
        {
            if (_guide != null && _guide.IsOpen)
            {
                _guide.MoveBack();
            }
            else if (_help != null && _help.IsOpen)
            {
                _help.Close();
            }
            else if (_isAbortConfirmationVisible)
            {
                HideAbortConfirmation();
            }
            else
            {
                ShowAbortConfirmation();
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
            _battleView.ShowTactics(_battleSession);

            SubjectDefinition subject;
            if (GameFlowRuntime.CurrentBattleMode == BattleMode.Random &&
                SubjectDefinition.TryGetById(question.subjectId, out subject))
            {
                _battleView.ShowTitle("ランダム：" + subject.DisplayName);
            }
        }

        /// <summary>回答前に作戦を選びます。選択中の作戦をもう一度押すと取り消します。</summary>
        public void OnTacticSelected(BattleTactic tactic)
        {
            if (_isAnswerLocked || _isAbortConfirmationVisible || IsReadingGuide)
            {
                return;
            }

            _battleSession.SelectTactic(
                _battleSession.Tactic == tactic ? BattleTactic.None : tactic);
            _battleView.ShowTactics(_battleSession);
        }

        /// <summary>選択肢をBattleServiceへ渡し、二重回答を画面とセッションの両方で防止します。</summary>
        public void OnChoiceSelected(int choiceIndex)
        {
            if (_isAnswerLocked || _isAbortConfirmationVisible || IsReadingGuide)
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
                answer,
                currentQuestion.choices,
                currentQuestion.correctIndex,
                choiceIndex,
                currentQuestion.explanation);

            if (_battleSession.IsFinished)
            {
                BattleResult result = _battleSession.Result;
                GameFlowRuntime.SetPendingBattleResult(result);
                _battleView.ShowBattleFinished(result);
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
                !IsReadingGuide &&
                !_battleSession.IsFinished &&
                _battleSession.AdvanceToNextQuestion())
            {
                ShowCurrentQuestion();
            }
        }

        /// <summary>戦闘中断確認を表示します。</summary>
        private void ShowAbortConfirmation()
        {
            if (_isFinishHandled || IsReadingGuide)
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

        /// <summary>中断を確定し、モードに合う戻り先を開きます。</summary>
        private void AbortBattle()
        {
            SceneNavigator.Load(GetReturnSceneName(GameFlowRuntime.CurrentBattleMode));
        }

        /// <summary>戦闘終了結果を保持し、重複遷移が起きないように一度だけ処理します。</summary>
        private void ShowBattleFinish()
        {
            if (_isFinishHandled || IsReadingGuide)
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
