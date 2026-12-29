using System;
using System.Collections.Generic;
using NUnit.Framework;
using StudyRPG.Application;
using StudyRPG.Domain;

namespace StudyRPG.Tests.EditMode
{
    public sealed class BattleServiceTests
    {
        [Test]
        public void CreateSession_RejectsEmptyQuestionList()
        {
            BattleService service = CreateService();

            Assert.Throws<ArgumentException>(() => service.CreateSession(new QuestionData[0]));
        }

        [Test]
        public void BattleBalanceConfig_AllowsMaximumEightQuestions()
        {
            BattleBalanceConfig config = new BattleBalanceConfig(100, 100, 40, 10, 35, 8);

            Assert.That(config.MaxQuestionCount, Is.EqualTo(8));
        }

        [Test]
        public void BattleBalanceConfig_RejectsMaximumQuestionCountAboveEight()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new BattleBalanceConfig(100, 100, 40, 10, 35, 9));
        }

        [Test]
        public void CreateSession_LimitsToEightAndRemovesDuplicateIds()
        {
            List<QuestionData> questions = CreateQuestions(10);
            questions.Add(CreateQuestion("question-0", 0));
            BattleSession session = CreateService().CreateSession(questions);

            Assert.That(session.Questions.Count, Is.EqualTo(8));
            HashSet<string> ids = new HashSet<string>();
            for (int i = 0; i < session.Questions.Count; i++)
            {
                Assert.That(ids.Add(session.Questions[i].id), Is.True);
            }
        }

        [Test]
        public void Answer_CorrectChoiceDamagesEnemyAndRejectsSecondAnswer()
        {
            BattleService service = CreateServiceWithWrongRival();
            BattleSession session = service.CreateSession(CreateQuestions(3));

            BattleAnswerResult answer = service.Answer(session, session.CurrentQuestion.correctIndex);
            BattleAnswerResult secondAnswer = service.Answer(session, session.CurrentQuestion.correctIndex);

            Assert.That(answer.Status, Is.EqualTo(BattleAnswerStatus.Correct));
            Assert.That(answer.EnemyHp, Is.EqualTo(65));
            Assert.That(answer.PlayerHp, Is.EqualTo(100));
            Assert.That(secondAnswer.Status, Is.EqualTo(BattleAnswerStatus.AlreadyAnswered));
            Assert.That(session.EnemyHp, Is.EqualTo(65));
            Assert.That(session.AdvanceToNextQuestion(), Is.True);
        }

        [Test]
        public void Answer_IncorrectChoiceDamagesPlayerAndTracksQuestion()
        {
            BattleService service = CreateService();
            BattleSession session = service.CreateSession(CreateQuestions(2));
            QuestionData currentQuestion = session.CurrentQuestion;

            BattleAnswerResult answer = service.Answer(session, (currentQuestion.correctIndex + 1) % currentQuestion.choices.Length);

            Assert.That(answer.Status, Is.EqualTo(BattleAnswerStatus.Incorrect));
            Assert.That(answer.EnemyHp, Is.EqualTo(100));
            Assert.That(answer.PlayerHp, Is.EqualTo(68));
            Assert.That(session.AdvanceToNextQuestion(), Is.True);
        }

        [Test]
        public void Answer_EnemyDefeatWins()
        {
            BattleService service = CreateServiceWithWrongRival();
            BattleSession victorySession = service.CreateSession(CreateQuestions(3));
            BattleAnswerResult victoryAnswer = null;
            for (int i = 0; i < 3; i++)
            {
                victoryAnswer = service.Answer(victorySession, victorySession.CurrentQuestion.correctIndex);
                if (i < 2)
                {
                    victorySession.AdvanceToNextQuestion();
                }
            }

            Assert.That(victoryAnswer.BattleResult.isVictory, Is.True);
            Assert.That(victoryAnswer.BattleResult.correctCount, Is.EqualTo(3));
        }

        [Test]
        public void Answer_PlayerDefeatLoses()
        {
            BattleService service = CreateService();
            BattleSession defeatSession = service.CreateSession(CreateQuestions(8));
            BattleAnswerResult defeatAnswer = null;
            for (int i = 0; i < 3; i++)
            {
                QuestionData question = defeatSession.CurrentQuestion;
                defeatAnswer = service.Answer(defeatSession, (question.correctIndex + 1) % question.choices.Length);
                if (i < 2)
                {
                    defeatSession.AdvanceToNextQuestion();
                }
            }

            Assert.That(defeatAnswer.BattleResult.isVictory, Is.False);
            Assert.That(defeatAnswer.PlayerHp, Is.EqualTo(0));
        }

        [Test]
        public void Answer_QuestionExhaustionLosesWhenRivalHasMoreHp()
        {
            BattleSession session = CreateService().CreateSession(CreateQuestions(1));
            QuestionData question = session.CurrentQuestion;

            BattleAnswerResult answer = session.SubmitAnswer((question.correctIndex + 1) % question.choices.Length);

            Assert.That(answer.BattleResult.isVictory, Is.False);
            Assert.That(answer.BattleResult.incorrectQuestionIds, Is.EqualTo(new[] { question.id }));
        }

        /// <summary>5番目の選択肢が正解の問題を正しく判定し、6番目は無効として拒否することを確認します。</summary>
        [Test]
        public void Answer_AcceptsFifthChoiceAndRejectsSixth()
        {
            BattleSession session = CreateService().CreateSession(
                new List<QuestionData> { CreateQuestion("question-fifth", 4) });

            BattleAnswerResult outOfRange =
                session.SubmitAnswer(QuestionCsvSchema.CHOICE_COUNT);
            BattleAnswerResult answer = session.SubmitAnswer(4);

            Assert.That(outOfRange.Status, Is.EqualTo(BattleAnswerStatus.InvalidChoice));
            Assert.That(answer.Status, Is.EqualTo(BattleAnswerStatus.Correct));
        }

        [Test]
        public void Answer_InvalidChoiceDoesNotChangeSession()
        {
            BattleSession session = CreateService().CreateSession(CreateQuestions(2));

            BattleAnswerResult answer = session.SubmitAnswer(-1);

            Assert.That(answer.Status, Is.EqualTo(BattleAnswerStatus.InvalidChoice));
            Assert.That(session.PlayerHp, Is.EqualTo(100));
            Assert.That(session.EnemyHp, Is.EqualTo(100));
            Assert.That(session.IsFinished, Is.False);
        }

        [Test]
        public void CreateSession_UsesInjectedRandomSource()
        {
            SequenceRandomSource randomSource = new SequenceRandomSource(0);
            BattleSession session = new BattleService(randomSource).CreateSession(CreateQuestions(3));

            Assert.That(session.Questions[0].id, Is.EqualTo("question-1"));
            Assert.That(session.Questions[1].id, Is.EqualTo("question-2"));
            Assert.That(session.Questions[2].id, Is.EqualTo("question-0"));
        }

        [Test]
        public void CreateSession_ReviewPreservesProvidedOrder()
        {
            List<QuestionData> questions = new List<QuestionData>
            {
                CreateQuestion("question-2", 0),
                CreateQuestion("question-0", 0),
                CreateQuestion("question-1", 0)
            };

            BattleSession session = CreateService().CreateSession(questions, BattleMode.Review);

            Assert.That(session.Questions[0].id, Is.EqualTo("question-2"));
            Assert.That(session.Questions[1].id, Is.EqualTo("question-0"));
            Assert.That(session.Questions[2].id, Is.EqualTo("question-1"));
        }

        /// <summary>ライバルも全問正解した場合を含め、1～8問のどの戦闘でも全問正解なら必ず勝つことを確認します。</summary>
        [Test]
        public void Answer_AllCorrectAlwaysWins(
            [Values(1, 2, 3, 4, 5, 6, 7, 8)] int questionCount,
            [Values(BattleMode.Normal, BattleMode.Review, BattleMode.Random)] BattleMode mode,
            [Values(RivalStrength.Easy, RivalStrength.Normal, RivalStrength.Hard)]
            RivalStrength strength)
        {
            List<IBattleRandomSource> randomSources = new List<IBattleRandomSource>
            {
                new SequenceRandomSource(0),
                new SequenceRandomSource(99)
            };
            for (int seed = 0; seed < 50; seed++)
            {
                randomSources.Add(new SeededRandomSource(seed));
            }

            for (int sourceIndex = 0; sourceIndex < randomSources.Count; sourceIndex++)
            {
                BattleSession session = new BattleService(randomSources[sourceIndex]).CreateSession(
                    CreateQuestions(questionCount),
                    mode,
                    strength);
                Assert.That(session.EnemyHp, Is.EqualTo(100));

                // 作戦なし、まもりを先に使う、強気、必殺技、作戦を毎問変える場合をすべて含める。
                for (int i = 0; i < questionCount && !session.IsFinished; i++)
                {
                    int policy = sourceIndex % 5;
                    session.SelectTactic((BattleTactic)(policy == 0
                        ? 0
                        : policy == 4
                            ? (i + sourceIndex / 5) % 4
                            : policy));
                    session.SubmitAnswer(session.CurrentQuestion.correctIndex);
                    session.AdvanceToNextQuestion();
                }

                Assert.That(session.Result.isVictory, Is.True);
                Assert.That(session.PlayerHp, Is.EqualTo(100));
            }
        }

        /// <summary>自分とライバルの正誤4通りで、ダメージとHPが仕様どおりになることを確認します。</summary>
        [TestCase(true, false, 35, 0)]
        [TestCase(true, true, 5, 0)]
        [TestCase(false, true, 0, 32)]
        [TestCase(false, false, 0, 0)]
        public void Answer_DamageDependsOnBothAnswers(
            bool isPlayerCorrect,
            bool isRivalCorrect,
            int expectedDamageToRival,
            int expectedDamageToPlayer)
        {
            BattleService service = isRivalCorrect ? CreateService() : CreateServiceWithWrongRival();
            BattleSession session = service.CreateSession(CreateQuestions(2));

            BattleAnswerResult answer = session.SubmitAnswer(isPlayerCorrect ? 0 : 1);

            Assert.That(answer.IsRivalCorrect, Is.EqualTo(isRivalCorrect));
            Assert.That(answer.RivalChoices.First == 0, Is.EqualTo(isRivalCorrect));
            Assert.That(answer.DamageToRival, Is.EqualTo(expectedDamageToRival));
            Assert.That(answer.DamageToPlayer, Is.EqualTo(expectedDamageToPlayer));
            Assert.That(session.EnemyHp, Is.EqualTo(100 - expectedDamageToRival));
            Assert.That(session.PlayerHp, Is.EqualTo(100 - expectedDamageToPlayer));
        }

        /// <summary>問題が尽きたとき、残りHPの多い方が勝つことを確認します。</summary>
        [Test]
        public void Answer_QuestionExhaustionWinsWhenPlayerHasMoreHp()
        {
            // 1問目はライバルが不正解、2問目はライバルだけが正解する。
            BattleSession session = CreateScriptedSession(
                BattleBalanceConfig.Default, 2, 99, 0, 0);

            Answer(session, true, false);

            Assert.That(session.PlayerHp, Is.EqualTo(68));
            Assert.That(session.EnemyHp, Is.EqualTo(65));
            Assert.That(session.Result.isVictory, Is.True);
        }

        /// <summary>HPも正解数も同じなら引き分けとし、勝利にしないことを確認します。</summary>
        [Test]
        public void Answer_EqualHpAndCorrectCountIsDraw()
        {
            BattleSession session =
                CreateServiceWithWrongRival().CreateSession(CreateQuestions(1));

            BattleResult result = session.SubmitAnswer(1).BattleResult;

            Assert.That(result.isDraw, Is.True);
            Assert.That(result.isVictory, Is.False);
        }

        /// <summary>HPが同じなら正解数の多い方を勝ちとすることを確認します。</summary>
        [Test]
        public void Answer_EqualHpIsDecidedByCorrectCount()
        {
            BattleBalanceConfig winConfig = new BattleBalanceConfig(100, 100, 10, 10, 20, 8, comboBonusStep: 0);
            BattleSession win = CreateScriptedSession(winConfig, 3, 99, 0, 99, 0, 0);
            Answer(win, true, true, false);
            Assert.That(win.PlayerHp, Is.EqualTo(win.EnemyHp));
            Assert.That(win.Result.correctCount, Is.EqualTo(2));
            Assert.That(win.Result.rivalCorrectCount, Is.EqualTo(1));
            Assert.That(win.Result.isVictory, Is.True);

            BattleBalanceConfig loseConfig = new BattleBalanceConfig(100, 100, 40, 20, 20, 8, comboBonusStep: 0);
            BattleSession lose = CreateScriptedSession(loseConfig, 2, 0, 0);
            Answer(lose, true, false);
            Assert.That(lose.PlayerHp, Is.EqualTo(lose.EnemyHp));
            Assert.That(lose.Result.isVictory, Is.False);
            Assert.That(lose.Result.isDraw, Is.False);
        }

        /// <summary>自分の回答が違っても、ライバルの回答が変わらないことを確認します。</summary>
        [Test]
        public void CreateSession_RivalAnswersDoNotDependOnPlayerAnswers()
        {
            List<int> first = CollectRivalChoices(0);
            List<int> second = CollectRivalChoices(1);
            int count = Math.Min(first.Count, second.Count);

            Assert.That(count, Is.GreaterThan(1));
            Assert.That(first.GetRange(0, count), Is.EqualTo(second.GetRange(0, count)));
        }

        /// <summary>ライバルが間違えるときは、誤答4つのどれかを選ぶことを確認します。</summary>
        [Test]
        public void CreateSession_WrongRivalChoosesOneOfFourWrongAnswers(
            [Values(0, 1, 2, 3, 4)] int correctIndex)
        {
            HashSet<int> choices = new HashSet<int>();
            for (int draw = 0; draw < 4; draw++)
            {
                BattleSession session = new BattleService(
                    new ScriptedRandomSource(99, draw)).CreateSession(
                    new List<QuestionData> { CreateQuestion("question", correctIndex) },
                    BattleMode.Review,
                    RivalStrength.Hard);
                choices.Add(session.SubmitAnswer(correctIndex).RivalChoices.First);
            }

            Assert.That(choices.Count, Is.EqualTo(4));
            Assert.That(choices.Contains(correctIndex), Is.False);
        }

        /// <summary>強さと難易度ごとの正解率と、下限を確認します。難易度0は指定なしを表します。</summary>
        [TestCase(RivalStrength.Easy, 2, 40)]
        [TestCase(RivalStrength.Normal, 2, 60)]
        [TestCase(RivalStrength.Hard, 2, 80)]
        [TestCase(RivalStrength.Easy, 1, 50)]
        [TestCase(RivalStrength.Hard, 1, 90)]
        [TestCase(RivalStrength.Normal, 3, 50)]
        [TestCase(RivalStrength.Normal, 0, 60)]
        [TestCase(RivalStrength.Easy, 9, 10)]
        public void BattleBalanceConfig_RivalCorrectPercentage(
            RivalStrength strength,
            int difficulty,
            int expected)
        {
            Assert.That(
                BattleBalanceConfig.Default.GetRivalCorrectPercentage(strength, difficulty),
                Is.EqualTo(expected));
        }

        /// <summary>多数回の出題で、ライバルの正答率が設定値に近いことを確認します。</summary>
        [TestCase(RivalStrength.Easy, 0.4)]
        [TestCase(RivalStrength.Normal, 0.6)]
        [TestCase(RivalStrength.Hard, 0.8)]
        public void CreateSession_RivalCorrectRateMatchesStrength(
            RivalStrength strength,
            double expectedRate)
        {
            const int BATTLE_COUNT = 10000;
            BattleService service = new BattleService(new SeededRandomSource(1));
            List<QuestionData> questions = CreateQuestions(1);
            int correctCount = 0;
            for (int i = 0; i < BATTLE_COUNT; i++)
            {
                BattleSession session =
                    service.CreateSession(questions, BattleMode.Normal, strength);
                correctCount += session.SubmitAnswer(0).IsRivalCorrect ? 1 : 0;
            }

            Assert.That((double)correctCount / BATTLE_COUNT, Is.EqualTo(expectedRate).Within(0.02));
        }

        /// <summary>全問正解で必ず勝てる条件を崩す、自分より多いライバルのHPを拒否することを確認します。</summary>
        [Test]
        public void BattleBalanceConfig_RejectsRivalHpAbovePlayerHp()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new BattleBalanceConfig(100, 101, 40, 10, 35, 8));
        }

        /// <summary>1問の戦闘でまもりを使っても、全問正解なら勝つことを確認します。</summary>
        [Test]
        public void Answer_AllCorrectWithGuardOnSingleQuestionWins()
        {
            BattleSession session = CreateService().CreateSession(CreateQuestions(1));
            session.SelectTactic(BattleTactic.Guard);

            BattleAnswerResult answer = session.SubmitAnswer(0);

            Assert.That(answer.DamageToRival, Is.Zero);
            Assert.That(session.EnemyHp, Is.EqualTo(session.PlayerHp));
            Assert.That(answer.BattleResult.isVictory, Is.True);
        }

        /// <summary>連続正解でダメージが5ずつ、最大10まで増え、不正解で元へ戻ることを確認します。</summary>
        [Test]
        public void Answer_ComboAddsDamageAndResetsOnMistake()
        {
            BattleSession session = CreateService().CreateSession(CreateQuestions(8));
            bool[] answers = { true, true, true, true, false, true };
            int[] expected = { 5, 10, 15, 15, 0, 5 };
            for (int i = 0; i < answers.Length; i++)
            {
                BattleAnswerResult answer = session.SubmitAnswer(answers[i] ? 0 : 1);
                Assert.That(answer.DamageToRival, Is.EqualTo(expected[i]));
                session.AdvanceToNextQuestion();
            }

            Assert.That(session.ComboCount, Is.EqualTo(1));
        }

        /// <summary>ライバルにも同じ条件でコンボと必殺技が付き、必殺技を使う問題の前に予告されることを確認します。</summary>
        [Test]
        public void Answer_RivalUsesComboAndSpecialAfterForecast()
        {
            BattleSession session = CreateService().CreateSession(CreateQuestions(8));
            Answer(session, true, true);
            Assert.That(session.IsRivalSpecialComing, Is.False);
            Answer(session, true);
            Assert.That(session.IsRivalSpecialComing, Is.True);

            BattleAnswerResult answer = session.SubmitAnswer(1);

            // (32 + コンボ10) の1.5倍。
            Assert.That(answer.IsRivalSpecialUsed, Is.True);
            Assert.That(answer.DamageToPlayer, Is.EqualTo(63));
            Assert.That(session.RivalSpecialGauge, Is.Zero);
        }

        /// <summary>ライバルが必殺技を外してもゲージを使い切り、予告が正誤を表さないことを確認します。</summary>
        [Test]
        public void Answer_RivalSpecialForecastDoesNotRevealCorrectness(
            [Values(true, false)] bool isRivalCorrect)
        {
            // 3問続けて正解した後、4問目だけ正誤を変える。
            int[] values = isRivalCorrect
                ? new[] { 0, 0, 0, 0 }
                : new[] { 0, 0, 0, 99, 0 };
            BattleSession session = CreateScriptedSession(BattleBalanceConfig.Default, 4, values);
            Answer(session, true, true, true);

            Assert.That(session.IsRivalSpecialComing, Is.True);
            BattleAnswerResult answer = session.SubmitAnswer(1);
            Assert.That(answer.IsRivalCorrect, Is.EqualTo(isRivalCorrect));
            Assert.That(answer.DamageToPlayer, Is.EqualTo(isRivalCorrect ? 63 : 0));
            Assert.That(session.RivalSpecialGauge, Is.Zero);
        }

        /// <summary>必殺技はゲージが3たまるまで選べず、正誤にかかわらずゲージを使い切ることを確認します。</summary>
        [TestCase(true, 22)]
        [TestCase(false, 0)]
        public void Answer_SpecialNeedsFullGaugeAndConsumesIt(bool isCorrect, int expectedDamage)
        {
            BattleSession session = CreateService().CreateSession(CreateQuestions(8));
            Answer(session, true, true);
            Assert.That(session.SelectTactic(BattleTactic.Special), Is.False);
            Answer(session, true);
            Assert.That(session.SelectTactic(BattleTactic.Special), Is.True);

            BattleAnswerResult answer = session.SubmitAnswer(isCorrect ? 0 : 1);

            // (5 + コンボ10) の1.5倍を切り捨てる。
            Assert.That(answer.DamageToRival, Is.EqualTo(expectedDamage));
            Assert.That(session.SpecialGauge, Is.Zero);
        }

        /// <summary>まもりは与えるダメージも受けるダメージも0にし、1戦に1回だけ使えることを確認します。</summary>
        [Test]
        public void Answer_GuardRemovesBothDamagesOnce([Values(true, false)] bool isCorrect)
        {
            BattleSession session = CreateService().CreateSession(CreateQuestions(8));
            Assert.That(session.SelectTactic(BattleTactic.Guard), Is.True);

            BattleAnswerResult answer = session.SubmitAnswer(isCorrect ? 0 : 1);
            session.AdvanceToNextQuestion();

            Assert.That(answer.DamageToRival, Is.Zero);
            Assert.That(answer.DamageToPlayer, Is.Zero);
            Assert.That(session.SelectTactic(BattleTactic.Guard), Is.False);
            Assert.That(session.Tactic, Is.EqualTo(BattleTactic.None));
        }

        /// <summary>強気は与えるダメージも受けるダメージも1.25倍にし、両者不正解なら自分に15となることを確認します。</summary>
        [TestCase(true, false, 43, 0)]
        [TestCase(true, true, 6, 0)]
        [TestCase(false, true, 0, 40)]
        [TestCase(false, false, 0, 15)]
        public void Answer_BoldRaisesBothRisks(
            bool isPlayerCorrect,
            bool isRivalCorrect,
            int expectedDamageToRival,
            int expectedDamageToPlayer)
        {
            BattleService service = isRivalCorrect ? CreateService() : CreateServiceWithWrongRival();
            BattleSession session = service.CreateSession(CreateQuestions(8));
            session.SelectTactic(BattleTactic.Bold);

            BattleAnswerResult answer = session.SubmitAnswer(isPlayerCorrect ? 0 : 1);

            Assert.That(answer.DamageToRival, Is.EqualTo(expectedDamageToRival));
            Assert.That(answer.DamageToPlayer, Is.EqualTo(expectedDamageToPlayer));
        }

        /// <summary>強気は2回までで、選び直しや取り消しでは減らず、作戦は同時に1つだけであることを確認します。</summary>
        [Test]
        public void SelectTactic_KeepsOneTacticAndConsumesOnlyOnAnswer()
        {
            BattleSession session = CreateServiceWithWrongRival().CreateSession(CreateQuestions(8));
            session.SelectTactic(BattleTactic.Bold);
            session.SelectTactic(BattleTactic.Guard);
            Assert.That(session.Tactic, Is.EqualTo(BattleTactic.Guard));
            session.SelectTactic(BattleTactic.None);
            Assert.That(session.RemainingBoldCount, Is.EqualTo(2));
            Assert.That(session.RemainingGuardCount, Is.EqualTo(1));

            for (int i = 0; i < 2; i++)
            {
                Assert.That(session.SelectTactic(BattleTactic.Bold), Is.True);
                session.SubmitAnswer(1);
                Assert.That(session.SelectTactic(BattleTactic.Guard), Is.False);
                session.AdvanceToNextQuestion();
            }

            Assert.That(session.SelectTactic(BattleTactic.Bold), Is.False);
            Assert.That(session.RemainingBoldCount, Is.Zero);
            Assert.That(session.RemainingGuardCount, Is.EqualTo(1));
        }

        /// <summary>全科目のランダム出題は、重複なく8問を、すべて違う科目から選ぶことを確認します。</summary>
        [Test]
        public void CreateSession_RandomSpreadsSubjectsWithoutDuplicates()
        {
            List<QuestionData> questions = CreateSubjectQuestions(9, 30);
            for (int seed = 0; seed < 100; seed++)
            {
                BattleSession session = new BattleService(new SeededRandomSource(seed)).CreateSession(
                    questions,
                    BattleMode.Random);

                HashSet<string> ids = new HashSet<string>();
                HashSet<string> subjects = new HashSet<string>();
                for (int i = 0; i < session.Questions.Count; i++)
                {
                    ids.Add(session.Questions[i].id);
                    subjects.Add(session.Questions[i].subjectId);
                }

                Assert.That(ids.Count, Is.EqualTo(8));
                Assert.That(subjects.Count, Is.EqualTo(8));
            }
        }

        /// <summary>科目が3つしかない場合も、各科目の問題数の差が1問以内になることを確認します。</summary>
        [Test]
        public void CreateSession_RandomBalancesFewSubjects()
        {
            BattleSession session = new BattleService(new SeededRandomSource(3)).CreateSession(
                CreateSubjectQuestions(3, 10),
                BattleMode.Random);
            Dictionary<string, int> counts = new Dictionary<string, int>();
            for (int i = 0; i < session.Questions.Count; i++)
            {
                int count;
                counts.TryGetValue(session.Questions[i].subjectId, out count);
                counts[session.Questions[i].subjectId] = count + 1;
            }

            Assert.That(counts.Count, Is.EqualTo(3));
            Assert.That(counts.Values, Is.All.InRange(2, 3));
        }

        /// <summary>1科目のランダム出題が単元をまたぎ、始めるたびに問題が変わることを確認します。</summary>
        [Test]
        public void CreateSession_RandomSingleSubjectCrossesUnitsAndChanges()
        {
            List<QuestionData> questions = CreateSubjectQuestions(1, 30);
            BattleService service = new BattleService(new SeededRandomSource(5));
            HashSet<string> selections = new HashSet<string>();
            HashSet<string> units = new HashSet<string>();
            for (int i = 0; i < 20; i++)
            {
                BattleSession session = service.CreateSession(questions, BattleMode.Random);
                List<string> ids = new List<string>();
                for (int index = 0; index < session.Questions.Count; index++)
                {
                    ids.Add(session.Questions[index].id);
                    units.Add(session.Questions[index].unitId);
                }

                Assert.That(ids.Count, Is.EqualTo(8));
                selections.Add(string.Join(",", ids));
            }

            Assert.That(selections.Count, Is.EqualTo(20));
            Assert.That(units.Count, Is.EqualTo(3));
        }

        /// <summary>復習戦の結果を各問題が属する科目別に集計します。</summary>
        [Test]
        public void Answer_TracksSubjectSummariesForMixedReviewQuestions()
        {
            List<QuestionData> questions = new List<QuestionData>
            {
                new QuestionData
                {
                    id = "question-a",
                    subjectId = "subject-a",
                    choices = new[] { "A", "B" },
                    correctIndex = 0
                },
                new QuestionData
                {
                    id = "question-b",
                    subjectId = "subject-b",
                    choices = new[] { "A", "B" },
                    correctIndex = 0
                }
            };
            BattleSession session =
                CreateService().CreateSession(questions, BattleMode.Review);

            session.SubmitAnswer(0);
            session.AdvanceToNextQuestion();
            BattleResult result = session.SubmitAnswer(1).BattleResult;

            Assert.That(result.subjectAnswerSummaries.Length, Is.EqualTo(2));
            Assert.That(result.subjectAnswerSummaries[0].subjectId, Is.EqualTo("subject-a"));
            Assert.That(result.subjectAnswerSummaries[0].answeredCount, Is.EqualTo(1));
            Assert.That(result.subjectAnswerSummaries[0].correctCount, Is.EqualTo(1));
            Assert.That(result.subjectAnswerSummaries[1].subjectId, Is.EqualTo("subject-b"));
            Assert.That(result.subjectAnswerSummaries[1].answeredCount, Is.EqualTo(1));
            Assert.That(result.subjectAnswerSummaries[1].correctCount, Is.Zero);
        }

        /// <summary>ライバルが必ず正解するバトルサービスを作成します。</summary>
        private static BattleService CreateService()
        {
            return new BattleService(new SequenceRandomSource(0));
        }

        /// <summary>ライバルが必ず間違えるバトルサービスを作成します。</summary>
        private static BattleService CreateServiceWithWrongRival()
        {
            return new BattleService(new SequenceRandomSource(99));
        }

        /// <summary>指定した乱数の並びでライバルの正誤を決めた復習戦を作成します。</summary>
        private static BattleSession CreateScriptedSession(
            BattleBalanceConfig config,
            int questionCount,
            params int[] randomValues)
        {
            return new BattleService(new ScriptedRandomSource(randomValues), config).CreateSession(
                CreateQuestions(questionCount),
                BattleMode.Review);
        }

        /// <summary>指定した正誤の順に回答します。</summary>
        private static void Answer(BattleSession session, params bool[] correctAnswers)
        {
            for (int i = 0; i < correctAnswers.Length; i++)
            {
                session.SubmitAnswer(correctAnswers[i] ? 0 : 1);
                session.AdvanceToNextQuestion();
            }
        }

        /// <summary>毎回同じ番号を選び、終了までのライバルの回答を集めます。</summary>
        private static List<int> CollectRivalChoices(int playerChoiceIndex)
        {
            BattleSession session = new BattleService(new SeededRandomSource(7)).CreateSession(
                CreateQuestions(8));
            List<int> choices = new List<int>();
            for (int i = 0; i < 8 && !session.IsFinished; i++)
            {
                choices.Add(session.SubmitAnswer(playerChoiceIndex).RivalChoices.First);
                session.AdvanceToNextQuestion();
            }

            return choices;
        }

        /// <summary>指定した科目数と、3単元に分かれた科目ごとの問題数で問題を作成します。</summary>
        private static List<QuestionData> CreateSubjectQuestions(int subjectCount, int questionCount)
        {
            List<QuestionData> questions = new List<QuestionData>();
            for (int subject = 0; subject < subjectCount; subject++)
            {
                for (int i = 0; i < questionCount; i++)
                {
                    QuestionData question = CreateQuestion("question-" + subject + "-" + i, 0);
                    question.subjectId = "subject-" + subject;
                    question.unitId = "unit-" + subject + "-" + i % 3;
                    questions.Add(question);
                }
            }

            return questions;
        }

        private static List<QuestionData> CreateQuestions(int count)
        {
            List<QuestionData> questions = new List<QuestionData>();
            for (int i = 0; i < count; i++)
            {
                questions.Add(CreateQuestion("question-" + i, 0));
            }

            return questions;
        }

        private static QuestionData CreateQuestion(string id, int correctIndex)
        {
            return new QuestionData
            {
                id = id,
                choices = new[] { "A", "B", "C", "D", "E" },
                correctIndex = correctIndex
            };
        }

        /// <summary>指定した値を順番に返す乱数源です。</summary>
        private sealed class ScriptedRandomSource : IBattleRandomSource
        {
            private readonly Queue<int> _values;

            public ScriptedRandomSource(params int[] values)
            {
                _values = new Queue<int>(values);
            }

            public int Next(int maxExclusive)
            {
                return _values.Dequeue();
            }
        }

        /// <summary>種を固定し、毎回同じ並びを返す乱数源です。</summary>
        private sealed class SeededRandomSource : IBattleRandomSource
        {
            private readonly Random _random;

            public SeededRandomSource(int seed)
            {
                _random = new Random(seed);
            }

            public int Next(int maxExclusive)
            {
                return _random.Next(maxExclusive);
            }
        }

        private sealed class SequenceRandomSource : IBattleRandomSource
        {
            private readonly int _value;

            public SequenceRandomSource(int value)
            {
                _value = value;
            }

            public int Next(int maxExclusive)
            {
                return Math.Min(_value, maxExclusive - 1);
            }
        }
    }
}
