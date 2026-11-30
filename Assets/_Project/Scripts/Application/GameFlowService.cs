using System;
using StudyRPG.Domain;

namespace StudyRPG.Application
{
    /// <summary>科目・単元選択を画面遷移をまたいで保持します。</summary>
    public sealed class GameFlowService
    {
        public string SelectedSubjectId { get; private set; }
        public string SelectedUnitId { get; private set; }

        /// <summary>科目を選択し、以前の単元選択を解除します。</summary>
        public void SelectSubject(string subjectId)
        {
            SubjectDefinition definition;
            if (!SubjectDefinition.TryGetById(subjectId, out definition))
            {
                throw new ArgumentException("科目IDが不正です。", nameof(subjectId));
            }

            SelectedSubjectId = definition.Id;
            SelectedUnitId = null;
        }

        /// <summary>現在選択中の科目に対する単元を選択します。</summary>
        public void SelectUnit(string unitId)
        {
            if (string.IsNullOrWhiteSpace(SelectedSubjectId))
            {
                throw new InvalidOperationException("単元を選択する前に科目を選択してください。");
            }

            if (string.IsNullOrWhiteSpace(unitId))
            {
                throw new ArgumentException("単元IDが指定されていません。", nameof(unitId));
            }

            SelectedUnitId = unitId;
        }
    }
}
