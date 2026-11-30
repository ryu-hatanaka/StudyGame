using System;

namespace StudyRPG.Domain
{
    /// <summary>問題文、選択肢、正解、解説など1問分のデータを保持します。</summary>
    [Serializable]
    public sealed class QuestionData
    {
        public string id;
        public string subjectId;
        public string unitId;
        public string questionText;
        public string[] choices;
        public int correctIndex;
        public string explanation;
        public int difficulty;
    }
}
