using System;
using System.Collections.Generic;
using StudyRPG.Application;
using StudyRPG.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StudyRPG.Presentation
{
    /// <summary>ホーム・科目選択・単元選択の表示と入力を担当します。</summary>
    public sealed class GameFlowScreenPresenter : MonoBehaviour
    {
        public const string HOME_SCENE_NAME = "Home";
        public const string SUBJECT_SELECT_SCENE_NAME = "SubjectSelect";
        public const string UNIT_SELECT_SCENE_NAME = "UnitSelect";
        public const string BOOTSTRAP_SCENE_NAME = "Bootstrap";
        public const string GAME_TITLE = "Study RPG";

        private const float RANDOM_BACK_BUTTON_LEFT = 40f;
        private const float PRACTICE_UNIT_LIST_HEIGHT = 1200f;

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
        [SerializeField] private ScreenUiPrefab _screenPrefab;

        private TextMeshProUGUI _messageText;
        private GameObject _messageCard;
        private UiGuideOverlay _guide;
        private HelpOverlay _help;
        private int _badgeCount;

        /// <summary>共有状態を確認して、現在のシーンに対応するUIを構築します。</summary>
        private void Start()
        {
            if (!GameFlowRuntime.IsInitialized)
            {
                SceneNavigator.Load(BOOTSTRAP_SCENE_NAME);
                return;
            }

            GameAudio.EnterScreen(MusicId.Home);
            ScreenUiBuilder ui = ScreenUiBuilder.Create(
                _screenKind + "Canvas",
                GameFlowRuntime.JapaneseFont,
                _screenPrefab);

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

        /// <summary>システムの戻る操作を、開いている案内か「あそび方」へ伝えます。</summary>
        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                HandleBack();
            }
        }

        /// <summary>案内は1枚戻り、「あそび方」は閉じます。どちらも開いていなければ何もしません。</summary>
        public void HandleBack()
        {
            if (_guide != null && _guide.IsOpen)
            {
                _guide.MoveBack();
            }
            else if (_help != null && _help.IsOpen)
            {
                GameAudio.Play(SoundId.Back);
                _help.Close();
            }
        }

        /// <summary>レベル、ストリーク、復習対象の有無をホームに表示します。</summary>
        private void BuildHome(ScreenUiBuilder ui)
        {
            ui.SetBackgroundSprite("back_ground_a.png", _homeBackground);

            SaveData saveData = GameFlowRuntime.SaveData;
            IReadOnlyList<QuestionData> reviewQuestions = GetReviewQuestions();
            ui.AddPanel("HomeTitleCard");
            ui.AddLabel("HomeTitle", GAME_TITLE);
            ui.AddImage(
                "HomeHero",
                "mascot_cheering.png",
                _homeHero);
            ui.AddImage(
                "HomeMascot",
                "mascot_joy.png",
                _homeMascot);

            ui.AddPanel("ProgressCard");
            long requiredExp = LevelProgression.GetRequiredExp(saveData.player.level);
            ui.AddLabel("HomeLevelLabel", saveData.player.level.ToString());
            ui.AddLabel(
                "HomeExpLabel",
                saveData.player.exp + " / " + requiredExp);
            ui.AddLabel(
                "HomeNextLevelLabel",
                "次のレベルまで " + Math.Max(0L, requiredExp - saveData.player.exp));
            ui.Get<UiGauge>("HomeExpGauge").SetValue(saveData.player.exp, requiredExp);
            ui.AddLabel(
                "HomeStreakLabel",
                "連続学習 " + saveData.dailyProgress.streakDays + " 日");
            ui.AddButton(
                "HomeSelectSubjectButton",
                "対戦する",
                OpenSubjectSelect);
            ui.AddButton(
                "HomePracticeButton",
                "練習する",
                OpenPracticeSubjectSelect);
            ui.AddButton(
                "HomeReviewButton",
                "復習戦",
                StartReviewBattle).interactable =
                reviewQuestions.Count > 0;
            ui.AddPanel("HomeReviewCount").gameObject.SetActive(reviewQuestions.Count > 0);
            ui.AddLabel("HomeReviewCountLabel", reviewQuestions.Count + "問");
            ui.AddButton(
                "HomeRandomButton",
                "ランダム出題",
                OpenRandomSubjectSelect);
            BindStrengthSelector(ui, "HomeStrengthSelector");
            _messageCard = ui.AddPanel("HomeMessageCard").gameObject;
            _messageText = ui.AddLabel("HomeMessage", "");
            string notice = GameFlowRuntime.TakeHomeNotice();
            SetMessage(
                !string.IsNullOrEmpty(notice)
                    ? notice
                    : reviewQuestions.Count == 0
                        ? "復習対象はありません。復習戦を開始できません。"
                        : "");
            _guide = ui.Get<UiGuideOverlay>("GuideOverlay");
            _badgeCount = new HomeBadgeOverlay(ui, ShowBadgeGuide).BadgeCount;
            new HomeSettingsOverlay(ui);
            _help = new HelpOverlay(
                ui,
                "HomeHelpButton",
                "あそび方",
                "あそび方",
                GuideContent.CreateAllTopics(BattleBalanceConfig.Default, _badgeCount),
                ReplayGuides);
            ShowHomeGuide();
        }

        /// <summary>初めてホームを開いたときの案内を表示します。</summary>
        private void ShowHomeGuide()
        {
            GuideLauncher.ShowOnce(
                _guide,
                GuideService.HOME_ID,
                GuideContent.CreateHomePages(
                    GetAvailableSubjectIds().Count,
                    GameFlowRuntime.Catalog.Questions.Count,
                    _badgeCount));
        }

        /// <summary>初めてバッジの一覧を開いたときの案内を表示します。</summary>
        private void ShowBadgeGuide()
        {
            GuideLauncher.ShowOnce(
                _guide,
                GuideService.BADGES_ID,
                GuideContent.CreateBadgePages());
        }

        /// <summary>すべての案内をもう一度出る状態に戻し、ホームの案内から始めます。</summary>
        private void ReplayGuides()
        {
            GuideLauncher.ClearSeen();
            ShowHomeGuide();
        }

        /// <summary>科目別習熟度を添えて選択可能な科目を表示します。ランダム出題では、選ぶとすぐに戦闘を始めます。練習では、続けて単元か科目全体かを選びます。</summary>
        private void BuildSubjectSelect(ScreenUiBuilder ui)
        {
            ui.SetBackgroundSprite("back_ground_c.png", _subjectSelectBackground);

            SubjectDefinition[] subjects = SubjectDefinition.GetAll();
            ui.AddPanel("SubjectTitleCard");
            bool isRandom = GameFlowRuntime.CurrentBattleMode == BattleMode.Random;
            bool isPractice = GameFlowRuntime.CurrentBattleMode == BattleMode.Practice;
            ui.AddLabel(
                "SubjectTitle",
                isRandom
                    ? "ランダム出題の科目を選択\n<size=32>ライバルの強さ：" +
                      UiStrengthSelector.GetDisplayName(GameFlowRuntime.CurrentRivalStrength) +
                      "</size>"
                    : isPractice ? "練習する科目を選択" : "科目を選択");
            PracticeCountOverlay countOverlay = new PracticeCountOverlay(ui);
            Transform list = ui.CreateVerticalList("SubjectList");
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
                Sprite subjectIcon = ui.GetSubjectIcon(index, _subjectIcons);
                UiListRow row = ui.AddSubjectRow(
                    list,
                    subject.DisplayName,
                    "習熟度 " + mastery + "%",
                    delegate
                    {
                        if (isRandom)
                        {
                            StartRandomBattle(subjectId);
                            return;
                        }

                        GameFlowRuntime.Flow.SelectSubject(subjectId);
                        SceneNavigator.Load(UNIT_SELECT_SCENE_NAME);
                    });
                row.ShowMastery(subjectIcon, mastery);
            }

            RectTransform backButton = (RectTransform)ui.AddButton(
                "SubjectBackButton",
                "ホームへ戻る",
                OpenHome).transform;
            ui.AddButton(
                "SubjectAllButton",
                isPractice ? "全科目から練習" : "全科目から出題",
                delegate
                {
                    if (isPractice)
                    {
                        countOverlay.Open(null, null);
                        return;
                    }

                    StartRandomBattle(null);
                }).gameObject.SetActive(isRandom || isPractice);
            if (isRandom || isPractice)
            {
                // 「全科目から出題」と並べるため、中央の戻るボタンを左へ寄せる。
                backButton.anchoredPosition =
                    new Vector2(RANDOM_BACK_BUTTON_LEFT, backButton.anchoredPosition.y);
                _guide = ui.Get<UiGuideOverlay>("GuideOverlay");
                GuideLauncher.ShowOnce(
                    _guide,
                    isPractice ? GuideService.PRACTICE_ID : GuideService.RANDOM_ID,
                    isPractice
                        ? GuideContent.CreatePracticePages()
                        : GuideContent.CreateRandomPages(BattleBalanceConfig.Default));
            }
        }

        /// <summary>単元マスタの表示名・順序と問題数を単元選択画面に表示します。</summary>
        private void BuildUnitSelect(ScreenUiBuilder ui)
        {
            ui.SetBackgroundSprite("back_ground_c.png", _unitSelectBackground);

            SubjectDefinition subject;
            if (!SubjectDefinition.TryGetById(GameFlowRuntime.Flow.SelectedSubjectId, out subject))
            {
                SceneNavigator.Load(SUBJECT_SELECT_SCENE_NAME);
                return;
            }

            ui.AddPanel("UnitTitleCard");
            bool isPractice = GameFlowRuntime.CurrentBattleMode == BattleMode.Practice;
            ui.AddLabel(
                "UnitTitle",
                subject.DisplayName + (isPractice ? "：練習の範囲" : "：単元を選択"));
            PracticeCountOverlay countOverlay = new PracticeCountOverlay(ui);
            Transform list = ui.CreateVerticalList("UnitList");
            List<KeyValuePair<UnitDefinition, int>> units = GetUnitQuestionCounts(subject.Id);
            Dictionary<string, UiListRow> rows =
                new Dictionary<string, UiListRow>(StringComparer.Ordinal);
            // 練習では単元を選んでいない状態を「科目全体」として扱う。
            string selectedUnitId = isPractice ? "" : GameFlowRuntime.Flow.SelectedUnitId;
            if (isPractice)
            {
                // ライバルの強さを出さない分だけ一覧を伸ばし、「全単元」を加えた行を1画面に収める。
                RectTransform listArea = ui.Get<RectTransform>("UnitList");
                listArea.sizeDelta = new Vector2(listArea.sizeDelta.x, PRACTICE_UNIT_LIST_HEIGHT);
                rows[""] = ui.AddUnitRow(
                    list,
                    "この科目の全単元",
                    "問題数 " + GameFlowRuntime.Catalog.GetBySubject(subject.Id).Count,
                    delegate
                    {
                        selectedUnitId = "";
                        ShowSelectedUnit(rows, selectedUnitId);
                        SetMessage("");
                    });
                rows[""].SetCleared(false);
            }

            foreach (KeyValuePair<UnitDefinition, int> unit in units)
            {
                string unitId = unit.Key.id;
                int questionCount = unit.Value;
                UiListRow row = ui.AddUnitRow(
                    list,
                    unit.Key.displayName,
                    "問題数 " + questionCount,
                    delegate
                    {
                        selectedUnitId = unitId;
                        GameFlowRuntime.Flow.SelectUnit(unitId);
                        ShowSelectedUnit(rows, selectedUnitId);
                        SetMessage(unit.Key.displayName + " を選択しました。");
                    });
                row.SetCleared(IsUnitCleared(unitId));
                rows[unitId] = row;
            }

            ShowSelectedUnit(rows, selectedUnitId);
            BindStrengthSelector(ui, "UnitStrengthSelector").gameObject.SetActive(!isPractice);
            _messageCard = ui.AddPanel("UnitMessageCard").gameObject;
            _messageText = ui.AddLabel("UnitMessage", "");
            SetMessage("");
            ui.AddButton(
                "UnitStartButton",
                isPractice ? "練習を始める" : "この単元で学習を開始",
                delegate
                {
                    if (!isPractice)
                    {
                        StartSelectedUnit();
                    }
                    else if (!countOverlay.Open(
                        subject.Id,
                        selectedUnitId == "" ? null : selectedUnitId))
                    {
                        SetMessage("この範囲には問題がないため開始できません。");
                    }
                });
            ui.AddButton(
                "UnitBackButton",
                "科目選択へ戻る",
                isPractice ? (Action)OpenPracticeSubjectSelect : OpenSubjectSelect);
        }

        /// <summary>現在のライバルの強さを選択欄へ表示し、変更を共有状態へ反映します。</summary>
        private static UiStrengthSelector BindStrengthSelector(ScreenUiBuilder ui, string name)
        {
            UiStrengthSelector selector = ui.Get<UiStrengthSelector>(name);
            selector.Bind(
                GameFlowRuntime.CurrentRivalStrength,
                GameFlowRuntime.SetRivalStrength);
            return selector;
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

        /// <summary>単元を選ぶ通常戦のために、科目選択シーンを開きます。</summary>
        private void OpenSubjectSelect()
        {
            GameFlowRuntime.SetBattleMode(BattleMode.Normal);
            SceneNavigator.Load(SUBJECT_SELECT_SCENE_NAME);
        }

        /// <summary>対戦せずに問題を解く練習の範囲を選ぶために、科目選択シーンを開きます。</summary>
        private void OpenPracticeSubjectSelect()
        {
            GameFlowRuntime.SetBattleMode(BattleMode.Practice);
            SceneNavigator.Load(SUBJECT_SELECT_SCENE_NAME);
        }

        /// <summary>ランダム出題の科目を選ぶために、科目選択シーンを開きます。</summary>
        private void OpenRandomSubjectSelect()
        {
            GameFlowRuntime.SetBattleMode(BattleMode.Random);
            SceneNavigator.Load(SUBJECT_SELECT_SCENE_NAME);
        }

        /// <summary>指定した科目、またはnullなら全科目から出題する戦闘を開始します。</summary>
        private static void StartRandomBattle(string subjectId)
        {
            GameFlowRuntime.SetRandomSubject(subjectId);
            GameFlowRuntime.SetBattleMode(BattleMode.Random);
            SceneNavigator.Load("Battle");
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

        /// <summary>指定した単元の行だけを選択状態で表示します。</summary>
        private static void ShowSelectedUnit(
            Dictionary<string, UiListRow> rows,
            string selectedUnitId)
        {
            foreach (KeyValuePair<string, UiListRow> row in rows)
            {
                row.Value.SetSelected(
                    string.Equals(row.Key, selectedUnitId, StringComparison.Ordinal));
            }
        }

        /// <summary>ホームと単元選択のお知らせを表示し、文がない間はカードごと隠します。</summary>
        private void SetMessage(string message)
        {
            if (_messageText != null)
            {
                _messageText.text = message;
                _messageCard.SetActive(!string.IsNullOrEmpty(message));
            }
        }
    }
}
