using System;
using System.Collections.Generic;
using StudyRPG.Domain;

namespace StudyRPG.Application
{
    /// <summary>対戦と練習で共通の、問題の検証、重複排除、出題順を扱います。</summary>
    internal static class QuestionSelection
    {
        /// <summary>問題IDを重複排除しながら有効な問題一覧を作成します。</summary>
        public static List<QuestionData> CreateUniqueQuestionList(IReadOnlyList<QuestionData> availableQuestions)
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

        /// <summary>出題に使用できる問題データの必須項目を検証します。</summary>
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

            if (question.format == QuestionFormat.PickTwo && !question.CanAnswer(question.GetCorrectChoices()))
            {
                throw new ArgumentException("「2つ選ぶ」問題の正解番号が不正です。", "availableQuestions");
            }

            if (question.format == QuestionFormat.TrueFalse && !HasMarkForEachStatement(question))
            {
                throw new ArgumentException("「○×の組み合わせ」問題の記述と選択肢の数が合いません。", "availableQuestions");
            }
        }

        /// <summary>記述があり、どの選択肢にも記述と同じ数の○×があるかを返します。</summary>
        private static bool HasMarkForEachStatement(QuestionData question)
        {
            if (question.statements == null || question.statements.Length == 0)
            {
                return false;
            }

            foreach (string choice in question.choices)
            {
                if (choice == null || choice.Length != question.statements.Length)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>出題順を乱数でシャッフルし、不正な乱数範囲を検出します。</summary>
        public static void Shuffle(List<QuestionData> questions, IBattleRandomSource randomSource)
        {
            for (int i = questions.Count - 1; i > 0; i--)
            {
                int swapIndex = GetRandom(randomSource, i + 1);
                QuestionData question = questions[i];
                questions[i] = questions[swapIndex];
                questions[swapIndex] = question;
            }
        }

        /// <summary>シャッフル済みの問題を、各科目の1問目、2問目の順に並べ直し、出題科目の偏りを抑えます。</summary>
        public static List<QuestionData> SpreadSubjects(List<QuestionData> shuffledQuestions)
        {
            Dictionary<string, int> subjectCounts =
                new Dictionary<string, int>(StringComparer.Ordinal);
            List<List<QuestionData>> rounds = new List<List<QuestionData>>();
            for (int i = 0; i < shuffledQuestions.Count; i++)
            {
                QuestionData question = shuffledQuestions[i];
                string subjectId = question.subjectId ?? "";
                int round;
                subjectCounts.TryGetValue(subjectId, out round);
                subjectCounts[subjectId] = round + 1;
                if (round == rounds.Count)
                {
                    rounds.Add(new List<QuestionData>());
                }

                rounds[round].Add(question);
            }

            List<QuestionData> questions = new List<QuestionData>(shuffledQuestions.Count);
            for (int i = 0; i < rounds.Count; i++)
            {
                questions.AddRange(rounds[i]);
            }

            return questions;
        }

        /// <summary>乱数を取得し、範囲外の値を返す乱数源を検出します。</summary>
        public static int GetRandom(IBattleRandomSource randomSource, int maxExclusive)
        {
            int value = randomSource.Next(maxExclusive);
            if (value < 0 || value >= maxExclusive)
            {
                throw new InvalidOperationException("乱数源が範囲外の値を返しました。");
            }

            return value;
        }
    }

    /// <summary>標準の乱数を使う乱数源です。</summary>
    internal sealed class SystemBattleRandomSource : IBattleRandomSource
    {
        private readonly Random _random = new Random();

        /// <summary>標準乱数で指定上限未満の値を返します。</summary>
        public int Next(int maxExclusive)
        {
            return _random.Next(maxExclusive);
        }
    }
}
