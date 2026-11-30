using System;
using System.Collections.Generic;
using StudyRPG.Domain;
using UnityEngine;

namespace StudyRPG.Infrastructure
{
    [CreateAssetMenu(fileName = "QuestionCatalog", menuName = "Study RPG/Question Catalog")]
    public sealed class QuestionCatalogAsset : ScriptableObject
    {
        [SerializeField] private QuestionData[] _questions = new QuestionData[0];

        [NonSerialized] private Dictionary<string, QuestionData> _questionsById;
        [NonSerialized] private IReadOnlyList<QuestionData> _readOnlyQuestions;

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

        public IReadOnlyList<QuestionData> GetBySubject(string subjectId)
        {
            return FilterQuestions(
                delegate(QuestionData question)
                {
                    return string.Equals(question.subjectId, subjectId, StringComparison.Ordinal);
                });
        }

        public IReadOnlyList<QuestionData> GetByUnit(string unitId)
        {
            return FilterQuestions(
                delegate(QuestionData question)
                {
                    return string.Equals(question.unitId, unitId, StringComparison.Ordinal);
                });
        }

        public IReadOnlyList<QuestionData> GetBySubjectAndUnit(string subjectId, string unitId)
        {
            return FilterQuestions(
                delegate(QuestionData question)
                {
                    return string.Equals(question.subjectId, subjectId, StringComparison.Ordinal)
                        && string.Equals(question.unitId, unitId, StringComparison.Ordinal);
                });
        }

#if UNITY_EDITOR
        public void SetQuestionsForImport(IReadOnlyList<QuestionData> questions)
        {
            if (questions == null)
            {
                throw new ArgumentNullException("questions");
            }

            _questions = new QuestionData[questions.Count];
            for (int i = 0; i < questions.Count; i++)
            {
                _questions[i] = questions[i];
            }

            _questionsById = null;
            _readOnlyQuestions = null;
        }
#endif

        private void OnEnable()
        {
            _questionsById = null;
            _readOnlyQuestions = null;
        }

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
