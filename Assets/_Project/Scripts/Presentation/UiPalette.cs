using UnityEngine;

namespace StudyRPG.Presentation
{
    /// <summary>全画面で共有する「絵本風」の配色をまとめます。</summary>
    public static class UiPalette
    {
        public static readonly Color Ink = new Color32(75, 63, 114, 255);
        public static readonly Color MutedInk = new Color32(111, 104, 131, 255);
        public static readonly Color TitlePink = new Color32(210, 78, 138, 255);
        public static readonly Color CardWhite = new Color32(255, 253, 250, 255);
        public static readonly Color SoftShadow = new Color32(122, 95, 176, 82);

        public static readonly Color MainTop = new Color32(238, 118, 172, 255);
        public static readonly Color MainBottom = new Color32(209, 70, 132, 255);
        public static readonly Color MainEdge = new Color32(168, 50, 106, 255);
        public static readonly Color SubTop = Color.white;
        public static readonly Color SubBottom = new Color32(243, 236, 255, 255);
        public static readonly Color SubEdge = new Color32(191, 168, 230, 255);
        public static readonly Color SubText = new Color32(94, 71, 160, 255);

        public static readonly Color GaugeFrame = new Color32(53, 32, 138, 255);
        public static readonly Color GaugeTrack = new Color32(226, 217, 243, 255);

        public static readonly Color BadgeGold = new Color32(255, 206, 84, 255);
        public static readonly Color ChoiceBadge = new Color32(128, 98, 200, 255);
        public static readonly Color SelectedFace = new Color32(255, 236, 245, 255);
        public static readonly Color CorrectEdge = new Color32(62, 150, 92, 255);
        public static readonly Color CorrectFace = new Color32(227, 248, 232, 255);
        public static readonly Color CorrectText = new Color32(31, 107, 58, 255);
        public static readonly Color WrongEdge = new Color32(201, 71, 79, 255);
        public static readonly Color WrongFace = new Color32(255, 232, 232, 255);
        public static readonly Color WrongText = new Color32(168, 36, 46, 255);
        public static readonly Color DimmedEdge = new Color32(221, 214, 232, 255);
        public static readonly Color DimmedFace = new Color32(243, 240, 247, 255);
        public static readonly Color DimmedBadge = new Color32(150, 140, 172, 255);
    }
}
