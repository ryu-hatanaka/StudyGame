using System;
using NUnit.Framework;
using StudyRPG.Application;
using StudyRPG.Domain;

namespace StudyRPG.Tests.EditMode
{
    /// <summary>科目・単元の選択状態が意図どおり保持・更新されることを確認します。</summary>
    public sealed class GameFlowServiceTests
    {
        /// <summary>科目を選び直すと以前の単元状態が解除されることを確認します。</summary>
        [Test]
        public void SelectSubject_ResetsPreviouslySelectedUnit()
        {
            GameFlowService flow = new GameFlowService();
            flow.SelectSubject(SubjectDefinition.CHILDCARE_PRINCIPLES_ID);
            flow.SelectUnit("unit-a");

            flow.SelectSubject(SubjectDefinition.SOCIAL_CARE_ID);

            Assert.That(flow.SelectedSubjectId, Is.EqualTo(SubjectDefinition.SOCIAL_CARE_ID));
            Assert.That(flow.SelectedUnitId, Is.Null);
        }

        /// <summary>科目を選択せずに単元を選ぶ操作を拒否することを確認します。</summary>
        [Test]
        public void SelectUnit_RequiresSelectedSubject()
        {
            GameFlowService flow = new GameFlowService();

            Assert.Throws<InvalidOperationException>(() => flow.SelectUnit("unit-a"));
        }

        /// <summary>未定義の科目IDを選べないことを確認します。</summary>
        [Test]
        public void SelectSubject_RejectsUnknownSubject()
        {
            GameFlowService flow = new GameFlowService();

            Assert.Throws<ArgumentException>(() => flow.SelectSubject("unknown"));
        }
    }
}
