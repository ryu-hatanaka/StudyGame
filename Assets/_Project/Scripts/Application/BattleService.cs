using System;
using System.Collections.Generic;
using StudyRPG.Domain;

namespace StudyRPG.Application
{
    public interface IBattleRandomSource
    {
        /// <summary>指定範囲内の乱数を返します。</summary>
        int Next(int maxExclusive);
    }

    /// <summary>問題の抽出・シャッフルと回答判定を調整します。</summary>
    public sealed class BattleService
    {
        private readonly IBattleRandomSource _randomSource;
        private readonly BattleBalanceConfig _balanceConfig;

        /// <summary>標準乱数源と標準バランス設定でバトルサービスを作成します。</summary>
        public BattleService()
            : this(new SystemBattleRandomSource(), BattleBalanceConfig.Default)
        {
        }

        /// <summary>指定した乱数源と標準バランス設定でバトルサービスを作成します。</summary>
        public BattleService(IBattleRandomSource randomSource)
            : this(randomSource, BattleBalanceConfig.Default)
        {
        }

        /// <summary>テストや調整可能な乱数源・バランス設定でバトルサービスを作成します。</summary>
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

        /// <summary>通常バトルモードで出題セッションを作成します。</summary>
        public BattleSession CreateSession(IReadOnlyList<QuestionData> availableQuestions)
        {
            return CreateSession(availableQuestions, BattleMode.Normal);
        }

        /// <summary>モードに応じた出題順で重複なしのバトルセッションを作成します。</summary>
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

            return new BattleSession(questions.AsReadOnly(), _balanceConfig, mode);
        }

        /// <summary>問題IDを重複排除しながら有効な問題一覧を作成します。</summary>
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

        /// <summary>バトルに使用できる問題データの必須項目を検証します。</summary>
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

        /// <summary>バランス設定で定めた最大出題数へ問題一覧を制限します。</summary>
        private void TrimToMaximumQuestionCount(List<QuestionData> questions)
        {
            if (questions.Count > _balanceConfig.MaxQuestionCount)
            {
                questions.RemoveRange(_balanceConfig.MaxQuestionCount, questions.Count - _balanceConfig.MaxQuestionCount);
            }
        }

        /// <summary>選択肢をセッションへ確定し、回答判定とHP更新結果を返します。</summary>
        public BattleAnswerResult Answer(BattleSession session, int choiceIndex)
        {
            if (session == null)
            {
                throw new ArgumentNullException("session");
            }

            return session.SubmitAnswer(choiceIndex);
        }

        /// <summary>通常バトルの出題順を乱数でシャッフルし、不正な乱数範囲を検出します。</summary>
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

            /// <summary>標準乱数で指定上限未満の値を返します。</summary>
            public int Next(int maxExclusive)
            {
                return _random.Next(maxExclusive);
            }
        }
    }
}
