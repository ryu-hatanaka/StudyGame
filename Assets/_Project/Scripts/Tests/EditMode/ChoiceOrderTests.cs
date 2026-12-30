using System;
using System.Collections.Generic;
using NUnit.Framework;
using StudyRPG.Application;
using StudyRPG.Domain;

namespace StudyRPG.Tests.EditMode
{
    /// <summary>選択肢の並べ替えと、画面の位置から元の番号への変換を検証します。</summary>
    public sealed class ChoiceOrderTests
    {
        private const int CHOICE_COUNT = 5;

        private static readonly DateTime UtcNow =
            new DateTime(2026, 12, 30, 2, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime LocalNow = new DateTime(2026, 12, 30, 11, 0, 0);

        /// <summary>5つの選択肢が1回ずつ現れることを確認します。</summary>
        [Test]
        public void CreateShuffled_KeepsEveryChoiceOnce()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                ChoiceOrder order = ChoiceOrder.CreateShuffled(CHOICE_COUNT, new SeededRandomSource(seed));
                ChoiceSet choices = default(ChoiceSet);
                for (int position = 0; position < CHOICE_COUNT; position++)
                {
                    choices = choices.Toggle(order.GetChoiceIndex(position));
                }

                Assert.That(order.Count, Is.EqualTo(CHOICE_COUNT));
                Assert.That(choices, Is.EqualTo(ChoiceSet.Of(0, 1, 2, 3, 4)));
            }
        }

        /// <summary>同じ種なら同じ並びになり、続けて作ると並びが変わることを確認します。</summary>
        [Test]
        public void CreateShuffled_IsReproducibleAndChangesEachTime()
        {
            IBattleRandomSource first = new SeededRandomSource(3);
            IBattleRandomSource second = new SeededRandomSource(3);
            HashSet<string> orders = new HashSet<string>();
            for (int index = 0; index < 50; index++)
            {
                string text = GetText(ChoiceOrder.CreateShuffled(CHOICE_COUNT, first));
                Assert.That(GetText(ChoiceOrder.CreateShuffled(CHOICE_COUNT, second)), Is.EqualTo(text));
                orders.Add(text);
            }

            Assert.That(orders.Count, Is.GreaterThan(20));
        }

        /// <summary>どの番号の正解も、5つの位置と120通りの並びへ偏りなく出ることを確認します。</summary>
        [Test]
        public void CreateShuffled_DoesNotFavorAnyPosition()
        {
            const int TRIAL_COUNT = 120000;
            int[,] counts = new int[CHOICE_COUNT, CHOICE_COUNT];
            Dictionary<string, int> orderCounts = new Dictionary<string, int>();
            IBattleRandomSource randomSource = new SeededRandomSource(20261230);
            for (int trial = 0; trial < TRIAL_COUNT; trial++)
            {
                ChoiceOrder order = ChoiceOrder.CreateShuffled(CHOICE_COUNT, randomSource);
                for (int position = 0; position < CHOICE_COUNT; position++)
                {
                    counts[order.GetChoiceIndex(position), position]++;
                }

                string text = GetText(order);
                int count;
                orderCounts.TryGetValue(text, out count);
                orderCounts[text] = count + 1;
            }

            foreach (int count in counts)
            {
                Assert.That(count, Is.EqualTo(TRIAL_COUNT / CHOICE_COUNT).Within(3).Percent);
            }

            Assert.That(orderCounts.Count, Is.EqualTo(120));
            Assert.That(orderCounts.Values, Is.All.InRange(800, 1200));
        }

        /// <summary>乱数を指定しない場合も、並びが混ざることを確認します。</summary>
        [Test]
        public void CreateShuffled_UsesDefaultRandomSource()
        {
            HashSet<string> orders = new HashSet<string>();
            for (int index = 0; index < 100; index++)
            {
                orders.Add(GetText(ChoiceOrder.CreateShuffled(CHOICE_COUNT)));
            }

            Assert.That(orders.Count, Is.GreaterThan(20));
        }

        /// <summary>画面の位置で選んだ答えが、3つの形式とも元の番号で正しく判定され、履歴に正誤が残ることを確認します。</summary>
        [Test]
        public void Answer_ByPositionIsJudgedWithOriginalIndexes([Values] QuestionFormat format)
        {
            for (int seed = 0; seed < 30; seed++)
            {
                QuestionData question = CreateQuestion(format);
                string correctText = QuestionText.GetCorrectAnswer(question);
                ChoiceOrder order = ChoiceOrder.CreateShuffled(CHOICE_COUNT, new SeededRandomSource(seed));
                ChoiceSet correct = SelectByText(question, order, true);
                ChoiceSet wrong = SelectByText(question, order, false);

                Assert.That(Practice(question, correct), Is.True);
                Assert.That(Practice(question, wrong), Is.False);
                Assert.That(Battle(question, correct), Is.EqualTo(BattleAnswerStatus.Correct));
                Assert.That(Battle(question, wrong), Is.EqualTo(BattleAnswerStatus.Incorrect));
                Assert.That(QuestionText.GetCorrectAnswer(question), Is.EqualTo(correctText));
            }
        }

