using System;
using System.Collections.Generic;
using NUnit.Framework;
using StudyRPG.Application;
using StudyRPG.Domain;

namespace StudyRPG.Tests.EditMode
{
    /// <summary>「2つ選ぶ」と「○×の組み合わせ」の判定、対戦、練習、復習、表示文を検証します。</summary>
    public sealed class QuestionFormatTests
    {
        private static readonly DateTime UtcNow =
            new DateTime(2026, 12, 29, 8, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime LocalNow = new DateTime(2026, 12, 29, 17, 0, 0);

        /// <summary>選択の切り替え、数、比較が、選んだ順番に関係なく働くことを確認します。</summary>
        [Test]
        public void ChoiceSet_TogglesAndComparesWithoutOrder()
        {
            ChoiceSet choices = default(ChoiceSet).Toggle(3).Toggle(1);

            Assert.That(choices, Is.EqualTo(ChoiceSet.Of(1, 3)));
            Assert.That(choices.Count, Is.EqualTo(2));
            Assert.That(choices.First, Is.EqualTo(1));
            Assert.That(choices.Toggle(3), Is.EqualTo(ChoiceSet.Of(1)));
            Assert.That(choices.IsWithin(3), Is.False);
            Assert.That(choices.IsWithin(4), Is.True);
            Assert.That(ChoiceSet.Of(-1, 99).Count, Is.Zero);
            Assert.That(default(ChoiceSet).First, Is.EqualTo(-1));
        }

        /// <summary>「2つ選ぶ」問題は、両方が合ったときだけ正解になり、部分点がないことを確認します。</summary>
        [TestCase(1, 3, true)]
        [TestCase(3, 1, true)]
        [TestCase(1, 2, false)]
        [TestCase(0, 3, false)]
        [TestCase(0, 4, false)]
        public void SubmitAnswer_PickTwoNeedsBothChoices(int first, int second, bool isCorrect)
        {
            BattleSession session = CreateWrongRivalService().CreateSession(CreateQuestions(QuestionFormat.PickTwo, 3));

            BattleAnswerResult answer = session.SubmitAnswer(ChoiceSet.Of(first, second));

            Assert.That(answer.Status, Is.EqualTo(isCorrect ? BattleAnswerStatus.Correct : BattleAnswerStatus.Incorrect));
            Assert.That(answer.DamageToRival, Is.EqualTo(isCorrect ? 35 : 0));
        }

        /// <summary>「2つ選ぶ」問題では、1つ、3つ、範囲外の選択を受け付けず、答え直せることを確認します。</summary>
        [Test]
        public void SubmitAnswer_PickTwoRejectsOtherCounts()
        {
            BattleSession session = CreateWrongRivalService().CreateSession(CreateQuestions(QuestionFormat.PickTwo, 3));
            ChoiceSet[] invalidChoices =
            {
                default(ChoiceSet), ChoiceSet.Of(1), ChoiceSet.Of(1, 2, 3), ChoiceSet.Of(1, 5)
            };

            foreach (ChoiceSet choices in invalidChoices)
            {
                Assert.That(session.SubmitAnswer(choices).Status, Is.EqualTo(BattleAnswerStatus.InvalidChoice));
            }

            Assert.That(session.EnemyHp, Is.EqualTo(100));
            Assert.That(session.PlayerHp, Is.EqualTo(100));
            Assert.That(session.SubmitAnswer(ChoiceSet.Of(1, 3)).Status, Is.EqualTo(BattleAnswerStatus.Correct));
        }

        /// <summary>同じ乱数なら、出題形式が違ってもダメージなどの結果が変わらないことを確認します。</summary>
        [Test]
        public void Battle_UsesSameNumbersForEveryFormat()
        {
            string single = PlayBattle(QuestionFormat.Single);

            Assert.That(PlayBattle(QuestionFormat.PickTwo), Is.EqualTo(single));
            Assert.That(PlayBattle(QuestionFormat.TrueFalse), Is.EqualTo(single));
        }

        /// <summary>ライバルは、形式に合う数だけ選び、「2つ選ぶ」の誤答9組すべてを選びうることを確認します。</summary>
        [Test]
        public void Rival_AnswersInQuestionFormat()
        {
            HashSet<ChoiceSet> wrongPairs = new HashSet<ChoiceSet>();
            for (int draw = 0; draw < 9; draw++)
            {
                wrongPairs.Add(GetRivalChoices(QuestionFormat.PickTwo, 99, draw));
            }

            Assert.That(wrongPairs, Has.Count.EqualTo(9));
            Assert.That(wrongPairs.Contains(ChoiceSet.Of(1, 3)), Is.False);
            foreach (ChoiceSet pair in wrongPairs)
            {
                Assert.That(pair.Count, Is.EqualTo(2));
                Assert.That(pair.IsWithin(5), Is.True);
            }

            Assert.That(GetRivalChoices(QuestionFormat.PickTwo, 0, 0), Is.EqualTo(ChoiceSet.Of(1, 3)));
            Assert.That(GetRivalChoices(QuestionFormat.TrueFalse, 0, 0), Is.EqualTo(ChoiceSet.Of(1)));
            Assert.That(GetRivalChoices(QuestionFormat.TrueFalse, 99, 0).Count, Is.EqualTo(1));
        }

        /// <summary>形式が混ざっても、全問正解ならライバルの強さや回答に関係なく勝つことを確認します。</summary>
        [Test]
        public void AllCorrect_AlwaysWinsWithMixedFormats(
            [Values] RivalStrength strength,
            [Values(BattleMode.Normal, BattleMode.Review, BattleMode.Random)] BattleMode mode)
        {
            for (int seed = 0; seed < 50; seed++)
            {
                BattleSession session = new BattleService(new SeededRandomSource(seed))
                    .CreateSession(CreateMixedQuestions(12), mode, strength);
                BattleAnswerResult answer;
                for (int index = 0; index < 12 && !session.IsFinished; index++)
                {
                    answer = session.SubmitAnswer(session.CurrentQuestion.GetCorrectChoices());
                    Assert.That(answer.Status, Is.EqualTo(BattleAnswerStatus.Correct));
                    if (session.IsFinished)
                    {
                        Assert.That(answer.BattleResult.isVictory, Is.True, "seed " + seed);
                    }

                    session.AdvanceToNextQuestion();
                }

                Assert.That(session.IsFinished, Is.True);
            }
        }

        /// <summary>練習でも両方が合ったときだけ正解とし、履歴へ正誤だけを記録することを確認します。</summary>
        [Test]
        public void Practice_RecordsPickTwoAsCorrectOrIncorrect()
        {
            SaveData saveData = SaveData.CreateForNewUser();
            List<QuestionData> questions = CreateQuestions(QuestionFormat.PickTwo, 2);
            PracticeRun run = new PracticeRun(
                new PracticeService().CreateSession(questions, 0), saveData, questions, new UnitDefinition[0]);
            bool isCorrect;

            Assert.That(run.TryAnswer(1, UtcNow, LocalNow, out isCorrect), Is.False);
            Assert.That(saveData.questionHistories, Is.Empty);
            Assert.That(run.TryAnswer(ChoiceSet.Of(1, 2), UtcNow, LocalNow, out isCorrect), Is.True);
            Assert.That(isCorrect, Is.False);
            run.Session.AdvanceToNextQuestion();
            Assert.That(run.TryAnswer(ChoiceSet.Of(3, 1), UtcNow, LocalNow, out isCorrect), Is.True);
            Assert.That(isCorrect, Is.True);

            Assert.That(saveData.questionHistories, Has.Length.EqualTo(2));
            Assert.That(run.Session.IncorrectQuestionIds, Has.Count.EqualTo(1));
        }

        /// <summary>形式の決まりに合わない問題では、対戦も練習も始めないことを確認します。</summary>
        [Test]
        public void CreateSession_RejectsBrokenFormats()
        {
            QuestionData samePair = CreateQuestion("a", QuestionFormat.PickTwo);
            samePair.correctIndex2 = samePair.correctIndex;
            QuestionData outOfRange = CreateQuestion("b", QuestionFormat.PickTwo);
            outOfRange.correctIndex2 = 5;
            QuestionData noStatements = CreateQuestion("c", QuestionFormat.TrueFalse);
            noStatements.statements = null;
            QuestionData shortMarks = CreateQuestion("d", QuestionFormat.TrueFalse);
            shortMarks.choices[4] = "○×";

            foreach (QuestionData question in new[] { samePair, outOfRange, noStatements, shortMarks })
            {
                List<QuestionData> questions = new List<QuestionData> { question };
                Assert.Throws<ArgumentException>(() => new BattleService().CreateSession(questions), question.id);
                Assert.Throws<ArgumentException>(
                    () => new PracticeService().CreateSession(questions, 0), question.id);
            }
        }

        /// <summary>正解と振り返りの文が、形式ごとの正しい答えを示すことを確認します。</summary>
        [Test]
        public void QuestionText_ShowsAnswerForEveryFormat()
        {
            QuestionData single = CreateQuestion("a", QuestionFormat.Single);
            QuestionData pickTwo = CreateQuestion("b", QuestionFormat.PickTwo);
            QuestionData trueFalse = CreateQuestion("c", QuestionFormat.TrueFalse);

            Assert.That(QuestionText.GetReview(single), Is.EqualTo("・問題\n正解: 2. イ\n解説: 理由"));
            Assert.That(QuestionText.GetReview(pickTwo), Is.EqualTo("・問題\n正解: 2. イ\n正解: 4. エ\n解説: 理由"));
            Assert.That(
                QuestionText.GetReview(trueFalse),
                Is.EqualTo("・問題\nA○ 記述1\nB× 記述2\nC○ 記述3\n正解: 2. A○ B× C○\n解説: 理由"));
        }

        /// <summary>2つの形式の案内は1枚ずつで、「あそび方」にも説明があることを確認します。</summary>
        [Test]
        public void Guides_ExplainBothFormats()
        {
            IReadOnlyList<HelpTopic> topics = GuideContent.CreateBattleTopics(BattleBalanceConfig.Default);
            int count = 0;
            foreach (HelpTopic topic in topics)
            {
                count += topic.Section == GuideContent.FORMAT_SECTION ? 1 : 0;
            }

            Assert.That(GuideContent.CreatePickTwoPages().Count, Is.EqualTo(1));
            Assert.That(GuideContent.CreateTrueFalsePages().Count, Is.EqualTo(1));
            Assert.That(count, Is.EqualTo(2));
        }

        /// <summary>正解と不正解を交互に答え、毎回のダメージとHPを文字列にまとめます。</summary>
        private static string PlayBattle(QuestionFormat format)
        {
            BattleSession session = CreateWrongRivalService().CreateSession(CreateQuestions(format, 8));
            List<string> results = new List<string>();
            for (int index = 0; index < 8 && !session.IsFinished; index++)
            {
                ChoiceSet correct = session.CurrentQuestion.GetCorrectChoices();
                ChoiceSet wrong = format == QuestionFormat.PickTwo ? ChoiceSet.Of(1, 2) : ChoiceSet.Of(0);
                BattleAnswerResult answer = session.SubmitAnswer(index % 3 == 2 ? wrong : correct);
                results.Add(
                    answer.Status + "/" + answer.DamageToRival + "/" + answer.DamageToPlayer + "/" +
                    session.PlayerHp + "/" + session.EnemyHp);
                session.AdvanceToNextQuestion();
            }

            return string.Join(",", results);
        }

        /// <summary>1問だけの対戦を指定した乱数で作り、ライバルの答えを返します。</summary>
        private static ChoiceSet GetRivalChoices(QuestionFormat format, int accuracyDraw, int choiceDraw)
        {
            QuestionData question = CreateQuestion("q", format);
            BattleSession session = new BattleService(new ScriptedRandomSource(accuracyDraw, choiceDraw))
                .CreateSession(new List<QuestionData> { question }, BattleMode.Review, RivalStrength.Hard);
            return session.SubmitAnswer(question.GetCorrectChoices()).RivalChoices;
        }

        /// <summary>ライバルが必ず間違える対戦サービスを作ります。</summary>
        private static BattleService CreateWrongRivalService()
        {
            return new BattleService(new ScriptedRandomSource());
        }

        /// <summary>3つの形式を順番に混ぜた問題を作ります。</summary>
        private static List<QuestionData> CreateMixedQuestions(int count)
        {
            List<QuestionData> questions = new List<QuestionData>();
            for (int index = 0; index < count; index++)
            {
                questions.Add(CreateQuestion("q" + index, (QuestionFormat)(index % 3)));
            }

            return questions;
        }

        /// <summary>同じ形式の問題を指定した数だけ作ります。</summary>
        private static List<QuestionData> CreateQuestions(QuestionFormat format, int count)
        {
            List<QuestionData> questions = new List<QuestionData>();
            for (int index = 0; index < count; index++)
            {
                questions.Add(CreateQuestion("q" + index, format));
            }

            return questions;
        }

        /// <summary>2番目、または2番目と4番目が正解の問題を作ります。</summary>
        private static QuestionData CreateQuestion(string id, QuestionFormat format)
        {
            bool isTrueFalse = format == QuestionFormat.TrueFalse;
            return new QuestionData
            {
                id = id,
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

        /// <summary>決めた値を順に返し、なくなった後は範囲内で最も大きい値を返します。</summary>
        private sealed class ScriptedRandomSource : IBattleRandomSource
        {
            private readonly Queue<int> _values;

            /// <summary>返す値を順番に指定します。</summary>
            public ScriptedRandomSource(params int[] values)
            {
                _values = new Queue<int>(values);
            }

            /// <summary>次の値を返します。</summary>
            public int Next(int maxExclusive)
            {
                return _values.Count > 0 ? _values.Dequeue() : maxExclusive - 1;
            }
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
