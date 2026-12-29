using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StudyRPG.Presentation.Editor
{
    /// <summary>版8で加える、練習、バッジ、設定の部品を作ります。</summary>
    internal static partial class ScreenUiPolisher
    {
        private const float SCREEN_WIDTH = 1080f;
        private const float SCREEN_HEIGHT = 1920f;
        private const float DIALOG_LEFT = 80f;
        private const float DIALOG_WIDTH = 920f;
        private const float DIALOG_BUTTON_LEFT = 130f;
        private const float DIALOG_BUTTON_WIDTH = 820f;

        private static readonly string[] SubjectIconFiles =
        {
            "icon_ruler_compass.png",
            "icon_open_book.png",
            "icon_speech_medal.png",
            "icon_diploma_hourglass.png",
            "icon_globe_shield.png",
            "icon_lightbulb.png",
            "icon_flask.png",
            "icon_palette.png",
            "icon_computer.png"
        };

        // BadgeKindの順です。科目のバッジは科目アイコンを使うため、先頭は使いません。
        private static readonly string[] BadgeKindIconFiles =
        {
            "decoration_star.png",
            "decoration_castle.png",
            "decoration_star.png",
            "decoration_moon.png",
            "decoration_rainbow.png",
            "mascot_cheering.png",
            "mascot_joy.png"
        };

        /// <summary>ライバルの部品まで適用済みの画面へ、練習、バッジ、設定の部品を追加します。</summary>
        public static void AddPracticeElements(GameObject root, TMP_FontAsset font)
        {
            Transform area = root.transform.Find("SafeArea");
            switch (root.name)
            {
                case "Home":
                    AddHomePracticeElements(area);
                    CreateBadgeOverlay(area);
                    CreateSettingsOverlay(area);
                    break;
                case "SubjectSelect":
                case "UnitSelect":
                    CreatePracticeCountOverlay(area);
                    break;
                case "Battle":
                    AddPracticeScreenElements(area);
                    break;
                case "Result":
                    CreateResultBadgeCard(area);
                    break;
                default:
                    return;
            }

            ApplyFont(root, font);
        }

        /// <summary>対戦と練習を同じ大きさで並べ、マスコットの左右へバッジと設定を置きます。</summary>
        private static void AddHomePracticeElements(Transform area)
        {
            ResizeButton(area, "HomeSelectSubjectButton", SIDE_MARGIN, 1136f, 488f, 170f);
            Place((RectTransform)Find(area, "SelectIcon"), 30f, 27f, 104f, 104f);
            Transform selectLabel = Find(area, "HomeSelectSubjectButton").Find("Content/Label");
            Place((RectTransform)selectLabel, 140f, 4f, 324f, 153f);

            Transform practice = CreateButton(
                area, "HomePracticeButton", "練習する", 552f, 1136f, 488f, 170f, ButtonKind.Sub, 54f)
                .Find("Content");
            CreatePicture(practice, "PracticeIcon", "mascot_study.png", 30f, 22f, 104f, 118f);
            Place((RectTransform)practice.Find("Label"), 140f, 4f, 324f, 153f);

            Transform badge = CreateButton(
                area, "HomeBadgeButton", "バッジ", SIDE_MARGIN, 200f, 214f, 204f, ButtonKind.Sub, 38f)
                .Find("Content");
            CreatePicture(badge, "HomeBadgeIcon", "decoration_star.png", 64f, 8f, 86f, 78f);
            Place((RectTransform)badge.Find("Label"), 8f, 86f, 198f, 60f);
            TextMeshProUGUI count = CreateText(badge, "HomeBadgeCount", "0 / 26", 32f, UiPalette.Ink);
            Place(count.rectTransform, 8f, 144f, 198f, 50f);
            CreateButton(
                area, "HomeSettingsButton", "設定", 826f, 200f, 214f, 132f, ButtonKind.Sub, 38f);
        }

        /// <summary>画面全体を暗くして下の操作を止める、非表示の重ね画面を作ります。</summary>
        private static RectTransform CreateOverlay(Transform area, string name)
        {
            RectTransform overlay = CreateRect(area, name);
            Place(overlay, 0f, 0f, SCREEN_WIDTH, SCREEN_HEIGHT);
            CreateShape(
                overlay,
                name + "Backdrop",
                (SCREEN_WIDTH - BACKDROP_SIZE) * 0.5f,
                (SCREEN_HEIGHT - BACKDROP_SIZE) * 0.5f,
                BACKDROP_SIZE,
                BACKDROP_SIZE,
                0f,
                new Color32(45, 32, 80, 150)).raycastTarget = true;
            overlay.gameObject.SetActive(false);
            return overlay;
        }

        /// <summary>重ね画面の中へ、文字を作って配置します。</summary>
        private static TextMeshProUGUI CreateLabel(
            Transform parent,
            string name,
            float left,
            float top,
            float width,
            float height,
            float fontSize,
            Color color)
        {
            TextMeshProUGUI label = CreateText(parent, name, "", fontSize, color);
            Place(label.rectTransform, left, top, width, height);
            label.textWrappingMode = TextWrappingModes.Normal;
            return label;
        }

        /// <summary>重ね画面の中へ、見出し付きのカードを作ります。</summary>
        private static void CreateDialog(
            Transform parent,
            string name,
            float top,
            float height)
        {
            Card(parent, name + "Card", top, height, DIALOG_LEFT, DIALOG_WIDTH);
            CreateLabel(
                parent, name + "Title", DIALOG_BUTTON_LEFT, top + 36f, DIALOG_BUTTON_WIDTH, 80f, 48f, UiPalette.TitlePink)
                .fontStyle = FontStyles.Bold;
        }

        /// <summary>ダイアログの幅に合わせたボタンを作ります。</summary>
        private static RectTransform CreateDialogButton(
            Transform parent,
            string name,
            float top,
            ButtonKind kind)
        {
            return CreateButton(
                parent, name, "", DIALOG_BUTTON_LEFT, top, DIALOG_BUTTON_WIDTH, 136f, kind, 44f);
        }

        /// <summary>設定の、最初のページ、2段階のリセット確認、復元の確認を作ります。</summary>
        private static void CreateSettingsOverlay(Transform area)
        {
            RectTransform overlay = CreateOverlay(area, "SettingsOverlay");

            RectTransform menu = CreatePage(overlay, "SettingsMenuPage");
            CreateDialog(menu, "SettingsMenu", 480f, 880f);
            CreateDialogButton(menu, "SettingsResetButton", 630f, ButtonKind.Sub);
            CreateDialogButton(menu, "SettingsRestoreButton", 806f, ButtonKind.Sub);
            CreateLabel(menu, "SettingsRestoreTime", 130f, 952f, 820f, 56f, 32f, UiPalette.Ink);
            CreateLabel(menu, "SettingsStatus", 110f, 1030f, 860f, 110f, 34f, UiPalette.WrongText);
            CreateDialogButton(menu, "SettingsCloseButton", 1164f, ButtonKind.Main);

            RectTransform reset = CreatePage(overlay, "SettingsResetPage");
            CreateDialog(reset, "SettingsReset", 360f, 1140f);
            CreateLabel(reset, "SettingsResetBody", 130f, 500f, 820f, 620f, 36f, UiPalette.Ink)
                .alignment = TextAlignmentOptions.Left;
            CreateDialogButton(reset, "SettingsResetCancelButton", 1150f, ButtonKind.Main);
            CreateDialogButton(reset, "SettingsResetNextButton", 1324f, ButtonKind.Sub);

            // 1ページ目の「進む」と同じ場所には「やめる」を置き、続けて押しても先へ進まないようにする。
            RectTransform hold = CreatePage(overlay, "SettingsHoldPage");
            CreateDialog(hold, "SettingsHold", 760f, 740f);
            CreateLabel(hold, "SettingsHoldBody", 130f, 890f, 820f, 160f, 38f, UiPalette.Ink);
            RectTransform holdButton =
                CreateDialogButton(hold, "SettingsHoldButton", 1090f, ButtonKind.Sub);
            Transform holdContent = holdButton.Find("Content");
            Place((RectTransform)holdContent.Find("Label"), 24f, 8f, 772f, 70f);
            holdContent.Find("Label").GetComponent<TextMeshProUGUI>().color = UiPalette.WrongText;
            holdButton.gameObject.AddComponent<UiHoldButton>().Configure(CreateGauge(
                holdContent, "SettingsHoldGauge", 60f, 82f, 700f, 30f, "FFB0A0", "E24B4B"));
            CreateDialogButton(hold, "SettingsHoldCancelButton", 1324f, ButtonKind.Main);

            RectTransform restore = CreatePage(overlay, "SettingsRestorePage");
            CreateDialog(restore, "SettingsRestore", 560f, 940f);
            CreateLabel(restore, "SettingsRestoreBody", 130f, 700f, 820f, 420f, 36f, UiPalette.Ink)
                .alignment = TextAlignmentOptions.Left;
            CreateDialogButton(restore, "SettingsRestoreCancelButton", 1150f, ButtonKind.Main);
            CreateDialogButton(restore, "SettingsRestoreConfirmButton", 1324f, ButtonKind.Sub);
        }

        /// <summary>設定の中で切り替える、画面と同じ大きさのページを作ります。</summary>
        private static RectTransform CreatePage(Transform overlay, string name)
        {
            RectTransform page = CreateRect(overlay, name);
            Place(page, 0f, 0f, SCREEN_WIDTH, SCREEN_HEIGHT);
            return page;
        }

        /// <summary>練習の問題数を選ぶ重ね画面を作ります。</summary>
        private static void CreatePracticeCountOverlay(Transform area)
        {
            RectTransform overlay = CreateOverlay(area, "PracticeCountOverlay");
            CreateDialog(overlay, "PracticeCount", 520f, 800f);
            CreateLabel(overlay, "PracticeCountRange", 110f, 640f, 860f, 100f, 36f, UiPalette.Ink);
            CreateDialogButton(overlay, "PracticeShortButton", 770f, ButtonKind.Main);
            CreateDialogButton(overlay, "PracticeAllButton", 940f, ButtonKind.Main);
            CreateDialogButton(overlay, "PracticeCountCancelButton", 1130f, ButtonKind.Sub);
        }

        /// <summary>バッジの一覧と、行のひな型を作ります。</summary>
        private static void CreateBadgeOverlay(Transform area)
        {
            RectTransform overlay = CreateOverlay(area, "BadgeOverlay");
            AddBadgeIcons(overlay.gameObject);
            Card(overlay, "BadgeOverlayCard", 40f, 1840f);
            CreateLabel(overlay, "BadgeOverlayTitle", 90f, 66f, 900f, 80f, 52f, UiPalette.TitlePink)
                .fontStyle = FontStyles.Bold;
            CreateLabel(overlay, "BadgeOverlaySummary", 90f, 146f, 900f, 56f, 34f, UiPalette.Ink);

            RectTransform list = CreateRect(overlay, "BadgeList");
            Place(list, 60f, 220f, 960f, 1450f);
            // 何もない場所をなぞっても動くよう、透明な面で入力を受ける。
            CreateShape(list, "BadgeListTouchArea", 0f, 0f, 960f, 1450f, 0f, Color.clear).raycastTarget = true;
            RectTransform viewport = CreateRect(list, "Viewport");
            Place(viewport, 0f, 0f, 960f, 1450f);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = CreateRect(viewport, "Content");
            Place(content, 0f, 0f, 960f, 0f);
            VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 16f;
            layout.padding = new RectOffset(16, 16, 10, 16);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit =
                ContentSizeFitter.FitMode.PreferredSize;
            ScrollRect scroll = list.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40f;
            CreateBadgeRowTemplate(content);

            CreateButton(
                overlay, "BadgeCloseButton", "閉じる", 290f, 1706f, 500f, 136f, ButtonKind.Main, 44f);
        }

        /// <summary>絵柄、名前、条件、進み具合を持つ、非表示の行のひな型を作ります。</summary>
        private static void CreateBadgeRowTemplate(Transform content)
        {
            const float WIDTH = 928f;
            const float HEIGHT = 156f;
            RectTransform row = CreateRect(content, "BadgeRowTemplate");
            Place(row, 0f, 0f, WIDTH, HEIGHT);
            LayoutElement layout = row.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = HEIGHT;
            layout.preferredHeight = HEIGHT;
            CreateShape(row, "Edge", 0f, 0f, WIDTH, HEIGHT, 36f, UiPalette.SubEdge);
            Image face = CreateShape(row, "Face", 4f, 4f, WIDTH - 8f, HEIGHT - 8f, 32f, UiPalette.CardWhite);
            Image medal = CreateShape(row, "Medal", 24f, 20f, 116f, 116f, 58f, UiPalette.BadgeGold);
            CreateShape(row, "MedalFace", 32f, 28f, 100f, 100f, 50f, Color.white);
            CreatePicture(row, "Picture", "decoration_star.png", 44f, 40f, 76f, 76f);
            TextMeshProUGUI name =
                CreateLabel(row, "BadgeName", 164f, 14f, 470f, 54f, 36f, UiPalette.TitlePink);
            name.alignment = TextAlignmentOptions.Left;
            name.fontStyle = FontStyles.Bold;
            TextMeshProUGUI value =
                CreateLabel(row, "BadgeValue", 640f, 16f, 264f, 50f, 30f, UiPalette.Ink);
            value.alignment = TextAlignmentOptions.Right;
            TextMeshProUGUI condition =
                CreateLabel(row, "BadgeCondition", 164f, 66f, 740f, 46f, 30f, UiPalette.Ink);
            condition.alignment = TextAlignmentOptions.Left;
            UiGauge gauge = CreateGauge(
                row, "BadgeGauge", 164f, 116f, 740f, 24f, "8FD9F2", "4FA9DE");
            row.gameObject.AddComponent<UiBadgeRow>().Configure(
                face,
                medal,
                row.Find("Picture").GetComponent<Image>(),
                name,
                condition,
                value,
                gauge);
            row.gameObject.SetActive(false);
        }

        /// <summary>科目とバッジの種類の絵柄を、既存の画像から登録します。</summary>
        private static void AddBadgeIcons(GameObject target)
        {
            target.AddComponent<UiBadgeIcons>().Configure(
                System.Array.ConvertAll(SubjectIconFiles, LoadArtSprite),
                System.Array.ConvertAll(BadgeKindIconFiles, LoadArtSprite));
        }

        /// <summary>画像フォルダー直下の絵柄を読み込みます。</summary>
        private static Sprite LoadArtSprite(string fileName)
        {
            return LoadSprite(SPRITE_FOLDER + fileName);
        }

        /// <summary>バトル画面へ、練習のときだけ出す正解数、進み具合、マスコット、操作を追加します。</summary>
        private static void AddPracticeScreenElements(Transform area)
        {
            TextMeshProUGUI score =
                CreateLabel(area, "PracticeScore", 74f, 112f, 932f, 50f, 34f, UiPalette.Ink);
            score.alignment = TextAlignmentOptions.Left;
            RectTransform gauge = (RectTransform)CreateGauge(
                area, "PracticeProgressGauge", 74f, 168f, 932f, 44f, "8FE3F8", "3F9FE0").transform;
            RectTransform stage = CreateRect(area, "PracticeStage");
            Place(stage, 300f, 584f, 480f, 372f);
            CreatePicture(stage, "PracticeCloud", "decoration_cloud.png", 40f, 212f, 400f, 160f);
            CreatePicture(stage, "PracticeMascot", "mascot_study.png", 90f, 6f, 300f, 350f);
            RectTransform end = CreateButton(
                area, "PracticeEndButton", "終える", SIDE_MARGIN, 1722f, 300f, 140f, ButtonKind.Sub, 42f);
            RectTransform next = CreateButton(
                area, "PracticeNextButton", "次の問題へ", 364f, 1722f, 676f, 140f, ButtonKind.Main, 46f);

            // 終える確認より手前に出ないよう、確認のカードの直前へ並べる。
            Transform confirmation = Find(area, "AbortConfirmationCard");
            RectTransform[] elements = { score.rectTransform, gauge, stage, end, next };
            for (int index = 0; index < elements.Length; index++)
            {
                elements[index].SetSiblingIndex(confirmation.GetSiblingIndex());
                elements[index].gameObject.SetActive(false);
            }
        }

        /// <summary>結果画面のマスコットの右へ、獲得したバッジのお知らせを作ります。</summary>
        private static void CreateResultBadgeCard(Transform area)
        {
            const float WIDTH = 336f;
            Card(area, "ResultBadgeCard", 184f, 290f, 704f, WIDTH);
            Transform card = Find(area, "ResultBadgeCard");
            AddBadgeIcons(card.gameObject);
            CreateShape(card, "ResultBadgeMedal", 113f, 18f, 110f, 110f, 55f, UiPalette.BadgeGold);
            CreateShape(card, "ResultBadgeMedalFace", 121f, 26f, 94f, 94f, 47f, Color.white);
            CreatePicture(card, "ResultBadgePicture", "decoration_star.png", 132f, 37f, 72f, 72f);
            CreateLabel(card, "ResultBadgeCaption", 8f, 132f, WIDTH - 16f, 50f, 34f, UiPalette.TitlePink)
                .fontStyle = FontStyles.Bold;
            CreateLabel(card, "ResultBadgeName", 8f, 182f, WIDTH - 16f, 96f, 30f, UiPalette.Ink);
            card.gameObject.SetActive(false);
        }
    }
}