        /// <summary>解説の正解が、画面の位置の番号で、画面の順に並ぶことを確認します。</summary>
        [Test]
        public void GetCorrectAnswer_UsesNumbersOnScreen([Values] QuestionFormat format)
        {
            for (int seed = 0; seed < 30; seed++)
            {
                QuestionData question = CreateQuestion(format);
                ChoiceOrder order = ChoiceOrder.CreateShuffled(CHOICE_COUNT, new SeededRandomSource(seed));
                List<string> expected = new List<string>();
                for (int position = 0; position < CHOICE_COUNT; position++)
                {
                    int choiceIndex = order.GetChoiceIndex(position);
                    if (question.GetCorrectChoices().Contains(choiceIndex))
                    {
                        expected.Add(
                            "正解: " + (position + 1) + ". " + QuestionText.GetChoiceText(question, choiceIndex));
                    }
                }

                Assert.That(
                    QuestionText.GetCorrectAnswer(question, order),
                    Is.EqualTo(string.Join("\n", expected)));
            }
        }

        /// <summary>画面に出る文だけを見て、正しい答えか、正しくない答えを選びます。</summary>
        private static ChoiceSet SelectByText(QuestionData question, ChoiceOrder order, bool isCorrect)
        {
            string[] targets = question.format == QuestionFormat.PickTwo
                ? new[] { "イ", isCorrect ? "エ" : "ア" }
                : question.format == QuestionFormat.TrueFalse
                    ? new[] { isCorrect ? "A○ B× C○" : "A○ B○ C○" }
                    : new[] { isCorrect ? "イ" : "オ" };
            ChoiceSet choices = default(ChoiceSet);
            for (int position = 0; position < order.Count; position++)
            {
                int choiceIndex = order.GetChoiceIndex(position);
                if (Array.IndexOf(targets, QuestionText.GetChoiceText(question, choiceIndex)) >= 0)
                {
                    choices = choices.Toggle(choiceIndex);
                }
            }

            return choices;
        }

        /// <summary>1問だけの練習で答え、履歴が結果と合うことを確かめて正誤を返します。</summary>
        private static bool Practice(QuestionData question, ChoiceSet choices)
        {
            SaveData saveData = SaveData.CreateForNewUser();
            List<QuestionData> questions = new List<QuestionData> { question };
            PracticeRun run = new PracticeRun(
                new PracticeService().CreateSession(questions, 0), saveData, questions, new UnitDefinition[0]);
            bool isCorrect;
            Assert.That(run.TryAnswer(choices, UtcNow, LocalNow, out isCorrect), Is.True);
            Assert.That(saveData.questionHistories, Has.Length.EqualTo(1));
            Assert.That(saveData.questionHistories[0].questionId, Is.EqualTo(question.id));
            Assert.That(saveData.questionHistories[0].correctCount, Is.EqualTo(isCorrect ? 1 : 0));
            Assert.That(saveData.questionHistories[0].incorrectCount, Is.EqualTo(isCorrect ? 0 : 1));
            return isCorrect;
        }

        /// <summary>1問だけの対戦で答え、判定を返します。</summary>
        private static BattleAnswerStatus Battle(QuestionData question, ChoiceSet choices)
        {
            return new BattleService(new SeededRandomSource(1))
                .CreateSession(new List<QuestionData> { question })
                .SubmitAnswer(choices).Status;
        }

        /// <summary>並びを「20341」のような文字列にします。</summary>
        private static string GetText(ChoiceOrder order)
        {
            string text = "";
            for (int position = 0; position < order.Count; position++)
            {
                text += order.GetChoiceIndex(position);
            }

            return text;
        }

        /// <summary>2番目、または2番目と4番目が正解の問題を作ります。</summary>
        private static QuestionData CreateQuestion(QuestionFormat format)
        {
            bool isTrueFalse = format == QuestionFormat.TrueFalse;
            return new QuestionData
            {
                id = "q",
                subjectId = "child_health",
                unitId = "u1",
                questionText = "問題",
                choices = isTrueFalse
                    ? new[] { "○○○", "○×○", "×○×", "××○", "×××" }
                    : new[] { "ア", "イ", "ウ", "エ", "オ" },
                correctIndex = 1,
                explanation = "理由",
                format = format,
                correctIndex2 = format == QuestionFormat.PickTwo ? 3 : 0,
                statements = isTrueFalse ? new[] { "記述1", "記述2", "記述3" } : null
            };
        }

        /// <summary>種から同じ並びを再現する乱数です。</summary>
        private sealed class SeededRandomSource : IBattleRandomSource
        {
            private readonly Random _random;

            /// <summary>乱数の種を指定します。</summary>
            public SeededRandomSource(int seed)
            {
                _random = new Random(seed);
            }

            /// <summary>次の値を返します。</summary>
            public int Next(int maxExclusive)
            {
                return _random.Next(maxExclusive);
            }
        }
    }
}
