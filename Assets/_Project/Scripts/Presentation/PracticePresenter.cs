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
        private UiGuideOverlay _guide;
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
                OnAnswerConfirmed,
                ShowNext,
                ShowConfirmation,
                EndPractice,
                HideConfirmation);
            _guide = _view.Guide;
            ShowCurrentQuestion();
        }

        /// <summary>今の問題を表示し、形式が初めてなら答え方の案内を出します。</summary>
        private void ShowCurrentQuestion()
        {
            _view.ShowQuestion(_practiceRun.Session);
            GuideLauncher.ShowFormatOnce(_guide, _practiceRun.Session.CurrentQuestion.format);
        }

        /// <summary>戻る操作で、案内を閉じるか、終える確認を開閉します。</summary>
        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (_view == null || keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
            {
                return;
            }

            if (_guide.IsOpen)
            {
                _guide.MoveBack();
            }
            else if (_isConfirming)
            {
                HideConfirmation();
            }
            else
            {
                ShowConfirmation();
            }
        }

        /// <summary>1つ選ぶ問題ではすぐに回答し、「2つ選ぶ」問題では選択だけを切り替えます。</summary>
        public void OnChoiceSelected(int choiceIndex)
        {
            PracticeSession session = _practiceRun.Session;
            if (session.CurrentQuestion.RequiredChoiceCount == 1)
            {
                SubmitAnswer(ChoiceSet.Of(choiceIndex));
            }
            else if (!_isConfirming && !_guide.IsOpen && !session.IsCurrentAnswered)
            {
                _view.ToggleChoice(choiceIndex);
            }
        }

        /// <summary>「回答する」が押されたら、必要な数を選んでいる場合だけ回答します。</summary>
        public void OnAnswerConfirmed()
        {
            SubmitAnswer(_view.SelectedChoices);
        }

        /// <summary>回答を進捗へ反映してすぐに保存し、正解と解説を表示します。</summary>
        private void SubmitAnswer(ChoiceSet selectedChoices)
        {
            bool isCorrect;
            if (_isConfirming ||
                _isLeaving ||
                _guide.IsOpen ||
                !_practiceRun.TryAnswer(selectedChoices, DateTime.UtcNow, DateTime.Now, out isCorrect))
            {
                return;
            }

            _view.ShowAnswer(_practiceRun.Session, selectedChoices, isCorrect);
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
            if (_isConfirming || _view.IsNextGuarded)
            {
                return;
            }

            if (_practiceRun.Session.AdvanceToNextQuestion())
            {
                ShowCurrentQuestion();
            }
            else if (_practiceRun.Session.IsFinished)
            {
                EndPractice();
            }
        }

        /// <summary>練習を終える確認を表示します。</summary>
        private void ShowConfirmation()
        {
            if (_guide.IsOpen)
            {
                return;
            }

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
