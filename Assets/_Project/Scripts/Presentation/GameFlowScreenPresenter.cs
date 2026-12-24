using System;
using System.Collections.Generic;
using StudyRPG.Application;
using StudyRPG.Domain;
using TMPro;
using UnityEngine;

namespace StudyRPG.Presentation
{
    /// <summary>ホーム・科目選択・単元選択の表示と入力を担当します。</summary>
    public sealed class GameFlowScreenPresenter : MonoBehaviour
    {
        public const string HOME_SCENE_NAME = "Home";
        public const string SUBJECT_SELECT_SCENE_NAME = "SubjectSelect";
        public const string UNIT_SELECT_SCENE_NAME = "UnitSelect";
        public const string BOOTSTRAP_SCENE_NAME = "Bootstrap";

        private enum ScreenKind
        {
            Home,
            SubjectSelect,
            UnitSelect
        }

        [SerializeField] private ScreenKind _screenKind;
        [SerializeField] private Sprite _homeBackground;
        [SerializeField] private Sprite _subjectSelectBackground;
        [SerializeField] private Sprite _unitSelectBackground;
        [SerializeField] private Sprite _homeHero;
        [SerializeField] private Sprite _homeMascot;
        [SerializeField] private Sprite[] _subjectIcons;

        private TextMeshProUGUI _messageText;

        /// <summary>共有状態を確認して、現在のシーンに対応するUIを構築します。</summary>
        private void Start()
        {
            if (!GameFlowRuntime.IsInitialized)
            {
                SceneNavigator.Load(BOOTSTRAP_SCENE_NAME);
                return;
            }

            ScreenUiBuilder ui = ScreenUiBuilder.Create(
                _screenKind + "Canvas",
                GameFlowRuntime.JapaneseFont);

            switch (_screenKind)
            {
                case ScreenKind.Home:
                    BuildHome(ui);
                    break;
                case ScreenKind.SubjectSelect:
                    BuildSubjectSelect(ui);
                    break;
                case ScreenKind.UnitSelect:
                    BuildUnitSelect(ui);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(_screenKind));
            }
        }

        /// <summary>レベル、ストリーク、復習対象の有無をホームに表示します。</summary>
        private void BuildHome(ScreenUiBuilder ui)
        {
            ui.SetBackgroundSprite(
                RequireSprite(_homeBackground, "ホーム背景"),
                new Color(0.82f, 0.9f, 0.96f, 1f));

            SaveData saveData = GameFlowRuntime.SaveData;
            IReadOnlyList<QuestionData> reviewQuestions = GetReviewQuestions();
            ui.AddPanel("HomeTitleCard", 0.94f, 850f, 110f, Color.white);
            TextMeshProUGUI title = ui.AddLabel("ホーム", 0.94f, 90f, 58);
            title.color = new Color(0.16f, 0.21f, 0.33f, 1f);
            ui.AddImage(
                "HomeHero",
                RequireSprite(_homeHero, "ホームの主役イラスト"),
                0.5f,
                0.78f,
                new Vector2(340f, 340f));
            ui.AddImage(
                "HomeMascot",
                RequireSprite(_homeMascot, "ホームのマスコット"),
                0.83f,
                0.79f,
                new Vector2(120f, 156f));

            ui.AddPanel("ProgressCard", 0.59f, 920f, 176f, Color.white);
            TextMeshProUGUI levelLabel = ui.AddLabel(
                "レベル " + saveData.player.level + "　EXP " + saveData.player.exp,
                0.62f,
                64f,
                42);
            levelLabel.color = new Color(0.16f, 0.21f, 0.33f, 1f);
            TextMeshProUGUI streakLabel = ui.AddLabel(
                "連続学習 " + saveData.dailyProgress.streakDays + " 日",
                0.56f,
                60f,
                38);
            streakLabel.color = new Color(0.16f, 0.21f, 0.33f, 1f);
            ui.AddButton("科目を選ぶ", 0.39f, 140f, OpenSubjectSelect);
            ui.AddButton("復習戦", 0.24f, 140f, StartReviewBattle).interactable =
                reviewQuestions.Count > 0;
            ui.AddPanel("HomeMessageCard", 0.11f, 920f, 120f, Color.white);
            _messageText = ui.AddLabel(
                reviewQuestions.Count == 0
                    ? "復習対象はありません。復習戦を開始できません。"
                    : "",
                0.11f,
                100f,
                30);
            _messageText.color = new Color(0.16f, 0.21f, 0.33f, 1f);
        }

