using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StudyRPG.Presentation.Editor
{
    /// <summary>版11で加える、「2つ選ぶ」問題の答え方の札と「回答する」ボタンを作り、長い単元名を1行に収めます。</summary>
    internal static partial class ScreenUiPolisher
    {
        /// <summary>対戦と練習で使う画面へ、「2つ選ぶ」問題だけに出す部品を加えます。</summary>
        public static void AddFormatElements(GameObject root, TMP_FontAsset font)
        {
            const float HINT_WIDTH = 700f;
            const float HINT_HEIGHT = 54f;
            if (root.name != "Battle")
            {
                return;
            }

            Transform area = root.transform.Find("SafeArea");
            RectTransform hint = CreateShape(
                area, "AnswerHintBadge", 190f, 282f, HINT_WIDTH, HINT_HEIGHT, 27f, UiPalette.BadgeGold)
                .rectTransform;
            CreateLabel(hint, "AnswerHintLabel", 0f, 0f, HINT_WIDTH, HINT_HEIGHT, 30f, UiPalette.Ink)
                .fontStyle = FontStyles.Bold;

            // 中断、回答、あそび方のボタンを横に並べるため、中断のボタンを左へ寄せて縮める。
            ResizeButton(area, "BattleBackButton", SIDE_MARGIN, 1722f, 320f, 132f);
            RectTransform confirm = CreateButton(
                area, "AnswerConfirmButton", "回答する", 376f, 1722f, 444f, 140f, ButtonKind.Main, 46f);

            // 中断の確認より手前に出ないよう、確認のカードの直前へ並べる。
            Transform confirmation = Find(area, "AbortConfirmationCard");
            RectTransform[] elements = { hint, confirm };
            for (int index = 0; index < elements.Length; index++)
            {
                elements[index].SetSiblingIndex(confirmation.GetSiblingIndex());
                elements[index].gameObject.SetActive(false);
            }

            TextMeshProUGUI title = Find(area, "BattleTitle").GetComponent<TextMeshProUGUI>();
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.enableAutoSizing = true;
            title.fontSizeMin = 32f;
            title.fontSizeMax = title.fontSize;
            ApplyFont(root, font);
        }
    }
}
