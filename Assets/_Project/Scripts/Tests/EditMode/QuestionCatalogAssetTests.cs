using NUnit.Framework;
using StudyRPG.Domain;
using StudyRPG.Infrastructure;
using UnityEngine;

namespace StudyRPG.Tests.EditMode
{
    /// <summary>問題Catalogの単元表示名の検索を検証します。</summary>
    public sealed class QuestionCatalogAssetTests
    {
        private QuestionCatalogAsset _catalog;

        /// <summary>単元を2件持つCatalogを用意します。</summary>
        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<QuestionCatalogAsset>();
            _catalog.SetDataForImport(
                new QuestionData[0],
                new[]
                {
                    new UnitDefinition { id = "unit_01", subjectId = "subject", displayName = "発達の理論", sortOrder = 0 },
                    new UnitDefinition { id = "unit_02", subjectId = "subject", displayName = " ", sortOrder = 1 }
                });
        }

        /// <summary>テスト用のCatalogを破棄します。</summary>
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
        }

        /// <summary>登録済みの単元は表示名を返します。</summary>
        [Test]
        public void GetUnitDisplayName_ReturnsDisplayName_WhenUnitExists()
        {
            Assert.That(_catalog.GetUnitDisplayName("unit_01"), Is.EqualTo("発達の理論"));
        }

        /// <summary>未登録、または表示名が空の単元は単元IDを返します。</summary>
        [TestCase("unknown")]
        [TestCase("unit_02")]
        [TestCase(null)]
        public void GetUnitDisplayName_ReturnsUnitId_WhenDisplayNameIsMissing(string unitId)
        {
            Assert.That(_catalog.GetUnitDisplayName(unitId), Is.EqualTo(unitId));
        }
    }
}
