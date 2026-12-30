using System.Collections.Generic;
using System.Globalization;
using StudyRPG.Domain;

namespace StudyRPG.Application
{
    /// <summary>「はじめての案内」と「あそび方」の文章を、実際の設定値から作ります。</summary>
    public static class GuideContent
    {
        public const string BATTLE_SECTION = "対戦";
        public const string FORMAT_SECTION = "問題の形式";
        public const string OTHER_PLAY_SECTION = "ほかの遊び方";
        public const string RECORD_SECTION = "記録と設定";

        /// <summary>初めてホームを開いたときの案内を作ります。</summary>
        public static IReadOnlyList<GuidePage> CreateHomePages(
            int subjectCount,
            int questionCount,
            int badgeCount)
        {
            return new[]
            {
                new GuidePage(
                    "ようこそ！",
                    "ゲームで遊びながら、保育士試験の勉強ができます。" +
                    subjectCount + "科目、" + questionCount + "問が入っています。" +
                    "答えるたびに、正解と解説が出ます。"),
                new GuidePage(
                    "対戦する",
                    "単元を選び、ライバルと同じ問題に答えて競います。" +
                    "相手のHPを0にするか、最後に残りHPが多いと勝ちで、その単元がクリアになります。" +
                    "ライバルの強さは、すべての対戦に共通です。"),
                new GuidePage(
                    "ほかの遊び方",
                    "「ランダム出題」は、いろいろな単元の問題で対戦します。" +
                    "「復習戦」は、前に間違えた問題で対戦します。" +
                    "「練習する」は、ライバルなしで問題だけを解きます。"),
                new GuidePage(
                    "記録とバッジ",
                    "問題を解くとEXPがたまり、レベルが上がります。" +
                    "目標を達成すると、全部で" + badgeCount + "個のバッジが集まります。" +
                    "くわしい説明は、「あそび方」でいつでも見られます。")
            };
        }

        /// <summary>初めての対戦で、画面の場所を示しながら出す案内を作ります。</summary>
        public static IReadOnlyList<GuidePage> CreateBattlePages(BattleBalanceConfig config)
        {
            return new[]
            {
                new GuidePage(
                    "問題と答え",
                    "上の問題を読み、答えを1つ選びます。" +
                    "ライバルの答えは、あなたが答えた後に出ます。" +
                    "時間の制限はありません。",
                    GuideTarget.Choices),
                new GuidePage(
                    "HP",
                    "あなただけが正解すると、ライバルのHPが" + config.CorrectDamage + "減ります。" +
                    "ライバルだけが正解すると、あなたのHPが" + config.IncorrectDamage + "減ります。",
                    GuideTarget.Hp),
                new GuidePage(
                    "連続正解と必殺技",
                    "続けて正解すると、ダメージが増えます。" +
                    "正解が" + config.SpecialGaugeMaximum + "回たまると、「必殺技」を選べます。" +
                    "その問題に正解すると、ダメージが" +
                    GetMultiplierText(config.SpecialDamagePercentage) + "になります。",
                    GuideTarget.PlayerState),
                new GuidePage(
                    "ライバルの必殺技",
                    "ライバルも、正解が" + config.SpecialGaugeMaximum + "回たまると必殺技を使います。" +
                    "使う問題では、ここに予告が出ます。",
                    GuideTarget.RivalState),
                new GuidePage(
                    "まもり",
                    "その問題では、どちらのHPも減りません。" +
                    "1回の対戦で" + config.MaximumGuardCount + "回だけ使えます。" +
                    "必殺技の予告が出たときに役立ちます。",
                    GuideTarget.Guard),
                new GuidePage(
                    "強気",
                    "その問題のダメージが、正解でも不正解でも" +
                    GetMultiplierText(config.BoldDamagePercentage) + "になります。" +
                    "どちらも不正解なら、あなたのHPが" + config.BoldMissDamage + "減ります。" +
                    "1回の対戦で" + config.MaximumBoldCount + "回まで使えます。",
                    GuideTarget.Bold)
            };
        }

        /// <summary>初めて練習の範囲を選ぶときの案内を作ります。</summary>
        public static IReadOnlyList<GuidePage> CreatePracticePages()
        {
            return new[]
            {
                new GuidePage(
                    "練習",
                    "ライバルもHPもなく、問題だけを解きます。" +
                    "途中で終えても、答えた分は記録に残ります。" +
                    "正解1問につき、EXPが" + ProgressService.PRACTICE_CORRECT_EXP + "もらえます。")
            };
        }

        /// <summary>初めてランダム出題の科目を選ぶときの案内を作ります。</summary>
        public static IReadOnlyList<GuidePage> CreateRandomPages(BattleBalanceConfig config)
        {
            return new[]
            {
                new GuidePage(
                    "ランダム出題",
                    "いろいろな単元から、最大" + config.MaxQuestionCount + "問が出る対戦です。" +
                    "1つの科目か、全科目から選べます。" +
                    "勝っても、単元はクリアになりません。")
            };
        }

