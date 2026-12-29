using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StudyRPG.Presentation.Editor
{
    /// <summary>版9で加える、「はじめての案内」と「あそび方」の部品を作ります。</summary>
    internal static partial class ScreenUiPolisher
    {
        private static readonly string[] GuidePictureFiles =
        {
            "mascot_cheering.png",
            "mascot_study.png",
            "mascot_joy.png"
        };

        /// <summary>練習の部品まで適用済みの画面へ、案内と「あそび方」の部品を追加します。</summary>
        public static void AddGuideElements(GameObject root, TMP_FontAsset font)
        {
            Transform area = root.transform.Find("SafeArea");
            switch (root.name)
            {
                case "Home":
                    CreateButton(
                        area, "HomeHelpButton", "あそび方", 826f, 352f, 214f, 132f, ButtonKind.Sub, 38f)
                        .SetSiblingIndex(Find(area, "HomeSettingsButton").GetSiblingIndex() + 1);
                    CreateHelpOverlay(area);
                    CreateGuideOverlay(area, 1000f, 320f, 48f, 40f);
                    break;
                case "SubjectSelect":
                    CreateGuideOverlay(area, 1000f, 320f, 48f, 40f);
                    break;
                case "Battle":
                    AddBattleHelpButton(area);
                    CreateHelpOverlay(area);
                    CreateGuideOverlay(area, 560f, 130f, 42f, 36f);
                    break;
                default:
                    return;
            }

            ApplyFont(root, font);
        }

        /// <summary>次へ進むボタンを少し縮め、その右へ、回答の前後どちらでも押せる「？」を置きます。</summary>
        private static void AddBattleHelpButton(Transform area)
        {
            ResizeButton(area, "BattleNextButton", SIDE_MARGIN, 1722f, 780f, 140f);
            ResizeButton(area, "BattleFinishButton", SIDE_MARGIN, 1722f, 780f, 140f);
            CreateButton(
                area, "BattleHelpButton", "？", 848f, 1722f, 192f, 140f, ButtonKind.Sub, 60f)
                .SetSiblingIndex(Find(area, "BattleBackButton").GetSiblingIndex());
        }

        /// <summary>矢印キーの選択が下の画面へ移らないよう、2つのボタンの間だけで動かします。</summary>
        private static void LinkButtons(Button first, Button second)
        {
            first.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnRight = second,
                selectOnDown = second
            };
            second.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = first,
                selectOnUp = first
            };
        }

        /// <summary>案内のカードと、示す場所以外を暗くする面を作ります。カードの高さと絵の大きさは画面ごとに変えます。</summary>
        private static void CreateGuideOverlay(
            Transform area,
            float cardHeight,
            float pictureSize,
            float titleSize,
            float bodySize)
        {
            const float BUTTON_HEIGHT = 132f;
            bool isCompact = pictureSize < 200f;
            RectTransform overlay = CreateRect(area, "GuideOverlay");
            Place(overlay, 0f, 0f, SCREEN_WIDTH, SCREEN_HEIGHT);
            CreateShape(
                overlay,
                "GuideBlocker",
                (SCREEN_WIDTH - BACKDROP_SIZE) * 0.5f,
                (SCREEN_HEIGHT - BACKDROP_SIZE) * 0.5f,
                BACKDROP_SIZE,
                BACKDROP_SIZE,
                0f,
                Color.clear).raycastTarget = true;
            RectTransform content = CreateRect(overlay, "GuideContent");
            Place(content, 0f, 0f, SCREEN_WIDTH, SCREEN_HEIGHT);

            RectTransform[] shades = new RectTransform[4];
            RectTransform[] frames = new RectTransform[4];
            for (int index = 0; index < shades.Length; index++)
            {
                shades[index] = CreateShape(
                    content, "GuideShade" + index, 0f, 0f, 10f, 10f, 0f, new Color32(45, 32, 80, 165))
                    .rectTransform;
            }

            for (int index = 0; index < frames.Length; index++)
            {
                frames[index] = CreateShape(
                    content, "GuideFrame" + index, 0f, 0f, 10f, 10f, 0f, UiPalette.BadgeGold)
                    .rectTransform;
            }

            Card(content, "GuideCard", (SCREEN_HEIGHT - cardHeight) * 0.5f, cardHeight, DIALOG_LEFT, DIALOG_WIDTH);
            RectTransform card = (RectTransform)content.Find("GuideCard");
            float titleTop = isCompact ? 38f : 36f + pictureSize;
            CreatePicture(
                card,
                "GuidePicture",
                GuidePictureFiles[0],
                isCompact ? 36f : (DIALOG_WIDTH - pictureSize) * 0.5f,
                24f,
                pictureSize,
                pictureSize);
            TextMeshProUGUI title = CreateLabel(
                card,
                "GuideTitle",
                isCompact ? 184f : 50f,
                titleTop,
                isCompact ? 560f : 820f,
                84f,
                titleSize,
                UiPalette.TitlePink);
            title.fontStyle = FontStyles.Bold;
            TextMeshProUGUI page = CreateLabel(
                card, "GuidePage", 750f, isCompact ? 50f : 40f, 130f, 60f, 32f, UiPalette.Ink);
            page.alignment = TextAlignmentOptions.Right;
            if (isCompact)
            {
                title.alignment = TextAlignmentOptions.Left;
            }

            float buttonTop = cardHeight - BUTTON_HEIGHT - 36f;
            float bodyTop = isCompact ? 160f : titleTop + 96f;
            TextMeshProUGUI body = CreateLabel(
                card,
                "GuideBody",
                50f,
                bodyTop,
                820f,
                buttonTop - bodyTop - 20f,
                bodySize,
                UiPalette.Ink);
            body.alignment = TextAlignmentOptions.Left;
            RectTransform skip = CreateButton(
                card, "GuideSkipButton", "スキップ", 50f, buttonTop, 310f, BUTTON_HEIGHT, ButtonKind.Sub, 40f);
            RectTransform next = CreateButton(
                card, "GuideNextButton", "次へ", 384f, buttonTop, 486f, BUTTON_HEIGHT, ButtonKind.Main, 44f);
            Button skipButton = skip.GetComponent<Button>();
            Button nextButton = next.GetComponent<Button>();
            LinkButtons(skipButton, nextButton);

            overlay.gameObject.AddComponent<UiGuideOverlay>().Configure(
                content.gameObject,
                card,
                title,
                body,
                page,
                skipButton,
                nextButton,
                card.Find("GuidePicture").GetComponent<Image>(),
                System.Array.ConvertAll(GuidePictureFiles, LoadArtSprite),
                shades,
                frames);
            overlay.gameObject.SetActive(false);
        }

        /// <summary>「あそび方」の一覧と、見出しと項目のひな型を作ります。</summary>
        private static void CreateHelpOverlay(Transform area)
        {
            const float LIST_WIDTH = 960f;
            const float LIST_HEIGHT = 1500f;
            RectTransform overlay = CreateOverlay(area, "HelpOverlay");
            Card(overlay, "HelpOverlayCard", 40f, 1840f);
            CreateLabel(overlay, "HelpTitle", 90f, 66f, 900f, 80f, 52f, UiPalette.TitlePink)
                .fontStyle = FontStyles.Bold;

            RectTransform list = CreateRect(overlay, "HelpList");
            Place(list, 60f, 166f, LIST_WIDTH, LIST_HEIGHT);
            // 何もない場所をなぞっても動くよう、透明な面で入力を受ける。
            CreateShape(list, "HelpListTouchArea", 0f, 0f, LIST_WIDTH, LIST_HEIGHT, 0f, Color.clear)
                .raycastTarget = true;
            RectTransform viewport = CreateRect(list, "Viewport");
            Place(viewport, 0f, 0f, LIST_WIDTH, LIST_HEIGHT);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = CreateRect(viewport, "Content");
            Place(content, 0f, 0f, LIST_WIDTH, 0f);
            AddVerticalLayout(content, 18f, new RectOffset(16, 16, 6, 16));
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit =
                ContentSizeFitter.FitMode.PreferredSize;
            ScrollRect scroll = list.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40f;

            TextMeshProUGUI section = CreateText(content, "HelpSectionTemplate", "", 42f, UiPalette.Ink);
            section.alignment = TextAlignmentOptions.Left;
            section.fontStyle = FontStyles.Bold;
            section.margin = new Vector4(12f, 14f, 0f, 0f);
            section.gameObject.SetActive(false);

            Image topic = CreateShape(
                content, "HelpTopicTemplate", 0f, 0f, LIST_WIDTH, 200f, 36f, UiPalette.SubBottom);
            AddVerticalLayout(topic.rectTransform, 6f, new RectOffset(32, 32, 22, 26));
            TextMeshProUGUI title = CreateText(topic.transform, "TopicTitle", "", 38f, UiPalette.TitlePink);
            title.alignment = TextAlignmentOptions.Left;
            title.fontStyle = FontStyles.Bold;
            TextMeshProUGUI body = CreateText(topic.transform, "TopicBody", "", 34f, UiPalette.Ink);
            body.alignment = TextAlignmentOptions.Left;
            body.textWrappingMode = TextWrappingModes.Normal;
            topic.gameObject.SetActive(false);

            Button replay = CreateButton(
                overlay, "HelpReplayButton", "", 80f, 1708f, 520f, 136f, ButtonKind.Sub, 40f)
                .GetComponent<Button>();
            Button close = CreateButton(
                overlay, "HelpCloseButton", "", 624f, 1708f, 376f, 136f, ButtonKind.Main, 44f)
                .GetComponent<Button>();
            LinkButtons(replay, close);
        }

        /// <summary>子の高さを文章の長さに合わせる、縦の並びを設定します。</summary>
        private static void AddVerticalLayout(RectTransform target, float spacing, RectOffset padding)
        {
            VerticalLayoutGroup layout = target.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
        }
    }
}