        /// <summary>科目別習熟度を添えて選択可能な科目を表示します。</summary>
        private void BuildSubjectSelect(ScreenUiBuilder ui)
        {
            ui.SetBackgroundSprite(
                RequireSprite(_subjectSelectBackground, "科目選択背景"),
                new Color(0.82f, 0.9f, 0.96f, 1f));

            SubjectDefinition[] subjects = SubjectDefinition.GetAll();
            if (_subjectIcons == null || _subjectIcons.Length != subjects.Length)
            {
                throw new InvalidOperationException(
                    "科目選択画面に9つの科目アイコンを設定してください。");
            }

            ui.AddPanel("SubjectTitleCard", 0.93f, 920f, 110f, Color.white);
            TextMeshProUGUI title = ui.AddLabel("科目を選択", 0.93f, 90f, 54);
            title.color = new Color(0.16f, 0.21f, 0.33f, 1f);
            Transform list = ui.CreateVerticalList(0.8f, 0.14f);
            HashSet<string> availableSubjectIds = GetAvailableSubjectIds();

            for (int index = 0; index < subjects.Length; index++)
            {
                SubjectDefinition subject = subjects[index];
                if (!availableSubjectIds.Contains(subject.Id))
                {
                    continue;
                }

                string subjectId = subject.Id;
                int mastery = new ProgressService().GetSubjectMasteryPercentage(
                    GameFlowRuntime.SaveData,
                    subjectId);
                Sprite subjectIcon = RequireSprite(
                    _subjectIcons[index],
                    subject.DisplayName + "のアイコン");
                ui.AddListButton(
                    list,
                    subject.DisplayName + "\n習熟度 " + mastery + "%",
                    subjectIcon,
                    delegate
                    {
                        GameFlowRuntime.Flow.SelectSubject(subjectId);
                        SceneNavigator.Load(UNIT_SELECT_SCENE_NAME);
                    });
            }

            ui.AddButton("ホームへ戻る", 0.06f, 132f, OpenHome);
        }

        /// <summary>Inspectorで設定した必須スプライトを検証して取得します。</summary>
        private static Sprite RequireSprite(Sprite sprite, string assetName)
        {
            if (sprite == null)
            {
                throw new InvalidOperationException(
                    assetName + "のSprite参照が設定されていません。");
            }

            return sprite;
        }

        /// <summary>単元マスタの表示名・順序と問題数を単元選択画面に表示します。</summary>
        private void BuildUnitSelect(ScreenUiBuilder ui)
        {
            ui.SetBackgroundSprite(
                RequireSprite(_unitSelectBackground, "単元選択背景"),
                new Color(0.82f, 0.9f, 0.96f, 1f));

            SubjectDefinition subject;
            if (!SubjectDefinition.TryGetById(GameFlowRuntime.Flow.SelectedSubjectId, out subject))
            {
                SceneNavigator.Load(SUBJECT_SELECT_SCENE_NAME);
                return;
            }

            ui.AddPanel("UnitTitleCard", 0.92f, 960f, 110f, Color.white);
            TextMeshProUGUI title = ui.AddLabel(
                subject.DisplayName + "：単元を選択",
                0.92f,
                90f,
                48);
            title.color = new Color(0.16f, 0.21f, 0.33f, 1f);
            Transform list = ui.CreateVerticalList(0.82f, 0.3f);
            List<KeyValuePair<UnitDefinition, int>> units = GetUnitQuestionCounts(subject.Id);
            foreach (KeyValuePair<UnitDefinition, int> unit in units)
            {
                string unitId = unit.Key.id;
                int questionCount = unit.Value;
                bool isCleared = IsUnitCleared(unitId);
                string clearBadge = isCleared ? "　クリア済み" : "";
                ui.AddListButton(
                    list,
                    unit.Key.displayName + "\n問題数 " + questionCount + clearBadge,
                    delegate
                    {
                        GameFlowRuntime.Flow.SelectUnit(unitId);
                        SetMessage(unit.Key.displayName + " を選択しました。");
                    });
            }

            ui.AddPanel("UnitMessageCard", 0.23f, 920f, 110f, Color.white);
            _messageText = ui.AddLabel("", 0.23f, 100f, 28);
            ui.AddButton("この単元で学習を開始", 0.13f, 132f, StartSelectedUnit);
            ui.AddButton("科目選択へ戻る", 0.045f, 132f, OpenSubjectSelect);
        }