        /// <summary>初めてバッジの一覧を開いたときの案内を作ります。</summary>
        public static IReadOnlyList<GuidePage> CreateBadgePages()
        {
            return new[]
            {
                new GuidePage(
                    "バッジ",
                    "目標を達成すると、バッジがもらえます。" +
                    "灰色のバッジは、まだもらっていないものです。" +
                    "もらえる条件と、今の進み具合を見られます。")
            };
        }

        /// <summary>「2つ選ぶ」問題が初めて出たときの案内を作ります。</summary>
        public static IReadOnlyList<GuidePage> CreatePickTwoPages()
        {
            return new[]
            {
                new GuidePage(
                    "2つ選ぶ問題",
                    "正しいものを2つ選び、「回答する」を押します。" +
                    "選んだ答えをもう一度押すと、取り消せます。" +
                    "2つとも合うと正解です。")
            };
        }

        /// <summary>「○×の組み合わせ」問題が初めて出たときの案内を作ります。</summary>
        public static IReadOnlyList<GuidePage> CreateTrueFalsePages()
        {
            return new[]
            {
                new GuidePage(
                    "○×の組み合わせ",
                    "AからDの文が正しければ○、間違いなら×です。" +
                    "文が3つのときは、AからCです。" +
                    "全部の○×が合う組み合わせを、1つ選びます。")
            };
        }

        /// <summary>「あそび方」のうち、対戦と問題の形式の説明を作ります。</summary>
        public static IReadOnlyList<HelpTopic> CreateBattleTopics(BattleBalanceConfig config)
        {
            return new[]
            {
                new HelpTopic(
                    BATTLE_SECTION,
                    "対戦の流れ",
                    "選んだ単元から、最大" + config.MaxQuestionCount + "問が出ます。" +
                    "選択肢の並びは、出題のたびに変わります。" +
                    "ライバルも同じ問題に答えます。" +
                    "途中でやめると、その対戦の結果は記録されません。"),
                new HelpTopic(
                    BATTLE_SECTION,
                    "勝ち方",
                    "どちらかのHPが0になるか、最後の問題に答えると終わりです。" +
                    "残りHPが多いほうが勝ちです。HPが同じなら、正解が多いほうが勝ちます。" +
                    "全問正解なら、必ず勝てます。"),
                new HelpTopic(
                    BATTLE_SECTION,
                    "ダメージ",
                    "はじめのHPは、あなたが" + config.PlayerMaxHp +
                    "、ライバルが" + config.EnemyMaxHp + "です。\n" +
                    "・あなただけ正解: ライバルに" + config.CorrectDamage + "\n" +
                    "・どちらも正解: ライバルに" + config.BothCorrectDamage + "\n" +
                    "・ライバルだけ正解: あなたに" + config.IncorrectDamage + "\n" +
                    "・どちらも不正解: ダメージなし"),
                new HelpTopic(
                    BATTLE_SECTION,
                    "コンボ（連続正解）",
                    "続けて正解すると、2問目からダメージが" + config.ComboBonusStep +
                    "ずつ増えます。増えるのは最大" + config.MaximumComboBonus + "までです。" +
                    "間違えると、最初に戻ります。ライバルも同じです。"),
                new HelpTopic(
                    BATTLE_SECTION,
                    "必殺技",
                    "正解が" + config.SpecialGaugeMaximum + "回たまると選べます。" +
                    "その問題に正解すると、ダメージが" +
                    GetMultiplierText(config.SpecialDamagePercentage) + "です。" +
                    "不正解でも、たまった分はなくなります。\n" +
                    "ライバルはたまると次の問題で必ず使い、その問題では予告が出ます。"),
                new HelpTopic(
                    BATTLE_SECTION,
                    "まもり",
                    "その問題では、正解でも不正解でも、どちらのHPも減りません。" +
                    "1回の対戦で" + config.MaximumGuardCount + "回だけ使えます。"),
                new HelpTopic(
                    BATTLE_SECTION,
                    "強気",
                    "その問題のダメージが、正解でも不正解でも" +
                    GetMultiplierText(config.BoldDamagePercentage) + "になります。" +
                    "どちらも不正解なら、あなたが" + config.BoldMissDamage + "のダメージを受けます。" +
                    "1回の対戦で" + config.MaximumBoldCount + "回まで使えます。\n" +
                    "必殺技、まもり、強気は、1問に1つだけ選べます。"),
                new HelpTopic(
                    BATTLE_SECTION,
                    "ライバルの強さ",
                    "「対戦する」「ランダム出題」「復習戦」のすべてに効きます。" +
                    "練習には、ライバルは出ません。\n" +
                    "ふつうの難しさの問題に、正解する割合は次のとおりです。\n" +
                    "・やさしい: 約" + GetRivalPercentage(config, RivalStrength.Easy) + "%\n" +
                    "・ふつう: 約" + GetRivalPercentage(config, RivalStrength.Normal) + "%\n" +
                    "・つよい: 約" + GetRivalPercentage(config, RivalStrength.Hard) + "%\n" +
                    "難しい問題では、ライバルも間違えやすくなります。"),
                new HelpTopic(
                    FORMAT_SECTION,
                    "2つ選ぶ問題",
                    "「2つ選ぶ」と出た問題では、正しいものを2つ選びます。" +
                    "選んだ答えをもう一度押すと、取り消せます。" +
                    "2つ選んで「回答する」を押すと決まります。\n" +
                    "2つとも合うと正解です。1つだけ合っても、不正解になります。"),
                new HelpTopic(
                    FORMAT_SECTION,
                    "○×の組み合わせ",
                    "AからC、またはAからDの文が、それぞれ正しければ○、間違いなら×です。" +
                    "全部の○×が合う組み合わせを、1つ選びます。\n" +
                    "答えた後は、それぞれの文の横に、正しい○×が出ます。")
            };
        }

