using System;
using System.Collections.Generic;
using StudyRPG.Domain;
using UnityEngine;

namespace StudyRPG.Infrastructure
{
    /// <summary>実行時に参照する問題と単元マスタを保持・検索します。</summary>
    [CreateAssetMenu(fileName = "QuestionCatalog", menuName = "Study RPG/Question Catalog")]
    public sealed class QuestionCatalogAsset : ScriptableObject
    {
        [SerializeField] private QuestionData[] _questions = new QuestionData[0];
        [SerializeField] private UnitDefinition[] _units = new UnitDefinition[0];

        [NonSerialized] private Dictionary<string, QuestionData> _questionsById;
        [NonSerialized] private IReadOnlyList<QuestionData> _readOnlyQuestions;
        [NonSerialized] private IReadOnlyList<UnitDefinition> _readOnlyUnits;

        public IReadOnlyList<QuestionData> Questions
        {
            get
            {
                if (_readOnlyQuestions == null)
                {
                    _readOnlyQuestions = Array.AsReadOnly(_questions ?? new QuestionData[0]);
                }

                return _readOnlyQuestions;
            }
        }

        /// <summary>Catalogに登録された単元マスタを返します。</summary>
        public IReadOnlyList<UnitDefinition> Units
        {
            get
            {
                if (_readOnlyUnits == null)
                {
                    _readOnlyUnits = Array.AsReadOnly(_units ?? new UnitDefinition[0]);
                }

                return _readOnlyUnits;
            }
        }

        /// <summary>問題IDでCatalog内の問題を検索します。</summary>
        public QuestionData GetById(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            EnsureIdLookup();
            QuestionData question;
            return _questionsById.TryGetValue(id, out question) ? question : null;
        }

        /// <summary>科目IDに一致する問題を返します。</summary>
        public IReadOnlyList<QuestionData> GetBySubject(string subjectId)
        {
            return FilterQuestions(
                delegate(QuestionData question)
                {
                    return string.Equals(question.subjectId, subjectId, StringComparison.Ordinal);
                });
        }

        /// <summary>単元IDに一致する問題を返します。</summary>
        public IReadOnlyList<QuestionData> GetByUnit(string unitId)
        {
            return FilterQuestions(
                delegate(QuestionData question)
                {
                    return string.Equals(question.unitId, unitId, StringComparison.Ordinal);
                });
        }

        /// <summary>科目IDと単元IDの両方に一致する問題を返します。</summary>
        public IReadOnlyList<QuestionData> GetBySubjectAndUnit(string subjectId, string unitId)
        {
            return FilterQuestions(
                delegate(QuestionData question)
                {
                    return string.Equals(question.subjectId, subjectId, StringComparison.Ordinal)
                        && string.Equals(question.unitId, unitId, StringComparison.Ordinal);
                });
        }

        /// <summary>単元IDに対応する表示名を返します。単元マスタに無い場合は単元IDをそのまま返します。</summary>
        public string GetUnitDisplayName(string unitId)
        {
            for (int i = 0; i < Units.Count; i++)
            {
                UnitDefinition unit = Units[i];
                if (unit != null &&
                    string.Equals(unit.id, unitId, StringComparison.Ordinal) &&
                    !string.IsNullOrWhiteSpace(unit.displayName))
                {
                    return unit.displayName;
                }
            }

            return unitId;
        }

        /// <summary>指定科目に属する単元をマスタの並び順で返します。</summary>
        public IReadOnlyList<UnitDefinition> GetUnitsBySubject(string subjectId)
        {
            List<UnitDefinition> matches = new List<UnitDefinition>();
            if (_units != null)
            {
                for (int i = 0; i < _units.Length; i++)
                {
                    UnitDefinition unit = _units[i];
                    if (unit != null &&
                        string.Equals(unit.subjectId, subjectId, StringComparison.Ordinal))
                    {
                        matches.Add(unit);
                    }
                }
            }

            matches.Sort(delegate(UnitDefinition left, UnitDefinition right)
            {
                return left.sortOrder.CompareTo(right.sortOrder);
            });
            return matches.AsReadOnly();
        }

#if UNITY_EDITOR
        /// <summary>検証済みの問題と単元マスタを同時に置き換えます。</summary>
        public void SetDataForImport(
            IReadOnlyList<QuestionData> questions,
            IReadOnlyList<UnitDefinition> units)
        {
            if (questions == null)
            {
                throw new ArgumentNullException("questions");
            }

            if (units == null)
            {
                throw new ArgumentNullException("units");
            }

            _questions = new QuestionData[questions.Count];
            for (int i = 0; i < questions.Count; i++)
            {
                _questions[i] = questions[i];
            }

            _units = new UnitDefinition[units.Count];
            for (int i = 0; i < units.Count; i++)
            {
                UnitDefinition unit = units[i];
                _units[i] = unit == null
                    ? null
                    : new UnitDefinition
                    {
                        id = unit.id,
                        subjectId = unit.subjectId,
                        displayName = unit.displayName,
                        sortOrder = unit.sortOrder
                    };
            }

            _questionsById = null;
            _readOnlyQuestions = null;
            _readOnlyUnits = null;
        }
#endif

        /// <summary>アセット読み込み後に実行時の検索・読み取りキャッシュを初期化します。</summary>
        private void OnEnable()
        {
            _questionsById = null;
            _readOnlyQuestions = null;
            _readOnlyUnits = null;
        }

        /// <summary>問題ID検索用辞書を遅延初期化します。</summary>
        private void EnsureIdLookup()
        {
            if (_questionsById != null)
            {
                return;
            }

            _questionsById = new Dictionary<string, QuestionData>(StringComparer.Ordinal);
            if (_questions == null)
            {
                return;
            }

            for (int i = 0; i < _questions.Length; i++)
            {
                QuestionData question = _questions[i];
                if (question != null && !string.IsNullOrEmpty(question.id))
                {
                    _questionsById.Add(question.id, question);
                }
            }
        }

        /// <summary>条件に一致する問題だけを読み取り専用リストにして返します。</summary>
        private IReadOnlyList<QuestionData> FilterQuestions(Predicate<QuestionData> predicate)
        {
            List<QuestionData> matches = new List<QuestionData>();
            if (_questions != null)
            {
                for (int i = 0; i < _questions.Length; i++)
                {
                    QuestionData question = _questions[i];
                    if (question != null && predicate(question))
                    {
                        matches.Add(question);
                    }
                }
            }

            return matches.AsReadOnly();
        }
    }
}
