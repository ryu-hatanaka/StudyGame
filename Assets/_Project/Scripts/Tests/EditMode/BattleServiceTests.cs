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
            BattleBalanceConfig config = new BattleBalanceConfig(100, 100, 40, 15, 8);

            Assert.That(config.MaxQuestionCount, Is.EqualTo(8));
        }

        [Test]
        public void BattleBalanceConfig_RejectsMaximumQuestionCountAboveEight()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new BattleBalanceConfig(100, 100, 40, 15, 9));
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
            BattleService service = CreateService();
            BattleSession session = service.CreateSession(CreateQuestions(3));

            BattleAnswerResult answer = service.Answer(session, session.CurrentQuestion.correctIndex);
            BattleAnswerResult secondAnswer = service.Answer(session, session.CurrentQuestion.correctIndex);

            Assert.That(answer.Status, Is.EqualTo(BattleAnswerStatus.Correct));
            Assert.That(answer.EnemyHp, Is.EqualTo(60));
            Assert.That(answer.PlayerHp, Is.EqualTo(100));
            Assert.That(secondAnswer.Status, Is.EqualTo(BattleAnswerStatus.AlreadyAnswered));
            Assert.That(session.EnemyHp, Is.EqualTo(60));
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
            Assert.That(answer.PlayerHp, Is.EqualTo(85));
            Assert.That(session.AdvanceToNextQuestion(), Is.True);
        }

        [Test]
        public void Answer_EnemyDefeatWins()
        {
            BattleService service = CreateService();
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
            for (int i = 0; i < 7; i++)
            {
                QuestionData question = defeatSession.CurrentQuestion;
                defeatAnswer = service.Answer(defeatSession, (question.correctIndex + 1) % question.choices.Length);
                if (i < 6)
                {
                    defeatSession.AdvanceToNextQuestion();
                }
            }

            Assert.That(defeatAnswer.BattleResult.isVictory, Is.False);
            Assert.That(defeatAnswer.PlayerHp, Is.EqualTo(0));
        }

        [Test]
        public void Answer_QuestionExhaustionLosesWhenEnemyRemains()
        {
            BattleSession session = CreateService().CreateSession(CreateQuestions(1));
            QuestionData question = session.CurrentQuestion;

            BattleAnswerResult answer = session.SubmitAnswer((question.correctIndex + 1) % question.choices.Length);

            Assert.That(answer.BattleResult.isVictory, Is.False);
            Assert.That(answer.BattleResult.incorrectQuestionIds, Is.EqualTo(new[] { question.id }));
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

        private static BattleService CreateService()
        {
            return new BattleService(new SequenceRandomSource(0));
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
                choices = new[] { "A", "B", "C", "D" },
                correctIndex = correctIndex
            };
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
