using System;
using StudyRPG.Application;
using StudyRPG.Domain;
using UnityEngine;

namespace StudyRPG.Presentation
{
    /// <summary>バッジの種類または科目に対応する既存の絵柄を保持します。</summary>
    public sealed class UiBadgeIcons : MonoBehaviour
    {
        [SerializeField] private Sprite[] _subjectIcons;
        [SerializeField] private Sprite[] _kindIcons;

        /// <summary>Prefab生成時に、科目順の絵柄とバッジの種類順の絵柄を登録します。</summary>
        public void Configure(Sprite[] subjectIcons, Sprite[] kindIcons)
        {
            _subjectIcons = subjectIcons;
            _kindIcons = kindIcons;
        }

        /// <summary>バッジの絵柄を返します。</summary>
        public Sprite GetIcon(BadgeStatus badge)
        {
            if (badge.Kind != BadgeKind.Subject)
            {
                return _kindIcons[(int)badge.Kind];
            }

            int subjectIndex = Array.FindIndex(
                SubjectDefinition.GetAll(),
                delegate(SubjectDefinition subject)
                {
                    return string.Equals(subject.Id, badge.SubjectId, StringComparison.Ordinal);
                });
            return _subjectIcons[subjectIndex];
        }
    }
}
