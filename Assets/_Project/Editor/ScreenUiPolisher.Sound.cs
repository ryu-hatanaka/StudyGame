using TMPro;
using UnityEngine;

namespace StudyRPG.Presentation.Editor
{
    /// <summary>版12で加える、設定の中のBGMと効果音の欄を作ります。</summary>
    internal static partial class ScreenUiPolisher
    {
        /// <summary>設定の最初のページを縦に広げ、見出しの下へ音の欄を2行加えます。</summary>
        public static void AddSoundElements(GameObject root, TMP_FontAsset font)
        {
            Transform area = root.transform.Find("SafeArea");
            Transform menu = Find(area, "SettingsMenuPage");
            ResizeCard(menu, "SettingsMenuCard", DIALOG_LEFT, 330f, DIALOG_WIDTH, 1190f);
            Place((RectTransform)Find(menu, "SettingsMenuTitle"), 130f, 366f, 820f, 80f);
            CreateSoundRow(menu, "SettingsMusic", 470f);
            CreateSoundRow(menu, "SettingsEffect", 626f);
            CreateLabel(menu, "SettingsSoundNote", 130f, 766f, 820f, 48f, 30f, UiPalette.Ink);
            MoveTop(menu, "SettingsResetButton", 838f);
            MoveTop(menu, "SettingsRestoreButton", 996f);
            MoveTop(menu, "SettingsRestoreTime", 1138f);
            MoveTop(menu, "SettingsStatus", 1202f);
            MoveTop(menu, "SettingsCloseButton", 1324f);
            ApplyFont(root, font);
        }

        /// <summary>見出し、下げる、音量、上げる、オン・オフを横に並べた1行を作ります。</summary>
        private static void CreateSoundRow(Transform menu, string name, float top)
        {
            CreateLabel(menu, name + "Label", 120f, top, 140f, 132f, 38f, UiPalette.Ink)
                .fontStyle = FontStyles.Bold;
            CreateButton(menu, name + "DownButton", "", 270f, top, 132f, 132f, ButtonKind.Sub, 52f);
            CreateLabel(menu, name + "Value", 414f, top + 18f, 184f, 56f, 38f, UiPalette.Ink);
            CreateGauge(menu, name + "Gauge", 414f, top + 80f, 184f, 30f, "8FD9F2", "4FA9DE");
            CreateButton(menu, name + "UpButton", "", 610f, top, 132f, 132f, ButtonKind.Sub, 52f);
            CreateButton(menu, name + "ToggleButton", "", 758f, top, 196f, 132f, ButtonKind.Sub, 38f);
        }

        /// <summary>横の位置と大きさを変えずに、上端の位置だけを動かします。</summary>
        private static void MoveTop(Transform parent, string name, float top)
        {
            RectTransform rect = (RectTransform)Find(parent, name);
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -top);
        }
    }
}
