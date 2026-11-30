using System;
using System.Collections.Generic;
using StudyRPG.Domain;

namespace StudyRPG.Application
{
    public interface IBattleRandomSource
    {
        int Next(int maxExclusive);
    }

    /// <summary>問題の抽出・シャッフルと回答判定を調整します。</summary>
    public sealed class BattleService
    {
        private readonly IBattleRandomSource _randomSource;
        private readonly BattleBalanceConfig _balanceConfig;

        public BattleService()
            : this(new SystemBattleRandomSource(), BattleBalanceConfig.Default)
        {
        }

        public BattleService(IBattleRandomSource randomSource)
            : this(randomSource, BattleBalanceConfig.Default)
        {
        }

        public BattleService(IBattleRandomSource randomSource, BattleBalanceConfig balanceConfig)
        {
            if (randomSource == null)
            {
                throw new ArgumentNullException("randomSource");
            }

            if (balanceConfig == null)
            {
                throw new ArgumentNullException("balanceConfig");
            }

            _randomSource = randomSource;
            _balanceConfig = balanceConfig;
        }

        public BattleSession CreateSession(IReadOnlyList<QuestionData> availableQuestions)
        {
            return CreateSession(availableQuestions, BattleMode.Normal);
        }

        public BattleSession CreateSession(IReadOnlyList<QuestionData> availableQuestions, BattleMode mode)
        {
            if (availableQuestions == null)
            {
                throw new ArgumentNullException("availableQuestions");
            }

            if (mode != BattleMode.Normal && mode != BattleMode.Review)
            {
                throw new ArgumentOutOfRangeException("mode");
            }

            List<QuestionData> questions = CreateUniqueQuestionList(availableQuestions);
            if (questions.Count == 0)
            {
                throw new ArgumentException("戦闘を開始するには1問以上必要です。", "availableQuestions");
            }

            if (mode == BattleMode.Normal)
            {
                Shuffle(questions);
            }

            TrimToMaximumQuestionCount(questions);

            return new BattleSession(questions.AsReadOnly(), _balanceConfig);
        }

        private static List<QuestionData> CreateUniqueQuestionList(IReadOnlyList<QuestionData> availableQuestions)
        {
            List<QuestionData> questions = new List<QuestionData>();
            HashSet<string> questionIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < availableQuestions.Count; i++)
            {
                QuestionData question = availableQuestions[i];
                ValidateQuestion(question);
                if (questionIds.Add(question.id))
                {
                    questions.Add(question);
                }
            }

            return questions;
        }

        private static void ValidateQuestion(QuestionData question)
        {
            if (question == null)
            {
                throw new ArgumentException("問題一覧にnullが含まれています。", "availableQuestions");
            }

            if (string.IsNullOrEmpty(question.id))
            {
                throw new ArgumentException("問題IDが空の問題は使用できません。", "availableQuestions");
            }

            if (question.choices == null || question.choices.Length == 0
                || question.correctIndex < 0 || question.correctIndex >= question.choices.Length)
            {
                throw new ArgumentException("選択肢または正解番号が不正な問題が含まれています。", "availableQuestions");
            }
        }

        private void TrimToMaximumQuestionCount(List<QuestionData> questions)
        {
            if (questions.Count > _balanceConfig.MaxQuestionCount)
            {
                questions.RemoveRange(_balanceConfig.MaxQuestionCount, questions.Count - _balanceConfig.MaxQuestionCount);
            }
        }

        public BattleAnswerResult Answer(BattleSession session, int choiceIndex)
        {
            if (session == null)
            {
                throw new ArgumentNullException("session");
            }

            return session.SubmitAnswer(choiceIndex);
        }

        private void Shuffle(List<QuestionData> questions)
        {
            for (int i = questions.Count - 1; i > 0; i--)
            {
                int swapIndex = _randomSource.Next(i + 1);
                if (swapIndex < 0 || swapIndex > i)
                {
                    throw new InvalidOperationException("乱数源が範囲外の値を返しました。");
                }

                QuestionData question = questions[i];
                questions[i] = questions[swapIndex];
                questions[swapIndex] = question;
            }
        }

        private sealed class SystemBattleRandomSource : IBattleRandomSource
        {
            private readonly Random _random = new Random();

            public int Next(int maxExclusive)
            {
                return _random.Next(maxExclusive);
            }
        }
    }
}
