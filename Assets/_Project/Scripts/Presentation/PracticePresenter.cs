using System;
using StudyRPG.Application;
using StudyRPG.Domain;
using StudyRPG.Infrastructure;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StudyRPG.Presentation
{
    /// <summary>バトル画面のPrefabを使い、ライバルやHPのない「練習」を進めます。</summary>
    public sealed class PracticePresenter : MonoBehaviour
    {
        private PracticeRun _practiceRun;
        private PracticeView _view;
        private bool _isConfirming;
        private bool _isLeaving;

        /// <summary>選ばれた範囲の問題で練習を始めます。問題がなければホームへ戻ります。</summary>
        internal void Initialize(Sprite background, ScreenUiPrefab screenPrefab)
        {
            PracticeRequest request = GameFlowRuntime.PracticeRequest;
            if (request == null || request.GetQuestions(GameFlowRuntime.Catalog).Count == 0)
            {
                Leave(GameFlowScreenPresenter.HOME_SCENE_NAME);
                return;
            }

            PracticeSession session = new PracticeService().CreateSession(
                request.GetQuestions(GameFlowRuntime.Catalog),
                request.MaximumQuestionCount);
            _practiceRun = new PracticeRun(
                session,
                GameFlowRuntime.SaveData,
                GameFlowRuntime.Catalog.Questions,
                GameFlowRuntime.Catalog.Units);
            _view = new PracticeView(
                background,
                screenPrefab,
                OnChoiceSelected,
                ShowNext,
                ShowConfirmation,
                EndPractice,
                HideConfirmation);
            _view.ShowQuestion(session);
        }

        /// <summary>戻る操作で、終える確認を開閉します。</summary>
        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (_view == null || keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
            {
                return;
            }

            if (_isConfirming)
            {
                HideConfirmation();
            }
            else
            {
                ShowConfirmation();
            }
        }

        /// <summary>回答を進捗へ反映してすぐに保存し、正解と解説を表示します。</summary>
        public void OnChoiceSelected(int choiceIndex)
        {
            bool isCorrect;
            if (_isConfirming ||
                _isLeaving ||
                !_practiceRun.TryAnswer(choiceIndex, DateTime.UtcNow, DateTime.Now, out isCorrect))
            {
                return;
            }

            _view.ShowAnswer(_practiceRun.Session, choiceIndex, isCorrect);
            try
            {
                // 途中でアプリを終えても答えた分が残るよう、1問ごとに保存する。
                new SaveRepository().Save(GameFlowRuntime.SaveData);
            }
            catch (SaveException exception)
            {
                Debug.LogException(exception);
                _view.ShowSaveFailure(exception.Message);
            }
        }

        /// <summary>次の問題を表示し、最後まで答えていれば結果を開きます。</summary>
        private void ShowNext()
        {
            if (_isConfirming)
            {
                return;
            }

            if (_practiceRun.Session.AdvanceToNextQuestion())
            {
                _view.ShowQuestion(_practiceRun.Session);
            }
            else if (_practiceRun.Session.IsFinished)
            {
                EndPractice();
            }
        }

        /// <summary>練習を終える確認を表示します。</summary>
        private void ShowConfirmation()
        {
            _isConfirming = true;
            _view.ShowConfirmation(_practiceRun.Session.AnsweredCount);
        }

        /// <summary>確認を閉じて練習へ戻ります。</summary>
        private void HideConfirmation()
        {
            _isConfirming = false;
            _view.HideConfirmation();
        }

        /// <summary>1問でも答えていれば結果を、答えていなければホームを開きます。</summary>
        private void EndPractice()
        {
            if (_practiceRun.Session.AnsweredCount == 0)
            {
                Leave(GameFlowScreenPresenter.HOME_SCENE_NAME);
                return;
            }

            GameFlowRuntime.SetFinishedPractice(_practiceRun);
            Leave(BattlePresenter.RESULT_SCENE_NAME);
        }

        /// <summary>重複して遷移しないよう、一度だけ指定のシーンを開きます。</summary>
        private void Leave(string sceneName)
        {
            if (!_isLeaving)
            {
                _isLeaving = true;
                SceneNavigator.Load(sceneName);
            }
        }
    }
}
