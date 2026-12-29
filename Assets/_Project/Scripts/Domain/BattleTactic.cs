namespace StudyRPG.Domain
{
    /// <summary>1問ごとに、回答前に1つだけ選べる作戦を表します。</summary>
    public enum BattleTactic
    {
        /// <summary>作戦を使いません。</summary>
        None,

        /// <summary>たまったゲージを使い、正解したときのダメージを増やします。</summary>
        Special,

        /// <summary>受けるダメージも与えるダメージも0にします。</summary>
        Guard,

        /// <summary>正解なら与えるダメージ、不正解なら受けるダメージを増やします。</summary>
        Bold
    }
}
