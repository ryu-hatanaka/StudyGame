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

    /// <summary>問題の抽出・シャッフル、ライバルの回答、回答判定を調整します。</summary>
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

        /// <summary>通常バトルモードと「ふつう」のライバルで出題セッションを作成します。</summary>
        public BattleSession CreateSession(IReadOnlyList<QuestionData> availableQuestions)
        {
            return CreateSession(availableQuestions, BattleMode.Normal);
        }

        /// <summary>指定したモードと「ふつう」のライバルでバトルセッションを作成します。</summary>
        public BattleSession CreateSession(IReadOnlyList<QuestionData> availableQuestions, BattleMode mode)
        {
            return CreateSession(availableQuestions, mode, RivalStrength.Normal);
        }

        /// <summary>モードに応じた出題順で重複なしのバトルセッションを作成し、ライバルの回答を開始前に確定します。</summary>
        public BattleSession CreateSession(
            IReadOnlyList<QuestionData> availableQuestions,
            BattleMode mode,
            RivalStrength rivalStrength)
        {
            if (availableQuestions == null)
            {
                throw new ArgumentNullException("availableQuestions");
            }

            if (mode != BattleMode.Normal &&
                mode != BattleMode.Review &&
                mode != BattleMode.Random)
            {
                throw new ArgumentOutOfRangeException("mode");
            }

            List<QuestionData> questions = QuestionSelection.CreateUniqueQuestionList(availableQuestions);
            if (questions.Count == 0)
            {
                throw new ArgumentException("戦闘を開始するには1問以上必要です。", "availableQuestions");
            }

            if (mode != BattleMode.Review)
            {
                QuestionSelection.Shuffle(questions, _randomSource);
            }

            if (mode == BattleMode.Random)
            {
                questions = QuestionSelection.SpreadSubjects(questions);
            }

            TrimToMaximumQuestionCount(questions);

            return new BattleSession(
                questions.AsReadOnly(),
                DecideRivalChoices(questions, rivalStrength),
                _balanceConfig,
                mode,
                rivalStrength);
        }

        /// <summary>自分の回答に影響されないよう、全問分のライバルの回答を開始前に決めます。</summary>
        private ChoiceSet[] DecideRivalChoices(List<QuestionData> questions, RivalStrength rivalStrength)
        {
            ChoiceSet[] rivalChoices = new ChoiceSet[questions.Count];
            for (int i = 0; i < questions.Count; i++)
            {
                QuestionData question = questions[i];
                int correctPercentage = _balanceConfig.GetRivalCorrectPercentage(
                    rivalStrength,
                    question.difficulty);
                bool hasWrongAnswer = question.choices.Length > question.RequiredChoiceCount;
                rivalChoices[i] =
                    !hasWrongAnswer || QuestionSelection.GetRandom(_randomSource, 100) < correctPercentage
                        ? question.GetCorrectChoices()
                        : GetWrongChoices(question);
            }

            return rivalChoices;
        }

        /// <summary>正解を除いた答えから、同じ確率で1つ選びます。「2つ選ぶ」問題では、選択肢の組が1つの答えです。</summary>
        private ChoiceSet GetWrongChoices(QuestionData question)
        {
            if (question.format == QuestionFormat.PickTwo)
            {
                return GetWrongPair(question);
            }

            int choiceIndex = QuestionSelection.GetRandom(_randomSource, question.choices.Length - 1);
            return ChoiceSet.Of(choiceIndex >= question.correctIndex ? choiceIndex + 1 : choiceIndex);
        }

        /// <summary>正解の組を除いた2つの選択肢の組から、同じ確率で1つ選びます。</summary>
        private ChoiceSet GetWrongPair(QuestionData question)
        {
            ChoiceSet correctChoices = question.GetCorrectChoices();
            List<ChoiceSet> wrongPairs = new List<ChoiceSet>();
            for (int first = 0; first < question.choices.Length; first++)
            {
                for (int second = first + 1; second < question.choices.Length; second++)
                {
                    ChoiceSet pair = ChoiceSet.Of(first, second);
                    if (!pair.Equals(correctChoices))
                    {
                        wrongPairs.Add(pair);
                    }
                }
            }

            return wrongPairs[QuestionSelection.GetRandom(_randomSource, wrongPairs.Count)];
        }

        /// <summary>バランス設定で定めた最大出題数へ問題一覧を制限します。</summary>
        private void TrimToMaximumQuestionCount(List<QuestionData> questions)
        {
            if (questions.Count > _balanceConfig.MaxQuestionCount)
            {
                questions.RemoveRange(_balanceConfig.MaxQuestionCount, questions.Count - _balanceConfig.MaxQuestionCount);
            }
        }

        /// <summary>選択肢を1つだけ選んで回答します。</summary>
        public BattleAnswerResult Answer(BattleSession session, int choiceIndex)
        {
            return Answer(session, ChoiceSet.Of(choiceIndex));
        }

        /// <summary>選択肢をセッションへ確定し、回答判定とHP更新結果を返します。</summary>
        public BattleAnswerResult Answer(BattleSession session, ChoiceSet selectedChoices)
        {
            if (session == null)
            {
                throw new ArgumentNullException("session");
            }

            return session.SubmitAnswer(selectedChoices);
        }
    }
}
