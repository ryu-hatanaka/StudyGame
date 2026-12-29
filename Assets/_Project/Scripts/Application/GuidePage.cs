namespace StudyRPG.Application
{
    /// <summary>案内の1枚が、対戦画面のどこを示すかを表します。</summary>
    public enum GuideTarget
    {
        None,
        Choices,
        Hp,
        PlayerState,
        RivalState,
        Guard,
        Bold
    }

    /// <summary>「はじめての案内」の1枚分の見出し、説明、示す場所です。</summary>
    public sealed class GuidePage
    {
        public string Title { get; private set; }
        public string Body { get; private set; }
        public GuideTarget Target { get; private set; }

        /// <summary>見出しと説明から1枚分の案内を作成します。</summary>
        public GuidePage(string title, string body, GuideTarget target = GuideTarget.None)
        {
            Title = title;
            Body = body;
            Target = target;
        }
    }

    /// <summary>「あそび方」の1項目です。</summary>
    public sealed class HelpTopic
    {
        public string Section { get; private set; }
        public string Title { get; private set; }
        public string Body { get; private set; }

        /// <summary>分類、項目名、説明から1項目を作成します。</summary>
        public HelpTopic(string section, string title, string body)
        {
            Section = section;
            Title = title;
            Body = body;
        }
    }
}
