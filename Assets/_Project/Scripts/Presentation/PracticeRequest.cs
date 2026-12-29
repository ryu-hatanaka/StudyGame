using System;
using System.Collections.Generic;
using StudyRPG.Domain;
using StudyRPG.Infrastructure;

namespace StudyRPG.Presentation
{
    /// <summary>練習で出す問題の範囲と最大数を保持します。</summary>
    internal sealed class PracticeRequest
    {
        private readonly string _subjectId;
        private readonly string _unitId;
        private readonly IReadOnlyList<string> _questionIds;

        /// <summary>単元、科目、全科目のいずれかから出す練習を指定します。</summary>
        /// <param name="subjectId">科目IDです。全科目ならnullを指定します。</param>
        /// <param name="unitId">単元IDです。科目全体または全科目ならnullを指定します。</param>
        /// <param name="maximumQuestionCount">最大の問題数です。0なら全問を出します。</param>
        public PracticeRequest(string subjectId, string unitId, int maximumQuestionCount)
        {
            _subjectId = subjectId;
            _unitId = unitId;
            MaximumQuestionCount = maximumQuestionCount;
        }

        /// <summary>指定した問題だけをすべて出す練習を指定します。</summary>
        private PracticeRequest(string subjectId, string unitId, IReadOnlyList<string> questionIds)
            : this(subjectId, unitId, 0)
        {
            _questionIds = questionIds;
        }

        public int MaximumQuestionCount { get; private set; }

        /// <summary>範囲の名前を保ったまま、指定した問題だけを解き直す練習を作ります。</summary>
        public PracticeRequest CreateRetry(IReadOnlyList<string> questionIds)
        {
            return new PracticeRequest(_subjectId, _unitId, questionIds);
        }

        /// <summary>範囲に含まれる問題をCatalogから取得します。</summary>
        public IReadOnlyList<QuestionData> GetQuestions(QuestionCatalogAsset catalog)
        {
            if (_questionIds != null)
            {
                List<QuestionData> questions = new List<QuestionData>(_questionIds.Count);
                for (int index = 0; index < _questionIds.Count; index++)
                {
                    QuestionData question = catalog.GetById(_questionIds[index]);
                    if (question != null)
                    {
                        questions.Add(question);
                    }
                }

                return questions;
            }

            if (_subjectId == null)
            {
                return catalog.Questions;
            }

            return _unitId == null
                ? catalog.GetBySubject(_subjectId)
                : catalog.GetBySubjectAndUnit(_subjectId, _unitId);
        }

        /// <summary>画面に出す範囲の名前を返します。</summary>
        public string GetDisplayName(QuestionCatalogAsset catalog)
        {
            string name = _unitId != null ? catalog.GetUnitDisplayName(_unitId) : "全科目";
            SubjectDefinition subject;
            if (_unitId == null && SubjectDefinition.TryGetById(_subjectId, out subject))
            {
                name = subject.DisplayName;
            }

            return _questionIds == null ? name : name + "（解き直し）";
        }
    }
}