        /// <summary>問題または単元マスタが登録されている科目IDを取得します。</summary>
        private HashSet<string> GetAvailableSubjectIds()
        {
            HashSet<string> subjectIds = new HashSet<string>(StringComparer.Ordinal);
            IReadOnlyList<QuestionData> questions = GameFlowRuntime.Catalog.Questions;
            for (int index = 0; index < questions.Count; index++)
            {
                QuestionData question = questions[index];
                if (question != null && !string.IsNullOrWhiteSpace(question.subjectId))
                {
                    subjectIds.Add(question.subjectId);
                }
            }

            IReadOnlyList<UnitDefinition> units = GameFlowRuntime.Catalog.Units;
            for (int index = 0; index < units.Count; index++)
            {
                UnitDefinition unit = units[index];
                if (unit != null && !string.IsNullOrWhiteSpace(unit.subjectId))
                {
                    subjectIds.Add(unit.subjectId);
                }
            }

            return subjectIds;
        }

        /// <summary>保存済みの誤答履歴から復習対象問題を取得します。</summary>
        private IReadOnlyList<QuestionData> GetReviewQuestions()
        {
            return new ReviewService().GetQuestionsForReview(
                GameFlowRuntime.Catalog.Questions,
                GameFlowRuntime.SaveData.questionHistories);
        }

        /// <summary>単元マスタの順序で単元とCatalog内の問題数を組み合わせます。</summary>
        private List<KeyValuePair<UnitDefinition, int>> GetUnitQuestionCounts(string subjectId)
        {
            Dictionary<string, int> questionCounts =
                new Dictionary<string, int>(StringComparer.Ordinal);
            IReadOnlyList<QuestionData> questions = GameFlowRuntime.Catalog.GetBySubject(subjectId);
            for (int index = 0; index < questions.Count; index++)
            {
                QuestionData question = questions[index];
                if (question == null || string.IsNullOrWhiteSpace(question.unitId))
                {
                    continue;
                }

                int count;
                if (questionCounts.TryGetValue(question.unitId, out count))
                {
                    questionCounts[question.unitId] = count + 1;
                }
                else
                {
                    questionCounts.Add(question.unitId, 1);
                }
            }

            IReadOnlyList<UnitDefinition> catalogUnits = GameFlowRuntime.Catalog.GetUnitsBySubject(subjectId);
            List<KeyValuePair<UnitDefinition, int>> units =
                new List<KeyValuePair<UnitDefinition, int>>(catalogUnits.Count);
            for (int index = 0; index < catalogUnits.Count; index++)
            {
                UnitDefinition unit = catalogUnits[index];
                int questionCount;
                questionCounts.TryGetValue(unit.id, out questionCount);
                units.Add(new KeyValuePair<UnitDefinition, int>(unit, questionCount));
            }

            return units;
        }

        /// <summary>セーブデータに単元クリア記録があるかを確認します。</summary>
        private bool IsUnitCleared(string unitId)
        {
            ClearedUnitProgress[] clearedUnits = GameFlowRuntime.SaveData.clearedUnits;
            for (int index = 0; index < clearedUnits.Length; index++)
            {
                ClearedUnitProgress progress = clearedUnits[index];
                if (progress != null &&
                    string.Equals(progress.unitId, unitId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>ホームシーンを開きます。</summary>
        private void OpenHome()
        {
            SceneNavigator.Load(HOME_SCENE_NAME);
        }

        /// <summary>科目選択シーンを開きます。</summary>
        private void OpenSubjectSelect()
        {
            SceneNavigator.Load(SUBJECT_SELECT_SCENE_NAME);
        }

        /// <summary>復習対象を再確認し、問題があれば復習戦を開始します。</summary>
        private void StartReviewBattle()
        {
            if (GetReviewQuestions().Count == 0)
            {
                SetMessage("復習対象はありません。復習戦を開始できません。");
                return;
            }

            GameFlowRuntime.SetBattleMode(BattleMode.Review);
            SceneNavigator.Load("Battle");
        }

        /// <summary>有効な選択単元を通常バトルとして開始します。</summary>
        private void StartSelectedUnit()
        {
            string subjectId = GameFlowRuntime.Flow.SelectedSubjectId;
            string unitId = GameFlowRuntime.Flow.SelectedUnitId;
            if (string.IsNullOrWhiteSpace(subjectId) || string.IsNullOrWhiteSpace(unitId))
            {
                SetMessage("開始する単元を選択してください。");
                return;
            }

            if (GameFlowRuntime.Catalog.GetBySubjectAndUnit(subjectId, unitId).Count == 0)
            {
                SetMessage("この単元には問題がないため開始できません。");
                return;
            }

            GameFlowRuntime.SetBattleMode(BattleMode.Normal);
            SceneNavigator.Load("Battle");
        }

        /// <summary>単元選択画面の操作結果を表示します。</summary>
        private void SetMessage(string message)
        {
            if (_messageText != null)
            {
                _messageText.text = message;
            }
        }
    }
}
