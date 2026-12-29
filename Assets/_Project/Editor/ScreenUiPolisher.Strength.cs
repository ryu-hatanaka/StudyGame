using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StudyRPG.Presentation.Editor
{
    /// <summary>版10で変える、ライバルの強さが効く範囲の見せ方を作ります。</summary>
    internal static partial class ScreenUiPolisher
    {
        private const float HOME_PROGRESS_SHIFT = 80f;
        private const float HOME_RIVAL_LEFT = 64f;
        private const float HOME_RIVAL_WIDTH = 952f;

        /// <summary>案内の部品まで適用済みの画面で、強さが効く遊び方を見分けられるようにします。</summary>
        public static void AddStrengthScope(GameObject root, TMP_FontAsset font)
        {
            Transform area = root.transform.Find("SafeArea");
            switch (root.name)
            {
                case "Home":
                    GroupHomeModes(area);
                    break;
                case "SubjectSelect":
                    // ランダム出題では、題名の下に今の強さを加えて2行にする。
                    ResizeCard(area, "SubjectTitleCard", 110f, 18f, 860f, 132f);
                    Place((RectTransform)Find(area, "SubjectTitle"), 130f, 18f, 820f, 132f);
                    break;
                default:
                    return;
            }

            ApplyFont(root, font);
        }

        /// <summary>ライバルが出る3つの遊び方と強さの選択を1つの枠に入れ、練習を枠の外へ置きます。</summary>
        private static void GroupHomeModes(Transform area)
        {
            const float PAIR_WIDTH = 468f;
            const float PAIR_RIGHT = 548f;
            ShiftHomeProgress(area);

            int groupIndex = Find(area, "HomeSelectSubjectButton").GetSiblingIndex();
            Card(area, "HomeRivalCard", 1040f, 584f);
            Find(area, "HomeRivalCard").SetSiblingIndex(groupIndex);
            TextMeshProUGUI title = CreateText(area, "HomeRivalTitle", "ライバルと対戦", 40f, UiPalette.TitlePink);
            Place(title.rectTransform, HOME_RIVAL_LEFT, 1050f, HOME_RIVAL_WIDTH, 58f);
            title.fontStyle = FontStyles.Bold;
            title.transform.SetSiblingIndex(groupIndex + 1);

            ResizeButton(area, "HomeSelectSubjectButton", HOME_RIVAL_LEFT, 1112f, HOME_RIVAL_WIDTH, 140f);
            Place((RectTransform)Find(area, "SelectIcon"), 250f, 18f, 94f, 94f);
            ResizeButton(area, "HomeRandomButton", HOME_RIVAL_LEFT, 1266f, PAIR_WIDTH, 132f);
            Place((RectTransform)Find(area, "RandomIcon"), 28f, 22f, 80f, 80f);
            Place(FindLabel(area, "HomeRandomButton"), 114f, 4f, 340f, 115f);
            ResizeButton(area, "HomeReviewButton", PAIR_RIGHT, 1266f, PAIR_WIDTH, 132f);
            Place((RectTransform)Find(area, "ReviewIcon"), 24f, 20f, 84f, 84f);
            Place(FindLabel(area, "HomeReviewButton"), 114f, 4f, 190f, 115f);
            Place((RectTransform)Find(area, "HomeReviewCount"), 308f, 32f, 144f, 60f);

            PlaceHomeStrength(area);
            PlaceHomePractice(area);
        }

        /// <summary>対戦の枠を置く場所を空けるため、マスコットを少し縮め、レベルのカードを上へ移します。</summary>
        private static void ShiftHomeProgress(Transform area)
        {
            string[] names =
            {
                "ProgressCard",
                "HomeLevelBadge",
                "HomeLevelCaption",
                "HomeLevelLabel",
                "HomeExpCaption",
                "HomeExpLabel",
                "HomeExpGauge",
                "HomeNextLevelLabel",
                "HomeStreakStar",
                "HomeStreakLabel"
            };
            Place((RectTransform)Find(area, "HomeHero"), 285f, 196f, 510f, 540f);
            for (int index = 0; index < names.Length; index++)
            {
                ((RectTransform)Find(area, names[index])).anchoredPosition +=
                    new Vector2(0f, HOME_PROGRESS_SHIFT);
            }
        }

        /// <summary>強さの選択を対戦の枠の中へ入れ、上の3つに共通することを見出しで示します。</summary>
        private static void PlaceHomeStrength(Transform area)
        {
            const float BUTTON_WIDTH = 292f;
            const float BUTTON_PITCH = 308f;
            const int STRENGTH_COUNT = 3;
            const string NAME = "HomeStrengthSelector";
            ResizeCard(area, NAME, HOME_RIVAL_LEFT, 1410f, HOME_RIVAL_WIDTH, 200f);
            Transform selector = Find(area, NAME);
            Object.DestroyImmediate(selector.Find(NAME + "Shadow").gameObject);
            selector.Find(NAME + "Face").GetComponent<Image>().color = UiPalette.SubBottom;
            TextMeshProUGUI caption = selector.Find(NAME + "Caption").GetComponent<TextMeshProUGUI>();
            caption.text = "ライバルの強さ<size=32>（上の3つの対戦に共通）</size>";
            Place(caption.rectTransform, 20f, 6f, HOME_RIVAL_WIDTH - 40f, 52f);
            for (int index = 0; index < STRENGTH_COUNT; index++)
            {
                ResizeButton(
                    selector, NAME + "Button" + index, 22f + index * BUTTON_PITCH, 58f, BUTTON_WIDTH, 132f);
            }
        }

        /// <summary>練習のボタンを枠の外へ横長に置き、ライバルが出ないことを添えます。</summary>
        private static void PlaceHomePractice(Transform area)
        {
            ResizeButton(area, "HomePracticeButton", SIDE_MARGIN, 1644f, CONTENT_WIDTH, 144f);
            Transform content = Find(area, "HomePracticeButton").Find("Content");
            Place((RectTransform)content.Find("PracticeIcon"), 36f, 12f, 100f, 112f);
            TextMeshProUGUI label = content.Find("Label").GetComponent<TextMeshProUGUI>();
            Place(label.rectTransform, 156f, 4f, 270f, 127f);
            label.alignment = TextAlignmentOptions.Left;
            TextMeshProUGUI detail = CreateText(
                content, "HomePracticeDetail", "ライバルなしで、問題だけを解く", 32f, UiPalette.Ink);
            Place(detail.rectTransform, 440f, 4f, 530f, 127f);
            detail.alignment = TextAlignmentOptions.Left;
        }

        /// <summary>影付きのカードを移動し、影と表面の大きさを合わせます。</summary>
        private static void ResizeCard(
            Transform area,
            string name,
            float left,
            float top,
            float width,
            float height)
        {
            RectTransform card = (RectTransform)Find(area, name);
            Vector2 difference = new Vector2(width, height) - card.sizeDelta;
            Place(card, left, top, width, height);
            ((RectTransform)card.Find(name + "Shadow")).sizeDelta += difference;
            ((RectTransform)card.Find(name + "Face")).sizeDelta += difference;
        }

        /// <summary>ボタンの文字の位置を返します。</summary>
        private static RectTransform FindLabel(Transform area, string buttonName)
        {
            return (RectTransform)Find(area, buttonName).Find("Content/Label");
        }
    }
}
