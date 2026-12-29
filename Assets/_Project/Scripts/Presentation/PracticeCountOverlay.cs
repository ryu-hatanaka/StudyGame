using System.Collections.Generic;
using StudyRPG.Application;
using StudyRPG.Domain;
using UnityEngine;

namespace StudyRPG.Presentation
{
    /// <summary>練習の範囲を選んだ後に、10問か全問かを選ぶ小さな画面です。</summary>
    internal sealed class PracticeCountOverlay
    {
        private readonly ScreenUiBuilder _ui;
        private readonly GameObject _overlay;
        private string _subjectId;
        private string _unitId;

        /// <summary>問題数の選択と、やめる操作を結び付けます。</summary>
        public PracticeCountOverlay(ScreenUiBuilder ui)
        {
            _ui = ui;
            _overlay = ui.Get<RectTransform>("PracticeCountOverlay").gameObject;
            ui.AddLabel("PracticeCountTitle", "何問解きますか？");
            ui.AddButton(
                "PracticeShortButton",
                PracticeService.SHORT_QUESTION_COUNT + "問",
                delegate { StartPractice(PracticeService.SHORT_QUESTION_COUNT); });
            ui.AddButton("PracticeAllButton", "", delegate { StartPractice(0); });
            ui.AddButton(
                "PracticeCountCancelButton",
                "やめる",
                delegate { _overlay.SetActive(false); });
            _overlay.SetActive(false);
        }

        /// <summary>範囲の問題数を示して開きます。10問以下なら選ぶ必要がないため、すぐに始めます。</summary>
        /// <returns>範囲に問題がなければfalseです。</returns>
        public bool Open(string subjectId, string unitId)
        {
            _subjectId = subjectId;
            _unitId = unitId;
            PracticeRequest request = new PracticeRequest(subjectId, unitId, 0);
            IReadOnlyList<QuestionData> questions = request.GetQuestions(GameFlowRuntime.Catalog);
            if (questions.Count == 0)
            {
                return false;
            }

            if (questions.Count <= PracticeService.SHORT_QUESTION_COUNT)
            {
                StartPractice(0);
                return true;
            }

            _ui.AddLabel(
                "PracticeCountRange",
                "範囲: " + request.GetDisplayName(GameFlowRuntime.Catalog));
            _ui.Get<UnityEngine.UI.Button>("PracticeAllButton")
                .GetComponentInChildren<TMPro.TextMeshProUGUI>(true).text =
                "全問（" + questions.Count + "問）";
            _overlay.SetActive(true);
            return true;
        }

        /// <summary>選んだ問題数で練習を始めます。</summary>
        private void StartPractice(int maximumQuestionCount)
        {
            GameFlowRuntime.SetPractice(
                new PracticeRequest(_subjectId, _unitId, maximumQuestionCount));
            SceneNavigator.Load(ResultPresenter.BATTLE_SCENE_NAME);
        }
    }
}