        /// <summary>ホームから開く「あそび方」の、すべての項目を作ります。</summary>
        public static IReadOnlyList<HelpTopic> CreateAllTopics(
            BattleBalanceConfig config,
            int badgeCount)
        {
            List<HelpTopic> topics = new List<HelpTopic>(CreateBattleTopics(config))
            {
                new HelpTopic(
                    OTHER_PLAY_SECTION,
                    "練習",
                    "対戦せずに、問題だけを解きます。" +
                    "選んだ範囲が" + PracticeService.SHORT_QUESTION_COUNT + "問より多いときは、" +
                    PracticeService.SHORT_QUESTION_COUNT + "問か全問を選べます。" +
                    "答えた分は、1問ごとに記録に残ります。"),
                new HelpTopic(
                    OTHER_PLAY_SECTION,
                    "ランダム出題",
                    "1つの科目か全科目の、いろいろな単元から出る対戦です。" +
                    "最大" + config.MaxQuestionCount + "問で、同じ問題は重なりません。"),
                new HelpTopic(
                    OTHER_PLAY_SECTION,
                    "復習戦",
                    "一度でも間違えた問題で対戦します。" +
                    "しばらく解いていないものから、最大" +
                    ReviewService.MAX_REVIEW_QUESTION_COUNT + "問が出ます。"),
                new HelpTopic(
                    RECORD_SECTION,
                    "レベルとEXP",
                    "対戦を最後まで終えるとEXPが" + ProgressService.BATTLE_BASE_EXP +
                    "、正解1問ごとに" + ProgressService.BATTLE_CORRECT_EXP +
                    "もらえます。勝つと、さらに" + ProgressService.BATTLE_VICTORY_EXP + "増えます。" +
                    "練習は、正解1問につき" + ProgressService.PRACTICE_CORRECT_EXP + "です。\n" +
                    "レベルが上がっても、対戦のHPは変わりません。"),
                new HelpTopic(
                    RECORD_SECTION,
                    "習熟度",
                    "科目ごとに、答えた問題のうち正解した割合です。" +
                    "対戦と練習の両方を数えます。"),
                new HelpTopic(
                    RECORD_SECTION,
                    "単元クリア",
                    "「対戦する」で単元を選び、ライバルに勝つとクリアです。" +
                    "練習、ランダム出題、復習戦では、クリアになりません。"),
                new HelpTopic(
                    RECORD_SECTION,
                    "連続学習",
                    "1日に1問でも答えると、その日は学習した日になります。" +
                    "毎日続けると日数が増え、1日あくと1日目に戻ります。"),
                new HelpTopic(
                    RECORD_SECTION,
                    "バッジ",
                    "学習や対戦の目標を達成するともらえます。全部で" + badgeCount + "個です。" +
                    "条件と進み具合は、ホームの「バッジ」で見られます。"),
                new HelpTopic(
                    RECORD_SECTION,
                    "リセット",
                    "ホームの「設定」から、すべての記録を消して最初から始められます。" +
                    "消す前の記録は控えに残り、「リセット前に戻す」で戻せます。"),
                new HelpTopic(
                    RECORD_SECTION,
                    "BGMと効果音",
                    "ホームの「設定」で、それぞれのオン・オフと音量を変えられます。" +
                    "練習中は、設定に関係なく音が鳴りません。" +
                    "記録をリセットしても、音の設定は変わりません。")
            };
            return topics;
        }

        /// <summary>標準の難しさの問題で、ライバルが正解する割合（%）を返します。</summary>
        private static int GetRivalPercentage(BattleBalanceConfig config, RivalStrength strength)
        {
            return config.GetRivalCorrectPercentage(strength, 0);
        }

        /// <summary>割合（%）を「1.5倍」の形にします。</summary>
        private static string GetMultiplierText(int percentage)
        {
            return (percentage / 100m).ToString("0.##", CultureInfo.InvariantCulture) + "倍";
        }
    }
}
