using System;
using StudyRPG.Domain;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace StudyRPG.Presentation.Editor
{
    /// <summary>画面と一覧行のPrefabへ、角丸カード、影、ゲージを使った「絵本風」の見た目を適用します。</summary>
    /// <remarks>座標は1080x1920の設計領域の左上を原点とし、右と下を正とします。</remarks>
    internal static partial class ScreenUiPolisher
    {
        private const string SPRITE_FOLDER = "Assets/_Project/Art/Sprites/";
        private const string SHARED_SPRITE_FOLDER = SPRITE_FOLDER + "Ui/";
        private const float SPRITE_RADIUS = 64f;
        private const float SOFT_SHADOW_BLUR = 48f;
        private const float TIGHT_SHADOW_BLUR = 16f;
        private const float SIDE_MARGIN = 40f;
        private const float CONTENT_WIDTH = 1000f;
        private const float CARD_RADIUS = 44f;
        private const float CHOICE_HEIGHT = 132f;
        private const float CHOICE_PITCH = 144f;
        private const float ROW_HEIGHT = 148f;
        private const float GAUGE_BORDER = 5f;
        private const float BACKDROP_SIZE = 6000f;

        /// <summary>主ボタンか、戻るなどの副ボタンかを表します。</summary>
        private enum ButtonKind
        {
            Main,
            Sub
        }

        /// <summary>画面名に対応する配置と見た目を適用します。</summary>
        public static void PolishScreen(GameObject root, TMP_FontAsset font)
        {
            Transform area = root.transform.Find("SafeArea");
            if (area == null)
            {
                throw new InvalidOperationException("画面PrefabにSafeAreaがありません: " + root.name);
            }

            switch (root.name)
            {
                case "Bootstrap":
                    PolishBootstrap(area);
                    break;
                case "Home":
                    PolishHome(area);
                    break;
                case "SubjectSelect":
                    PolishSubjectSelect(area);
                    break;
                case "UnitSelect":
                    PolishUnitSelect(area);
                    break;
                case "Battle":
                    PolishBattle(area);
                    break;
                case "Result":
                    PolishResult(area);
                    break;
                default:
                    throw new InvalidOperationException("見た目が未定義の画面Prefabです: " + root.name);
            }

            ApplyFont(root, font);
        }

        /// <summary>科目または単元の一覧行へ、白い角丸カードの見た目を適用します。</summary>
        public static void PolishListRow(GameObject root, bool isSubject, TMP_FontAsset font)
        {
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(CONTENT_WIDTH, ROW_HEIGHT);
            LayoutElement layout = root.GetComponent<LayoutElement>();
            layout.minHeight = ROW_HEIGHT;
            layout.preferredHeight = ROW_HEIGHT;

            RectTransform content = StyleButton(
                rect, CONTENT_WIDTH, ROW_HEIGHT, 40f, 7f, ButtonKind.Sub, 40f, TIGHT_SHADOW_BLUR);
            Image edge = rect.Find("Edge").GetComponent<Image>();
            Image face = content.Find("Face").GetComponent<Image>();
            UnityEngine.Object.DestroyImmediate(face.GetComponent<UiVerticalGradient>());

            TextMeshProUGUI title = content.Find("Label").GetComponent<TextMeshProUGUI>();
            Place(title.rectTransform, 154f, 12f, 590f, 62f);
            FormatText(title, 40f, UiPalette.Ink, TextAlignmentOptions.Left, true);
            TextMeshProUGUI detail = CreateText(content, "Detail", "習熟度 0%", 30f, UiPalette.Ink);
            UiListRow row = root.AddComponent<UiListRow>();
            row.ConfigureBase(root.GetComponent<Button>(), title, detail, edge, face);

            if (isSubject)
            {
                Transform icon = rect.Find("Icon");
                icon.SetParent(content, false);
                Place((RectTransform)icon, 32f, 20f, 100f, 100f);
                Place(detail.rectTransform, 740f, 18f, 224f, 52f);
                detail.alignment = TextAlignmentOptions.Right;
                UiGauge gauge = CreateGauge(
                    content, "MasteryGauge", 154f, 88f, 810f, 24f, "8FD9F2", "4FA9DE");
                row.ConfigureSubject(icon.GetComponent<Image>(), gauge);
            }
            else
            {
                Place(detail.rectTransform, 154f, 76f, 590f, 48f);
                detail.alignment = TextAlignmentOptions.Left;
                Image mark = CreateShape(
                    content, "SelectionMark", 40f, 30f, 80f, 80f, 40f, UiPalette.GaugeTrack);
                TextMeshProUGUI markLabel = CreateText(
                    mark.transform, "SelectionMarkLabel", "", 52f, Color.white);
                Place(markLabel.rectTransform, 0f, 0f, 80f, 80f);
                markLabel.fontStyle = FontStyles.Bold;
                Image badge = CreateShape(
                    content, "ClearedBadge", 752f, 40f, 212f, 60f, 30f, UiPalette.CorrectEdge);
                TextMeshProUGUI badgeLabel = CreateText(
                    badge.transform, "ClearedBadgeLabel", "クリア済み", 32f, Color.white);
                Place(badgeLabel.rectTransform, 0f, 0f, 212f, 60f);
                badge.gameObject.SetActive(false);
                row.ConfigureUnit(mark, markLabel, badge.gameObject);
            }

            ApplyFont(root, font);
        }

        /// <summary>見た目を適用済みの画面へ、ライバルの強さの選択、作戦、ランダム出題、回答の札を追加します。</summary>
        public static void AddRivalElements(GameObject root, TMP_FontAsset font)
        {
            Transform area = root.transform.Find("SafeArea");
            switch (root.name)
            {
                case "Home":
                    AddHomeRivalElements(area);
                    break;
                case "SubjectSelect":
                    CreateButton(
                        area, "SubjectAllButton", "全科目から出題", 560f, 1724f, 480f, 132f, ButtonKind.Main, 40f)
                        .gameObject.SetActive(false);
                    break;
                case "UnitSelect":
                    RectTransform list = (RectTransform)Find(area, "UnitList");
                    list.sizeDelta = new Vector2(list.sizeDelta.x, 936f);
                    CreateStrengthSelector(area, "UnitStrengthSelector", 1112f);
                    break;
                case "Battle":
                    AddBattleRivalElements(area);
                    break;
                case "Result":
                    Find(area, "ResultCorrectCount").GetComponent<TextMeshProUGUI>().fontSize = 48f;
                    Find(area, "ResultBattleMode").GetComponent<TextMeshProUGUI>().fontSize = 32f;
                    break;
                default:
                    return;
            }

            ApplyFont(root, font);
        }

        /// <summary>ホームの復習戦とランダム出題を横に並べ、その下へ両方で使う強さの選択欄を置きます。</summary>
        private static void AddHomeRivalElements(Transform area)
        {
            ResizeButton(area, "HomeSelectSubjectButton", SIDE_MARGIN, 1136f, CONTENT_WIDTH, 170f);
            RectTransform selectIcon = (RectTransform)Find(area, "SelectIcon");
            selectIcon.anchoredPosition = new Vector2(selectIcon.anchoredPosition.x, -22f);

            ResizeButton(area, "HomeReviewButton", SIDE_MARGIN, 1330f, 488f, 156f);
            Place((RectTransform)Find(area, "ReviewIcon"), 26f, 30f, 88f, 88f);
            Transform reviewLabel = Find(area, "HomeReviewButton").Find("Content/Label");
            Place((RectTransform)reviewLabel, 122f, 4f, 196f, 139f);
            Place((RectTransform)Find(area, "HomeReviewCount"), 324f, 44f, 144f, 60f);
            Place((RectTransform)Find(area, "HomeReviewCountLabel"), 0f, 0f, 144f, 60f);

            RectTransform random = CreateButton(
                area, "HomeRandomButton", "ランダム出題", 552f, 1330f, 488f, 156f, ButtonKind.Sub, 46f);
            Transform randomContent = random.Find("Content");
            CreatePicture(randomContent, "RandomIcon", "decoration_star.png", 30f, 32f, 84f, 84f);
            Place((RectTransform)randomContent.Find("Label"), 122f, 4f, 346f, 139f);

            CreateStrengthSelector(area, "HomeStrengthSelector", 1512f);
            Place((RectTransform)Find(area, "HomeMessageCard"), SIDE_MARGIN, 1804f, CONTENT_WIDTH, 96f);
            Place((RectTransform)Find(area, "HomeMessage"), 70f, 1810f, 940f, 84f);
        }

        /// <summary>見た目を適用済みのボタンを移動し、影、縁、表面、文字の大きさを合わせます。</summary>
        private static void ResizeButton(
            Transform area,
            string name,
            float left,
            float top,
            float width,
            float height)
        {
            RectTransform button = (RectTransform)Find(area, name);
            Vector2 difference = new Vector2(width, height) - button.sizeDelta;
            Place(button, left, top, width, height);
            string[] parts = { "Shadow", "Edge", "Content/Face", "Content/Label" };
            for (int index = 0; index < parts.Length; index++)
            {
                ((RectTransform)button.Find(parts[index])).sizeDelta += difference;
            }
        }

        /// <summary>主または副ボタンの見た目を持つ、新しいボタンを作ります。</summary>
        private static RectTransform CreateButton(
            Transform parent,
            string name,
            string text,
            float left,
            float top,
            float width,
            float height,
            ButtonKind kind,
            float fontSize)
        {
            RectTransform button = CreateRect(parent, name);
            Place(button, left, top, width, height);
            button.gameObject.AddComponent<Button>();
            button.gameObject.AddComponent<Image>();
            CreateText(button, "Label", text, fontSize, UiPalette.SubText);
            StyleButton(button, width, height, 50f, 9f, kind, fontSize, TIGHT_SHADOW_BLUR);
            return button;
        }

        /// <summary>見出しと3つのボタンを持つ、ライバルの強さの選択欄を作ります。</summary>
        private static void CreateStrengthSelector(Transform area, string name, float top)
        {
            const float CARD_HEIGHT = 270f;
            const float BUTTON_WIDTH = 300f;
            const float BUTTON_PITCH = 316f;
            string[] names = { "やさしい", "ふつう", "つよい" };
            Card(area, name, top, CARD_HEIGHT);
            Transform card = Find(area, name);
            TextMeshProUGUI caption = CreateText(card, name + "Caption", "ライバルの強さ", 36f, UiPalette.Ink);
            Place(caption.rectTransform, 40f, 16f, 920f, 56f);
            caption.fontStyle = FontStyles.Bold;

            Button[] buttons = new Button[names.Length];
            Image[] edges = new Image[names.Length];
            Image[] faces = new Image[names.Length];
            TextMeshProUGUI[] labels = new TextMeshProUGUI[names.Length];
            for (int index = 0; index < names.Length; index++)
            {
                RectTransform button = CreateButton(
                    card,
                    name + "Button" + index,
                    names[index],
                    34f + index * BUTTON_PITCH,
                    94f,
                    BUTTON_WIDTH,
                    132f,
                    ButtonKind.Sub,
                    40f);
                Transform content = button.Find("Content");
                buttons[index] = button.GetComponent<Button>();
                edges[index] = button.Find("Edge").GetComponent<Image>();
                faces[index] = content.Find("Face").GetComponent<Image>();
                UnityEngine.Object.DestroyImmediate(faces[index].GetComponent<UiVerticalGradient>());
                labels[index] = content.Find("Label").GetComponent<TextMeshProUGUI>();
            }

            card.gameObject.AddComponent<UiStrengthSelector>().Configure(buttons, edges, faces, labels);
        }

        /// <summary>バトルへ、作戦の欄、ダメージの内訳、選択肢ごとのライバルの札を追加します。</summary>
        private static void AddBattleRivalElements(Transform area)
        {
            AddBattleTactics(area);

            Transform feedback = Find(area, "BattleFeedback");
            Place((RectTransform)feedback, 78f, 594f, 924f, 62f);
            TextMeshProUGUI damage = CreateText(
                area, "BattleDamageDetail", "どちらもダメージなし", 32f, UiPalette.Ink);
            Place(damage.rectTransform, 78f, 660f, 924f, 48f);
            damage.transform.SetSiblingIndex(feedback.GetSiblingIndex() + 1);
            Place((RectTransform)Find(area, "Explanation"), 78f, 712f, 924f, 236f);

            for (int index = 0; index < QuestionCsvSchema.CHOICE_COUNT; index++)
            {
                Transform choice = Find(area, "BattleChoice" + index);
                Transform content = choice.Find("Content");
                RectTransform mark = (RectTransform)content.Find("Mark");
                mark.sizeDelta = new Vector2(mark.sizeDelta.x, 52f);
                Image badge = CreateShape(
                    content, "RivalBadge", 794f, 38f, 176f, 50f, 25f, UiPalette.GaugeFrame);
                TextMeshProUGUI label = CreateText(
                    badge.transform, "RivalBadgeLabel", "ライバル", 30f, Color.white);
                Place(label.rectTransform, 0f, 0f, 176f, 50f);
                badge.gameObject.SetActive(false);
                choice.GetComponent<UiChoiceButton>().ConfigureRival(badge.rectTransform);
            }
        }

        /// <summary>問題と選択肢の間へ、自分とライバルの状態、小さくしたマスコット、3つの作戦ボタンを並べます。</summary>
        private static void AddBattleTactics(Transform area)
        {
            const float BUTTON_WIDTH = 324f;
            const float BUTTON_PITCH = 338f;
            string[] names = { "必殺技", "まもり 残り1", "強気 残り2" };
            string[] details = { "あと3問正解で使用可", "両者ダメージなし", "正解も不正解も1.25倍" };
            RectTransform stage = (RectTransform)Find(area, "BattleStage");
            Place(stage, SIDE_MARGIN, 584f, CONTENT_WIDTH, 372f);
            UnityEngine.Object.DestroyImmediate(stage.Find("StageGlow").gameObject);
            Place((RectTransform)stage.Find("StageCloud"), 400f, 112f, 200f, 90f);
            Place((RectTransform)stage.Find("StageMascot"), 418f, 10f, 164f, 184f);

            UiBattleTactics tactics = stage.gameObject.AddComponent<UiBattleTactics>();
            TextMeshProUGUI playerTitle;
            TextMeshProUGUI playerCombo;
            TextMeshProUGUI playerGauge;
            TextMeshProUGUI rivalTitle;
            TextMeshProUGUI rivalCombo;
            TextMeshProUGUI rivalGauge;
            CreateStateCard(stage, "PlayerStateCard", 0f, "あなた", out playerTitle, out playerCombo, out playerGauge);
            RectTransform rival = CreateStateCard(
                stage, "RivalStateCard", 610f, "ライバル 考え中...", out rivalTitle, out rivalCombo, out rivalGauge);
            // 点が増えても文字が左右に動かないよう、左から書き始める。
            rivalTitle.alignment = TextAlignmentOptions.Left;
            Place(rivalTitle.rectTransform, 56f, 12f, 326f, 54f);
            rival.gameObject.AddComponent<UiRivalThinking>().Configure(rivalTitle);
            tactics.ConfigureStates(
                playerCombo,
                playerGauge,
                rival.Find("RivalStateCardFace").GetComponent<Image>(),
                rivalCombo,
                rivalGauge);

            Button[] buttons = new Button[names.Length];
            Image[] edges = new Image[names.Length];
            Image[] faces = new Image[names.Length];
            TextMeshProUGUI[] labels = new TextMeshProUGUI[names.Length];
            TextMeshProUGUI[] detailLabels = new TextMeshProUGUI[names.Length];
            for (int index = 0; index < names.Length; index++)
            {
                RectTransform button = CreateButton(
                    stage,
                    "TacticButton" + index,
                    names[index],
                    index * BUTTON_PITCH,
                    228f,
                    BUTTON_WIDTH,
                    132f,
                    ButtonKind.Sub,
                    38f);
                Transform content = button.Find("Content");
                buttons[index] = button.GetComponent<Button>();
                edges[index] = button.Find("Edge").GetComponent<Image>();
                faces[index] = content.Find("Face").GetComponent<Image>();
                UnityEngine.Object.DestroyImmediate(faces[index].GetComponent<UiVerticalGradient>());
                labels[index] = content.Find("Label").GetComponent<TextMeshProUGUI>();
                Place(labels[index].rectTransform, 8f, 10f, 308f, 58f);
                detailLabels[index] = CreateText(
                    content, "Detail", details[index], 28f, UiPalette.SubText);
                Place(detailLabels[index].rectTransform, 8f, 70f, 308f, 44f);
            }

            tactics.ConfigureButtons(buttons, edges, faces, labels, detailLabels);
        }

        /// <summary>名前、連続正解、必殺技のゲージを3行で示す、小さなカードを作ります。</summary>
        private static RectTransform CreateStateCard(
            Transform stage,
            string name,
            float left,
            string title,
            out TextMeshProUGUI titleLabel,
            out TextMeshProUGUI comboLabel,
            out TextMeshProUGUI gaugeLabel)
        {
            const float WIDTH = 390f;
            Card(stage, name, 6f, 200f, left, WIDTH);
            Transform card = stage.Find(name);
            titleLabel = CreateText(card, name + "Title", title, 34f, UiPalette.Ink);
            Place(titleLabel.rectTransform, 10f, 12f, WIDTH - 20f, 54f);
            titleLabel.fontStyle = FontStyles.Bold;
            comboLabel = CreateText(card, name + "Combo", "連続正解 なし", 32f, UiPalette.Ink);
            Place(comboLabel.rectTransform, 10f, 72f, WIDTH - 20f, 52f);
            gaugeLabel = CreateText(card, name + "Gauge", "必殺技 ○○○", 32f, UiPalette.Ink);
            Place(gaugeLabel.rectTransform, 10f, 130f, WIDTH - 20f, 52f);
            return (RectTransform)card;
        }

        /// <summary>起動画面を、題名、マスコット、案内カード、操作ボタンの順に並べます。</summary>
        private static void PolishBootstrap(Transform area)
        {
            PlaceImage(area, "BootstrapHero", 290f, 330f, 500f, 520f);
            PlaceImage(area, "BootstrapRainbow", 800f, 700f, 200f, 135f);
            TitleCard(area, null, "BootstrapTitle", 150f, 84f, 150f);
            Card(area, "BootstrapCard", 880f, 300f);
            PlaceLabel(area, "BootstrapStatus", 90f, 910f, 900f, 240f, 42f, UiPalette.Ink);
            PlaceButton(area, "BootstrapRetryButton", SIDE_MARGIN, 1230f, CONTENT_WIDTH, 150f, ButtonKind.Main, 48f);
            PlaceButton(area, "BootstrapQuitButton", 290f, 1420f, 500f, 132f, ButtonKind.Sub, 40f);
        }

        /// <summary>ホームへ、レベルとEXPのカード、主操作、復習件数を並べます。</summary>
        private static void PolishHome(Transform area)
        {
            // 小さなマスコットは大きなマスコットと重複するため隠し、参照だけを残す。
            Find(area, "HomeMascot").gameObject.SetActive(false);
            PlaceImage(area, "HomeHero", 270f, 210f, 540f, 590f);
            TitleCard(area, "HomeTitleCard", "HomeTitle", 48f, 62f, 116f);

            Card(area, "ProgressCard", 830f, 270f);
            Image badge = CreateShape(area, "HomeLevelBadge", 80f, 875f, 180f, 180f, 90f, Color.white);
            SetGradient(badge, "F08DB9", "D14684");
            TextMeshProUGUI caption = CreateText(area, "HomeLevelCaption", "レベル", 30f, Color.white);
            Place(caption.rectTransform, 80f, 884f, 180f, 46f);
            PlaceLabel(area, "HomeLevelLabel", 80f, 926f, 180f, 108f, 68f, Color.white).fontStyle = FontStyles.Bold;
            TextMeshProUGUI expCaption = CreateText(area, "HomeExpCaption", "EXP", 34f, UiPalette.Ink);
            Place(expCaption.rectTransform, 300f, 856f, 200f, 50f);
            expCaption.alignment = TextAlignmentOptions.Left;
            TextMeshProUGUI exp = CreateText(area, "HomeExpLabel", "0 / 100", 34f, UiPalette.Ink);
            Place(exp.rectTransform, 500f, 856f, 500f, 50f);
            exp.alignment = TextAlignmentOptions.Right;
            CreateGauge(area, "HomeExpGauge", 300f, 914f, 700f, 42f, "8FE3F8", "3F9FE0");
            TextMeshProUGUI next = CreateText(area, "HomeNextLevelLabel", "次のレベルまで 100", 32f, UiPalette.Ink);
            Place(next.rectTransform, 500f, 966f, 500f, 48f);
            next.alignment = TextAlignmentOptions.Right;
            CreatePicture(area, "HomeStreakStar", "decoration_star.png", 296f, 1020f, 60f, 60f);
            PlaceLabel(area, "HomeStreakLabel", 368f, 1024f, 632f, 54f, 36f, UiPalette.Ink).alignment =
                TextAlignmentOptions.Left;

            RectTransform select = PlaceButton(
                area, "HomeSelectSubjectButton", SIDE_MARGIN, 1136f, CONTENT_WIDTH, 190f, ButtonKind.Main, 54f);
            CreatePicture(select, "SelectIcon", "icon_open_book.png", 60f, 32f, 116f, 116f);
            RectTransform review = PlaceButton(
                area, "HomeReviewButton", SIDE_MARGIN, 1360f, CONTENT_WIDTH, 156f, ButtonKind.Sub, 46f);
            CreatePicture(review, "ReviewIcon", "icon_diploma_hourglass.png", 68f, 24f, 100f, 100f);
            Image count = CreateShape(
                review, "HomeReviewCount", 790f, 42f, 160f, 64f, 32f, UiPalette.MainBottom);
            TextMeshProUGUI countLabel = CreateText(
                count.transform, "HomeReviewCountLabel", "0問", 34f, Color.white);
            Place(countLabel.rectTransform, 0f, 0f, 160f, 64f);

            Card(area, "HomeMessageCard", 1550f, 96f);
            PlaceLabel(area, "HomeMessage", 70f, 1556f, 940f, 84f, 32f, UiPalette.Ink);
        }

        /// <summary>科目選択へ、9科目がスクロールなしで見える一覧を配置します。</summary>
        private static void PolishSubjectSelect(Transform area)
        {
            TitleCard(area, "SubjectTitleCard", "SubjectTitle", 40f, 54f, 108f);
            PlaceList(area, "SubjectList", 160f, 1520f);
            PlaceButton(area, "SubjectBackButton", 290f, 1724f, 500f, 132f, ButtonKind.Sub, 40f);
        }

        /// <summary>単元選択へ、科目選択とそろえた一覧と主操作を配置します。</summary>
        private static void PolishUnitSelect(Transform area)
        {
            TitleCard(area, "UnitTitleCard", "UnitTitle", 40f, 48f, 108f);
            PlaceList(area, "UnitList", 160f, 1200f);
            Card(area, "UnitMessageCard", 1400f, 96f);
            PlaceLabel(area, "UnitMessage", 70f, 1406f, 940f, 84f, 34f, UiPalette.Ink);
            PlaceButton(area, "UnitStartButton", SIDE_MARGIN, 1530f, CONTENT_WIDTH, 150f, ButtonKind.Main, 48f);
            PlaceButton(area, "UnitBackButton", 290f, 1724f, 500f, 132f, ButtonKind.Sub, 40f);
        }

        /// <summary>バトルへ、HPゲージ、問題、マスコットまたは解説、選択肢、中断ダイアログを配置します。</summary>
        private static void PolishBattle(Transform area)
        {
            Card(area, "BattleHeaderCard", 24f, 226f);
            TextMeshProUGUI title = PlaceLabel(area, "BattleTitle", 74f, 34f, 700f, 70f, 42f, UiPalette.TitlePink);
            title.alignment = TextAlignmentOptions.Left;
            title.fontStyle = FontStyles.Bold;
            CreateShape(area, "BattleProgressBadge", 800f, 42f, 210f, 58f, 29f, UiPalette.SubBottom);
            PlaceLabel(area, "BattleProgress", 800f, 42f, 210f, 58f, 32f, UiPalette.Ink);
            PlaceLabel(area, "BattlePlayerHp", 74f, 112f, 450f, 50f, 34f, UiPalette.Ink).alignment =
                TextAlignmentOptions.Left;
            PlaceLabel(area, "BattleEnemyHp", 556f, 112f, 450f, 50f, 34f, UiPalette.Ink).alignment =
                TextAlignmentOptions.Right;
            CreateGauge(area, "BattlePlayerHpGauge", 74f, 168f, 450f, 44f, "A5EFA0", "43B866");
            CreateGauge(area, "BattleEnemyHpGauge", 556f, 168f, 450f, 44f, "FFB0A0", "E24B4B");

            Card(area, "QuestionCard", 268f, 306f);
            PlaceScroll(area, "Problem", 72f, 296f, 936f, 250f, 48f);
            CreateBattleStage(area);
            Card(area, "FeedbackCard", 590f, 366f);
            PlaceLabel(area, "BattleFeedback", 78f, 600f, 924f, 62f, 42f, UiPalette.WrongText).fontStyle =
                FontStyles.Bold;
            PlaceScroll(area, "Explanation", 78f, 662f, 924f, 284f, 32f);

            for (int index = 0; index < QuestionCsvSchema.CHOICE_COUNT; index++)
            {
                PolishChoice(area, index);
            }

            PlaceButton(area, "BattleNextButton", SIDE_MARGIN, 1722f, CONTENT_WIDTH, 140f, ButtonKind.Main, 46f);
            PlaceButton(area, "BattleFinishButton", SIDE_MARGIN, 1722f, CONTENT_WIDTH, 140f, ButtonKind.Main, 46f);
            PlaceButton(area, "BattleBackButton", 290f, 1722f, 500f, 132f, ButtonKind.Sub, 40f);

            Card(area, "AbortConfirmationCard", 630f, 620f, 100f, 880f);
            Transform dialog = Find(area, "AbortConfirmationCard");
            Image backdrop = CreateShape(
                dialog,
                "AbortBackdrop",
                440f - BACKDROP_SIZE * 0.5f,
                310f - BACKDROP_SIZE * 0.5f,
                BACKDROP_SIZE,
                BACKDROP_SIZE,
                0f,
                new Color32(45, 32, 80, 130));
            backdrop.raycastTarget = true;
            backdrop.transform.SetAsFirstSibling();
            PlaceLabel(area, "BattleAbortTitle", 140f, 680f, 800f, 80f, 48f, UiPalette.Ink).fontStyle =
                FontStyles.Bold;
            PlaceLabel(area, "BattleAbortDescription", 140f, 776f, 800f, 100f, 34f, UiPalette.Ink);
            PlaceButton(area, "BattleAbortNoButton", 150f, 910f, 780f, 136f, ButtonKind.Main, 44f);
            PlaceButton(area, "BattleAbortYesButton", 150f, 1074f, 780f, 132f, ButtonKind.Sub, 40f);
        }

        /// <summary>回答前に解説カードの場所へ出す、雲に乗ったマスコットを作ります。</summary>
        private static void CreateBattleStage(Transform area)
        {
            RectTransform stage = CreateRect(area, "BattleStage");
            Place(stage, 300f, 584f, 480f, 372f);
            CreateShadow(stage, "StageGlow", 480f, 372f, 100f, SOFT_SHADOW_BLUR, 0f, new Color(1f, 1f, 1f, 0.6f));
            CreatePicture(stage, "StageCloud", "decoration_cloud.png", 40f, 212f, 400f, 160f);
            CreatePicture(stage, "StageMascot", "mascot_study.png", 90f, 6f, 300f, 350f);
        }

        /// <summary>選択肢へ、番号、枠、正誤の印を付けます。</summary>
        private static void PolishChoice(Transform area, int index)
        {
            const float RADIUS = 50f;
            const float BORDER = 5f;
            const float DEPTH = 6f;
            float top = 972f + index * CHOICE_PITCH;
            string name = "BattleChoice" + index;
            RectTransform content = PlaceButton(
                area, name, SIDE_MARGIN, top, CONTENT_WIDTH, CHOICE_HEIGHT, ButtonKind.Sub, 38f, TIGHT_SHADOW_BLUR);
            Transform button = Find(area, name);
            Image edge = button.Find("Edge").GetComponent<Image>();
            Image face = content.Find("Face").GetComponent<Image>();
            UnityEngine.Object.DestroyImmediate(face.GetComponent<UiVerticalGradient>());
            Place(face.rectTransform, BORDER, BORDER, CONTENT_WIDTH - 2f * BORDER, CHOICE_HEIGHT - 2f * BORDER - DEPTH);
            SetRadius(face, RADIUS - BORDER, SPRITE_RADIUS);

            TextMeshProUGUI label = content.Find("Label").GetComponent<TextMeshProUGUI>();
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(122f, 12f);
            label.rectTransform.offsetMax = new Vector2(-24f, -6f);
            FormatText(label, 38f, UiPalette.Ink, TextAlignmentOptions.Left, false);

            Image badge = CreateShape(content, "Number", 28f, 25f, 76f, 76f, 38f, UiPalette.ChoiceBadge);
            TextMeshProUGUI number = CreateText(
                badge.transform, "NumberLabel", (index + 1).ToString(), 42f, Color.white);
            Place(number.rectTransform, 0f, 0f, 76f, 76f);
            number.fontStyle = FontStyles.Bold;
            TextMeshProUGUI mark = CreateText(content, "Mark", "○ 正解", 34f, UiPalette.CorrectText);
            Place(mark.rectTransform, 694f, 6f, 276f, 114f);
            mark.alignment = TextAlignmentOptions.Right;
            mark.fontStyle = FontStyles.Bold;
            mark.gameObject.SetActive(false);

            UiChoiceButton choice = button.gameObject.AddComponent<UiChoiceButton>();
            choice.Configure(edge, face, badge, label, mark);

            // 回答後の色はUiChoiceButtonが決めるため、無効時の色を重ねない。
            Button component = button.GetComponent<Button>();
            ColorBlock colors = component.colors;
            colors.disabledColor = Color.white;
            component.colors = colors;
        }

        /// <summary>結果画面へ、勝敗、マスコット、成長、広げた振り返り、操作を配置します。</summary>
        private static void PolishResult(Transform area)
        {
            CreatePicture(area, "ResultVictoryMascot", "mascot_joy.png", 390f, 168f, 300f, 316f);
            CreatePicture(area, "ResultDefeatMascot", "mascot_study.png", 390f, 168f, 300f, 316f);
            TitleCard(area, "ResultTitleCard", "ResultTitle", 36f, 66f, 116f);

            Card(area, "ResultSummaryCard", 496f, 400f);
            PlaceLabel(area, "ResultCorrectCount", 80f, 506f, 920f, 82f, 54f, UiPalette.Ink).fontStyle =
                FontStyles.Bold;
            PlaceLabel(area, "ResultBattleMode", 80f, 588f, 920f, 54f, 36f, UiPalette.Ink);
            PlaceLabel(area, "ResultGainedExp", 80f, 656f, 430f, 60f, 40f, UiPalette.TitlePink).alignment =
                TextAlignmentOptions.Left;
            Image levelUp = CreateShape(
                area, "ResultLevelUpBadge", 580f, 652f, 420f, 68f, 34f, UiPalette.MainBottom);
            levelUp.gameObject.SetActive(false);
            PlaceLabel(area, "ResultLevelUp", 580f, 652f, 420f, 68f, 38f, Color.white).fontStyle =
                FontStyles.Bold;
            PlaceLabel(area, "ResultLevel", 80f, 736f, 920f, 56f, 36f, UiPalette.Ink);
            CreateGauge(area, "ResultExpGauge", 80f, 804f, 920f, 44f, "8FE3F8", "3F9FE0");
            Card(area, "ResultStatusCard", 690f, 150f, 80f, 920f);
            Find(area, "ResultStatusCardFace").GetComponent<Image>().color = UiPalette.WrongFace;
            PlaceLabel(area, "ResultStatus", 100f, 700f, 880f, 130f, 38f, UiPalette.WrongText);

            Card(area, "ResultReviewCard", 920f, 590f);
            PlaceScroll(area, "IncorrectReview", 72f, 942f, 936f, 546f, 34f);
            PlaceButton(area, "ResultRetryButton", SIDE_MARGIN, 1540f, CONTENT_WIDTH, 150f, ButtonKind.Main, 48f);
            PlaceButton(area, "ResultUnitSelectButton", SIDE_MARGIN, 1722f, 488f, 132f, ButtonKind.Sub, 40f);
            PlaceButton(area, "ResultHomeButton", 552f, 1722f, 488f, 132f, ButtonKind.Sub, 40f);
        }

        /// <summary>題名のカードとラベルを中央の角丸の札として配置します。</summary>
        private static void TitleCard(
            Transform area,
            string cardName,
            string labelName,
            float top,
            float fontSize,
            float height)
        {
            Card(area, cardName ?? labelName + "Card", top, height, 110f, 860f);
            TextMeshProUGUI label = PlaceLabel(
                area, labelName, 130f, top, 820f, height, fontSize, UiPalette.TitlePink);
            label.fontStyle = FontStyles.Bold;
        }

        /// <summary>白い角丸カードを影付きで配置します。既存の要素がなければ作成します。</summary>
        private static void Card(
            Transform area,
            string name,
            float top,
            float height,
            float left = SIDE_MARGIN,
            float width = CONTENT_WIDTH)
        {
            Transform existing = FindOrNull(area, name);
            RectTransform card = existing == null
                ? CreateRect(area, name)
                : (RectTransform)existing;
            card.SetParent(area, false);
            card.SetAsLastSibling();
            Place(card, left, top, width, height);
            MakeTransparent(card);
            float radius = Mathf.Min(CARD_RADIUS, height * 0.5f);
            CreateShadow(card, name + "Shadow", width, height, radius, SOFT_SHADOW_BLUR, 10f, UiPalette.SoftShadow);
            CreateShape(card, name + "Face", 0f, 0f, width, height, radius, UiPalette.CardWhite);
        }

        /// <summary>既存のラベルをカードの外へ出し、位置と書式を設定して最前面へ移します。</summary>
        private static TextMeshProUGUI PlaceLabel(
            Transform area,
            string name,
            float left,
            float top,
            float width,
            float height,
            float fontSize,
            Color color)
        {
            Transform element = Find(area, name);
            element.SetParent(area, false);
            element.SetAsLastSibling();
            Place((RectTransform)element, left, top, width, height);
            TextMeshProUGUI label = element.GetComponent<TextMeshProUGUI>();
            FormatText(label, fontSize, color, TextAlignmentOptions.Center, false);
            label.raycastTarget = false;
            return label;
        }

        /// <summary>既存の画像を縦横比を保って配置します。</summary>
        private static void PlaceImage(
            Transform area,
            string name,
            float left,
            float top,
            float width,
            float height)
        {
            Transform element = Find(area, name);
            element.SetAsLastSibling();
            Place((RectTransform)element, left, top, width, height);
            Image image = element.GetComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        /// <summary>スクロールできる文章欄を透明にし、カードの内側へ配置します。</summary>
        private static void PlaceScroll(
            Transform area,
            string name,
            float left,
            float top,
            float width,
            float height,
            float fontSize)
        {
            Transform element = Find(area, name);
            element.SetAsLastSibling();
            Place((RectTransform)element, left, top, width, height);
            MakeTransparent(element);
            TextMeshProUGUI label =
                element.GetComponent<ScrollRect>().content.GetComponent<TextMeshProUGUI>();
            label.fontSize = fontSize;
            label.color = UiPalette.Ink;
        }

        /// <summary>一覧を配置し、行の影が左右で切れないよう内側に余白を設けます。</summary>
        private static void PlaceList(Transform area, string name, float top, float height)
        {
            const int SHADOW_PADDING = 20;
            Transform element = Find(area, name);
            element.SetAsLastSibling();
            Place(
                (RectTransform)element,
                SIDE_MARGIN - SHADOW_PADDING,
                top,
                CONTENT_WIDTH + 2 * SHADOW_PADDING,
                height);
            MakeTransparent(element);
            VerticalLayoutGroup layout = element.GetComponentInChildren<VerticalLayoutGroup>(true);
            layout.spacing = 18f;
            layout.padding = new RectOffset(SHADOW_PADDING, SHADOW_PADDING, 12, 12);
        }

        /// <summary>既存のボタンを配置し、主または副ボタンの見た目を適用します。</summary>
        private static RectTransform PlaceButton(
            Transform area,
            string name,
            float left,
            float top,
            float width,
            float height,
            ButtonKind kind,
            float fontSize,
            float shadowBlur = SOFT_SHADOW_BLUR)
        {
            RectTransform button = (RectTransform)Find(area, name);
            button.SetParent(area, false);
            button.SetAsLastSibling();
            Place(button, left, top, width, height);
            float radius = Mathf.Min(shadowBlur == TIGHT_SHADOW_BLUR ? 50f : 64f, height * 0.5f);
            return StyleButton(button, width, height, radius, 9f, kind, fontSize, shadowBlur);
        }

        /// <summary>ボタンを影、縁、沈む表面に分け、押したときの動きと配色を設定します。</summary>
        private static RectTransform StyleButton(
            RectTransform root,
            float width,
            float height,
            float radius,
            float depth,
            ButtonKind kind,
            float fontSize,
            float shadowBlur)
        {
            bool isMain = kind == ButtonKind.Main;
            MakeTransparent(root);
            root.GetComponent<Image>().raycastTarget = true;
            CreateShadow(root, "Shadow", width, height, radius, shadowBlur, 6f, UiPalette.SoftShadow);
            CreateShape(root, "Edge", 0f, 0f, width, height, radius, isMain ? UiPalette.MainEdge : UiPalette.SubEdge);

            RectTransform content = CreateRect(root, "Content");
            content.anchorMin = Vector2.zero;
            content.anchorMax = Vector2.one;
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            Image face = CreateShape(content, "Face", 0f, 0f, width, height - depth, radius, Color.white);
            UiVerticalGradient gradient = face.gameObject.AddComponent<UiVerticalGradient>();
            gradient.SetColors(
                isMain ? UiPalette.MainTop : UiPalette.SubTop,
                isMain ? UiPalette.MainBottom : UiPalette.SubBottom);

            Transform label = root.Find("Label");
            label.SetParent(content, false);
            Place((RectTransform)label, 24f, 4f, width - 48f, height - depth - 8f);
            TextMeshProUGUI text = label.GetComponent<TextMeshProUGUI>();
            FormatText(text, fontSize, isMain ? Color.white : UiPalette.SubText, TextAlignmentOptions.Center, true);
            text.raycastTarget = false;

            // 表面の色は図形側だけで決め、Buttonの配色は白を基準にして二重に掛かるのを防ぐ。
            Button button = root.GetComponent<Button>();
            button.targetGraphic = face;
            ColorBlock colors = ColorBlock.defaultColorBlock;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color32(232, 224, 238, 255);
            colors.disabledColor = new Color32(205, 200, 214, 255);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            UiButtonPress press = root.gameObject.AddComponent<UiButtonPress>();
            press.Configure(button, content, depth - 2f);
            return content;
        }

        /// <summary>縁取りした溝と、光沢のある塗りを持つゲージを作ります。</summary>
        private static UiGauge CreateGauge(
            Transform parent,
            string name,
            float left,
            float top,
            float width,
            float height,
            string topColor,
            string bottomColor)
        {
            Image frame = CreateShape(
                parent, name, left, top, width, height, height * 0.5f, UiPalette.GaugeFrame);
            float innerHeight = height - 2f * GAUGE_BORDER;
            Image track = CreateShape(
                frame.transform,
                "Track",
                GAUGE_BORDER,
                GAUGE_BORDER,
                width - 2f * GAUGE_BORDER,
                innerHeight,
                innerHeight * 0.5f,
                UiPalette.GaugeTrack);
            Image fill = CreateShape(
                track.transform, "Fill", 0f, 0f, width * 0.5f, innerHeight, innerHeight * 0.5f, Color.white);
            SetGradient(fill, topColor, bottomColor);
            UiGauge gauge = frame.gameObject.AddComponent<UiGauge>();
            gauge.Configure(track.rectTransform, fill.rectTransform);
            return gauge;
        }

        /// <summary>角丸の単色図形を作ります。半径0では四角形になります。</summary>
        private static Image CreateShape(
            Transform parent,
            string name,
            float left,
            float top,
            float width,
            float height,
            float radius,
            Color color)
        {
            RectTransform rect = CreateRect(parent, name);
            Place(rect, left, top, width, height);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            if (radius > 0f)
            {
                image.sprite = LoadSprite(SHARED_SPRITE_FOLDER + "ui_round.png");
                image.type = Image.Type.Sliced;
                SetRadius(image, radius, SPRITE_RADIUS);
            }

            return image;
        }

        /// <summary>ぼかした影または光を、対象の図形より外側へ広げて作ります。</summary>
        private static void CreateShadow(
            Transform parent,
            string name,
            float width,
            float height,
            float radius,
            float spriteBlur,
            float offsetY,
            Color color)
        {
            float blur = spriteBlur * radius / SPRITE_RADIUS;
            RectTransform rect = CreateRect(parent, name);
            Place(rect, -blur, offsetY - blur, width + 2f * blur, height + 2f * blur);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = LoadSprite(
                SHARED_SPRITE_FOLDER +
                (spriteBlur == TIGHT_SHADOW_BLUR ? "ui_shadow_tight.png" : "ui_shadow.png"));
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
            SetRadius(image, radius, SPRITE_RADIUS);
        }

        /// <summary>装飾用の既存イラストを縦横比を保って配置します。</summary>
        private static void CreatePicture(
            Transform parent,
            string name,
            string fileName,
            float left,
            float top,
            float width,
            float height)
        {
            RectTransform rect = CreateRect(parent, name);
            Place(rect, left, top, width, height);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = LoadSprite(SPRITE_FOLDER + fileName);
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        /// <summary>中央揃えのテキストを作ります。</summary>
        private static TextMeshProUGUI CreateText(
            Transform parent,
            string name,
            string value,
            float fontSize,
            Color color)
        {
            RectTransform rect = CreateRect(parent, name);
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = value;
            text.raycastTarget = false;
            FormatText(text, fontSize, color, TextAlignmentOptions.Center, false);
            return text;
        }

        /// <summary>空のRectTransformを親の最前面へ追加します。</summary>
        private static RectTransform CreateRect(Transform parent, string name)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.layer = parent.gameObject.layer;
            gameObject.transform.SetParent(parent, false);
            return (RectTransform)gameObject.transform;
        }

        /// <summary>親の左上を原点として、位置と大きさを設定します。</summary>
        private static void Place(RectTransform rect, float left, float top, float width, float height)
        {
            Vector2 topLeft = new Vector2(0f, 1f);
            rect.anchorMin = topLeft;
            rect.anchorMax = topLeft;
            rect.pivot = topLeft;
            rect.localScale = Vector3.one;
            rect.anchoredPosition = new Vector2(left, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        /// <summary>文字の大きさ、色、揃え、太さを設定します。</summary>
        private static void FormatText(
            TextMeshProUGUI text,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment,
            bool isBold)
        {
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = isBold ? FontStyles.Bold : FontStyles.Normal;
        }

        /// <summary>共通の角丸画像を、指定した半径になる倍率で表示します。</summary>
        private static void SetRadius(Image image, float radius, float spriteRadius)
        {
            image.pixelsPerUnitMultiplier = spriteRadius / radius;
        }

        /// <summary>図形へ、16進表記の上下2色のグラデーションを設定します。</summary>
        private static void SetGradient(Image image, string topColor, string bottomColor)
        {
            Color top;
            Color bottom;
            ColorUtility.TryParseHtmlString("#" + topColor, out top);
            ColorUtility.TryParseHtmlString("#" + bottomColor, out bottom);
            image.gameObject.AddComponent<UiVerticalGradient>().SetColors(top, bottom);
        }

        /// <summary>要素自身のImageを透明にし、見た目を子の図形だけで描くようにします。</summary>
        private static void MakeTransparent(Transform element)
        {
            Image image = element.GetComponent<Image>();
            if (image == null)
            {
                image = element.gameObject.AddComponent<Image>();
                image.raycastTarget = false;
            }

            image.sprite = null;
            image.color = Color.clear;
        }

        /// <summary>全テキストへ表示用フォントを設定します。</summary>
        private static void ApplyFont(GameObject root, TMP_FontAsset font)
        {
            TextMeshProUGUI[] labels = root.GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int index = 0; index < labels.Length; index++)
            {
                labels[index].font = font;
            }
        }

        /// <summary>名前が一致する子孫を返し、なければ対象名を含む例外にします。</summary>
        private static Transform Find(Transform parent, string name)
        {
            Transform element = FindOrNull(parent, name);
            if (element == null)
            {
                throw new InvalidOperationException("見た目を調整する要素が見つかりません: " + name);
            }

            return element;
        }

        /// <summary>名前が一致する子孫を返し、なければnullを返します。</summary>
        private static Transform FindOrNull(Transform parent, string name)
        {
            Transform[] elements = parent.GetComponentsInChildren<Transform>(true);
            for (int index = 0; index < elements.Length; index++)
            {
                if (string.Equals(elements[index].name, name, StringComparison.Ordinal))
                {
                    return elements[index];
                }
            }

            return null;
        }

        /// <summary>Spriteを読み込み、なければパスを含む例外にします。</summary>
        private static Sprite LoadSprite(string path)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                throw new InvalidOperationException("見た目に使うSpriteがありません: " + path);
            }

            return sprite;
        }
    }
}
