using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using StudyRPG.Application;
using StudyRPG.Domain;
using StudyRPG.Infrastructure;

namespace StudyRPG.Tests.EditMode
{
    /// <summary>「はじめての案内」の記録と、案内と「あそび方」の文章を検証します。</summary>
    public sealed class GuideTests
    {
        private static readonly string[] GuideIds =
        {
            GuideService.HOME_ID,
            GuideService.BATTLE_ID,
            GuideService.PRACTICE_ID,
            GuideService.RANDOM_ID,
            GuideService.BADGES_ID
        };

        private string _testDirectory;

        /// <summary>本人の保存先とは別の、一時的な保存先を用意します。</summary>
        [SetUp]
        public void SetUp()
        {
            _testDirectory = Path.Combine(
                Path.GetTempPath(),
                "StudyRPG-GuideTests-" + Guid.NewGuid().ToString("N"));
        }

        /// <summary>テスト用の保存先を削除します。</summary>
        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_testDirectory))
            {
                Directory.Delete(_testDirectory, true);
            }
        }

        /// <summary>案内は種類ごとに一度だけ出て、保存して読み直しても見終えたままになることを確認します。</summary>
        [Test]
        public void MarkSeen_ShowsEachGuideOnlyOnceAfterReload()
        {
            GuideService service = new GuideService();
            SaveRepository repository = new SaveRepository(_testDirectory);
            SaveData saveData = repository.Load();
            foreach (string guideId in GuideIds)
            {
                Assert.That(service.ShouldShow(saveData, guideId), Is.True, guideId);
            }

            Assert.That(service.MarkSeen(saveData, GuideService.BATTLE_ID), Is.True);
            Assert.That(service.MarkSeen(saveData, GuideService.BATTLE_ID), Is.False);
            repository.Save(saveData);
            SaveData reloaded = repository.Load();

            Assert.That(reloaded.seenGuides, Is.EqualTo(new[] { GuideService.BATTLE_ID }));
            foreach (string guideId in GuideIds)
            {
                Assert.That(
                    service.ShouldShow(reloaded, guideId),
                    Is.EqualTo(guideId != GuideService.BATTLE_ID),
                    guideId);
            }
        }

        /// <summary>「もう一度見る」で、すべての案内が出る状態に戻り、ほかの記録は変わらないことを確認します。</summary>
        [Test]
        public void ClearSeen_ShowsAllGuidesAgainWithoutChangingProgress()
        {
            GuideService service = new GuideService();
            SaveData saveData = CreateDataWithAllGuidesSeen();
            saveData.player.level = 4;

            service.ClearSeen(saveData);

            Assert.That(saveData.player.level, Is.EqualTo(4));
            foreach (string guideId in GuideIds)
            {
                Assert.That(service.ShouldShow(saveData, guideId), Is.True, guideId);
            }
        }

        /// <summary>リセットで案内が初めから出て、「リセット前に戻す」で見終えた状態に戻ることを確認します。</summary>
        [Test]
        public void ResetProgress_ClearsGuidesAndRestoreBringsThemBack()
        {
            SaveRepository repository = new SaveRepository(_testDirectory);
            SaveData saveData = CreateDataWithAllGuidesSeen();
            repository.Save(saveData);

            SaveData reset = repository.ResetProgress(saveData, new DateTime(2026, 12, 29, 17, 0, 0));
            Assert.That(reset.seenGuides, Is.Empty);
            Assert.That(repository.Load().seenGuides, Is.Empty);

            SaveData restored = repository.RestoreLatestReset(reset);
            Assert.That(restored.seenGuides, Is.EqualTo(GuideIds));
            Assert.That(repository.Load().seenGuides, Is.EqualTo(GuideIds));
        }

        /// <summary>版2のセーブは記録をすべて保ったまま版3になり、元の内容の控えが残ることを確認します。</summary>
        [Test]
        public void Load_Version2_KeepsProgressAndShowsGuidesOnce()
        {
            const string JSON =
                "{\"schemaVersion\":2,\"player\":{\"level\":3,\"exp\":190}," +
                "\"questionHistories\":[{\"questionId\":\"q1\",\"correctCount\":2," +
                "\"incorrectCount\":1,\"lastAttemptUtc\":\"2026-12-28T10:00:00Z\"}]," +
                "\"subjectProgress\":[{\"subjectId\":\"s1\",\"answeredCount\":3,\"correctCount\":2}]," +
                "\"clearedUnits\":[{\"unitId\":\"u1\",\"clearedAtUtc\":\"2026-12-28T10:00:00Z\"}]," +
                "\"appliedResultIds\":[\"r1\"]," +
                "\"dailyProgress\":{\"lastStudyLocalDate\":\"2026-12-28\",\"streakDays\":5}," +
                "\"earnedBadges\":[{\"badgeId\":\"correct_10\",\"earnedAtUtc\":\"2026-12-28T10:00:00Z\"}]}";
            Directory.CreateDirectory(_testDirectory);
            SaveRepository repository = new SaveRepository(_testDirectory);
            File.WriteAllText(repository.SavePath, JSON);

            SaveData loaded = repository.Load();
            repository.Save(loaded);
            loaded = repository.Load();

            Assert.That(loaded.schemaVersion, Is.EqualTo(3));
            Assert.That(loaded.player.level, Is.EqualTo(3));
            Assert.That(loaded.player.exp, Is.EqualTo(190));
            Assert.That(loaded.questionHistories[0].correctCount, Is.EqualTo(2));
            Assert.That(loaded.questionHistories[0].incorrectCount, Is.EqualTo(1));
            Assert.That(loaded.subjectProgress[0].answeredCount, Is.EqualTo(3));
            Assert.That(loaded.clearedUnits[0].unitId, Is.EqualTo("u1"));
            Assert.That(loaded.appliedResultIds, Is.EqualTo(new[] { "r1" }));
            Assert.That(loaded.dailyProgress.streakDays, Is.EqualTo(5));
            Assert.That(loaded.earnedBadges[0].badgeId, Is.EqualTo("correct_10"));
            Assert.That(loaded.seenGuides, Is.Empty);
            Assert.That(
                File.ReadAllText(Path.Combine(_testDirectory, "save.v2.json")),
                Is.EqualTo(JSON));
        }

        /// <summary>空のIDが混ざった記録を、不正なセーブとして拒否することを確認します。</summary>
        [Test]
        public void ValidateCurrentSchema_RejectsBlankGuideId()
        {
            SaveData saveData = SaveData.CreateForNewUser();
            saveData.seenGuides = new[] { "" };
            Assert.Throws<InvalidSaveDataException>(
                () => SaveMigration.ValidateCurrentSchema(saveData));
        }

        /// <summary>案内は順に進み、最後の1枚、スキップ、最初の1枚での「戻る」で終わることを確認します。</summary>
        [Test]
        public void GuideRun_MovesAndFinishes()
        {
            GuidePage[] pages = { new GuidePage("1", "a"), new GuidePage("2", "b") };
            GuideRun run = new GuideRun(pages);
            run.MoveNext();
            Assert.That(run.CurrentPage.Title, Is.EqualTo("2"));
            Assert.That(run.IsLastPage, Is.True);
            run.MoveBack();
            Assert.That(run.CurrentPage.Title, Is.EqualTo("1"));
            Assert.That(run.IsFinished, Is.False);
            run.MoveNext();
            run.MoveNext();
            Assert.That(run.IsFinished, Is.True);

            GuideRun skipped = new GuideRun(pages);
            skipped.Skip();
            Assert.That(skipped.IsFinished, Is.True);

            GuideRun closed = new GuideRun(pages);
            closed.MoveBack();
            Assert.That(closed.IsFinished, Is.True);
            Assert.Throws<ArgumentException>(() => new GuideRun(new GuidePage[0]));
        }

        /// <summary>対戦の説明の数値が、固定の文章ではなく渡した設定値から作られることを確認します。</summary>
        [Test]
        public void BattleTexts_UseConfiguredValues()
        {
            BattleBalanceConfig config =
                new BattleBalanceConfig(91, 83, 37, 7, 29, 6, 4, 13, 175, 135, 17);
            string help = JoinTopics(GuideContent.CreateBattleTopics(config));
            string guide = JoinPages(GuideContent.CreateBattlePages(config));

            AssertContainsAll(
                help,
                "最大6問",
                "あなたが91、ライバルが83",
                "あなただけ正解: ライバルに37",
                "どちらも正解: ライバルに7",
                "ライバルだけ正解: あなたに29",
                "ダメージが4ずつ",
                "最大13まで",
                "1.75倍",
                "1.35倍",
                "あなたが17のダメージ");
            AssertContainsAll(
                guide,
                "ライバルのHPが37減ります",
                "あなたのHPが29減ります",
                "1.75倍",
                "1.35倍",
                "あなたのHPが17減ります");
            Assert.That(
                JoinPages(GuideContent.CreateRandomPages(config)),
                Does.Contain("最大6問"));
        }

        /// <summary>「あそび方」に書かれた効果が、標準の設定で実際に対戦したときの結果と一致することを確認します。</summary>
        [Test]
        public void HelpTexts_MatchActualBattle()
        {
            BattleBalanceConfig config = BattleBalanceConfig.Default;
            string help = JoinTopics(GuideContent.CreateAllTopics(config, 26));
            // 1問目はライバルが必ず外すまで作り直し、「自分だけ正解」のダメージを実際に測る。
            BattleAnswerResult answer = AnswerUntilRival(false, true, BattleTactic.None);
            Assert.That(help, Does.Contain("あなただけ正解: ライバルに" + answer.DamageToRival + "\n"));
            answer = AnswerUntilRival(true, true, BattleTactic.None);
            Assert.That(help, Does.Contain("どちらも正解: ライバルに" + answer.DamageToRival + "\n"));
            answer = AnswerUntilRival(true, false, BattleTactic.None);
            Assert.That(help, Does.Contain("ライバルだけ正解: あなたに" + answer.DamageToPlayer + "\n"));
            answer = AnswerUntilRival(false, false, BattleTactic.None);
            Assert.That(answer.DamageToRival + answer.DamageToPlayer, Is.EqualTo(0));
            answer = AnswerUntilRival(false, false, BattleTactic.Bold);
            Assert.That(help, Does.Contain("あなたが" + answer.DamageToPlayer + "のダメージ"));
            answer = AnswerUntilRival(true, false, BattleTactic.Guard);
            Assert.That(answer.DamageToRival + answer.DamageToPlayer, Is.EqualTo(0));
        }

        /// <summary>EXP、練習、復習、強さ、バッジの説明が、実際の処理と一致することを確認します。</summary>
        [Test]
        public void HelpTexts_MatchProgressRules()
        {
            BattleBalanceConfig config = BattleBalanceConfig.Default;
            string help = JoinTopics(GuideContent.CreateAllTopics(config, 26));
            long baseExp = ApplyBattle(0, false);
            long correctExp = ApplyBattle(1, false) - baseExp;
            long victoryExp = ApplyBattle(0, true) - baseExp;

            AssertContainsAll(
                help,
                "EXPが" + baseExp + "、正解1問ごとに" + correctExp,
                "勝つと、さらに" + victoryExp + "増えます",
                "正解1問につき" + ProgressService.PRACTICE_CORRECT_EXP,
                PracticeService.SHORT_QUESTION_COUNT + "問か全問",
                "最大" + ReviewService.MAX_REVIEW_QUESTION_COUNT + "問",
                "やさしい: 約" + config.GetRivalCorrectPercentage(RivalStrength.Easy, 2) + "%",
                "ふつう: 約" + config.GetRivalCorrectPercentage(RivalStrength.Normal, 2) + "%",
                "つよい: 約" + config.GetRivalCorrectPercentage(RivalStrength.Hard, 2) + "%",
                "全部で26個",
                "「対戦する」「ランダム出題」「復習戦」のすべてに効きます");
        }

        /// <summary>案内の枚数と、1枚が3文以内であることを確認します。</summary>
        [Test]
        public void GuidePages_AreShort()
        {
            IReadOnlyList<GuidePage> homePages = GuideContent.CreateHomePages(9, 270, 26);
            Assert.That(homePages.Count, Is.InRange(3, 4));
            AssertContainsAll(JoinPages(homePages), "9科目、270問", "26個");
            Assert.That(GuideContent.CreatePracticePages().Count, Is.EqualTo(1));
            Assert.That(GuideContent.CreateRandomPages(BattleBalanceConfig.Default).Count, Is.EqualTo(1));
            Assert.That(GuideContent.CreateBadgePages().Count, Is.EqualTo(1));

            List<GuidePage> allPages = new List<GuidePage>(homePages);
            allPages.AddRange(GuideContent.CreateBattlePages(BattleBalanceConfig.Default));
            allPages.AddRange(GuideContent.CreatePracticePages());
            allPages.AddRange(GuideContent.CreateRandomPages(BattleBalanceConfig.Default));
            allPages.AddRange(GuideContent.CreateBadgePages());
            foreach (GuidePage page in allPages)
            {
                Assert.That(page.Body.Split('。').Length - 1, Is.InRange(1, 3), page.Title);
            }
        }

        /// <summary>すべての案内を見終えた進捗を作ります。</summary>
        private static SaveData CreateDataWithAllGuidesSeen()
        {
            SaveData saveData = SaveData.CreateForNewUser();
            GuideService service = new GuideService();
            foreach (string guideId in GuideIds)
            {
                service.MarkSeen(saveData, guideId);
            }

            return saveData;
        }

        /// <summary>ライバルの正誤が指定どおりになる1問目を探し、指定した正誤と作戦で答えます。</summary>
        private static BattleAnswerResult AnswerUntilRival(
            bool isRivalCorrect,
            bool isCorrect,
            BattleTactic tactic)
        {
            QuestionData[] questions = { CreateQuestion("q1"), CreateQuestion("q2") };
            for (int attempt = 0; attempt < 1000; attempt++)
            {
                BattleSession session = new BattleService().CreateSession(questions);
                session.SelectTactic(tactic);
                BattleAnswerResult answer = session.SubmitAnswer(isCorrect ? 0 : 1);
                if (answer.IsRivalCorrect == isRivalCorrect)
                {
                    return answer;
                }
            }

            throw new InvalidOperationException("指定した正誤のライバルを作れませんでした。");
        }

        /// <summary>新しい進捗へ対戦結果を反映し、得たEXPを返します。</summary>
        private static long ApplyBattle(int correctCount, bool isVictory)
        {
            return new ProgressService().Apply(
                SaveData.CreateForNewUser(),
                new BattleResult
                {
                    resultId = Guid.NewGuid().ToString("N"),
                    correctCount = correctCount,
                    isVictory = isVictory,
                    battleMode = BattleMode.Random,
                    subjectAnswerSummaries = new SubjectAnswerSummary[0],
                    answeredQuestionIds = new string[0],
                    correctQuestionIds = new string[0],
                    incorrectQuestionIds = new string[0]
                },
                DateTime.UtcNow).GainedExp;
        }

        /// <summary>先頭の選択肢が正解の問題を作ります。</summary>
        private static QuestionData CreateQuestion(string id)
        {
            return new QuestionData
            {
                id = id,
                subjectId = "s1",
                unitId = "u1",
                questionText = id,
                choices = new[] { "a", "b", "c", "d", "e" },
                correctIndex = 0,
                explanation = "",
                difficulty = 2
            };
        }

        /// <summary>すべての語句が文章に含まれることを確認します。</summary>
        private static void AssertContainsAll(string text, params string[] expectedParts)
        {
            foreach (string part in expectedParts)
            {
                Assert.That(text, Does.Contain(part));
            }
        }

        /// <summary>項目の説明を1つの文章につなげます。</summary>
        private static string JoinTopics(IReadOnlyList<HelpTopic> topics)
        {
            string text = "";
            foreach (HelpTopic topic in topics)
            {
                text += topic.Title + "\n" + topic.Body + "\n";
            }

            return text;
        }

        /// <summary>案内の説明を1つの文章につなげます。</summary>
        private static string JoinPages(IReadOnlyList<GuidePage> pages)
        {
            string text = "";
            foreach (GuidePage page in pages)
            {
                text += page.Title + "\n" + page.Body + "\n";
            }

            return text;
        }
    }
}
