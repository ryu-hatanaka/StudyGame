using System;

namespace StudyRPG.Domain
{
    /// <summary>試験の固定科目コードと表示名を定義し、科目を検索します。</summary>
    public sealed class SubjectDefinition
    {
        private static readonly SubjectDefinition[] Definitions =
        {
            new SubjectDefinition(CHILDCARE_PRINCIPLES_ID, "保育原理"),
            new SubjectDefinition(EDUCATION_PRINCIPLES_ID, "教育原理"),
            new SubjectDefinition(SOCIAL_CARE_ID, "社会的養護"),
            new SubjectDefinition(CHILD_FAMILY_WELFARE_ID, "子ども家庭福祉"),
            new SubjectDefinition(SOCIAL_WELFARE_ID, "社会福祉"),
            new SubjectDefinition(PSYCHOLOGY_OF_CHILDCARE_ID, "保育の心理学"),
            new SubjectDefinition(CHILD_HEALTH_ID, "子どもの保健"),
            new SubjectDefinition(CHILD_NUTRITION_ID, "子どもの食と栄養"),
            new SubjectDefinition(CHILDCARE_PRACTICE_ID, "保育実習理論")
        };

        public const string CHILDCARE_PRINCIPLES_ID = "childcare_principles";
        public const string EDUCATION_PRINCIPLES_ID = "education_principles";
        public const string SOCIAL_CARE_ID = "social_care";
        public const string CHILD_FAMILY_WELFARE_ID = "child_family_welfare";
        public const string SOCIAL_WELFARE_ID = "social_welfare";
        public const string PSYCHOLOGY_OF_CHILDCARE_ID = "psychology_of_childcare";
        public const string CHILD_HEALTH_ID = "child_health";
        public const string CHILD_NUTRITION_ID = "child_nutrition";
        public const string CHILDCARE_PRACTICE_ID = "childcare_practice";

        public string Id { get; private set; }
        public string DisplayName { get; private set; }

        private SubjectDefinition(string id, string displayName)
        {
            Id = id;
            DisplayName = displayName;
        }

        public static SubjectDefinition[] GetAll()
        {
            return (SubjectDefinition[])Definitions.Clone();
        }

        public static bool TryGetById(string id, out SubjectDefinition definition)
        {
            for (int i = 0; i < Definitions.Length; i++)
            {
                if (string.Equals(Definitions[i].Id, id, StringComparison.Ordinal))
                {
                    definition = Definitions[i];
                    return true;
                }
            }

            definition = null;
            return false;
        }
    }

    /// <summary>科目に属する単元の識別情報を保持します。</summary>
    [Serializable]
    public sealed class UnitDefinition
    {
        public string id;
        public string subjectId;
        public string displayName;
        public int sortOrder;
    }
}
