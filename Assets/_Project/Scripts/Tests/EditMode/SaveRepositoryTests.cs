using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using StudyRPG.Domain;
using StudyRPG.Infrastructure;
using UnityEngine;
using UnityEngine.TestTools;

namespace StudyRPG.Tests.EditMode
{
    /// <summary>セーブの作成、読書き、移行、復元に関する回帰テストです。</summary>
    public sealed class SaveRepositoryTests
    {
        private string _testDirectory;

        /// <summary>各テスト専用の一時ディレクトリを設定します。</summary>
        [SetUp]
        public void SetUp()
        {
            _testDirectory = Path.Combine(
                Path.GetTempPath(),
                "StudyRPG-SaveTests-" + Guid.NewGuid().ToString("N"));
        }

        /// <summary>テスト終了後に専用ディレクトリを削除します。</summary>
        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_testDirectory))
            {
                Directory.Delete(_testDirectory, true);
            }
        }

        /// <summary>初回読み込みで初期セーブが作成され、再読込できることを確認します。</summary>
        [Test]
        public void Load_NewDirectory_CreatesInitialSaveAndReloads()
        {
            SaveRepository repository = new SaveRepository(_testDirectory);

            SaveData initial = repository.Load();
            SaveData reloaded = repository.Load();

            Assert.That(initial.schemaVersion, Is.EqualTo(SaveData.CURRENT_SCHEMA_VERSION));
            Assert.That(initial.player.level, Is.EqualTo(1));
            Assert.That(initial.player.exp, Is.EqualTo(0));
            Assert.That(File.Exists(repository.SavePath), Is.True);
            Assert.That(reloaded.player.level, Is.EqualTo(initial.player.level));
            Assert.That(reloaded.player.exp, Is.EqualTo(initial.player.exp));
        }

        /// <summary>進捗モデルがJSON保存後に同じ値で読み戻されることを確認します。</summary>
        [Test]
        public void Save_RoundTripsProgressValues()
        {
            SaveRepository repository = new SaveRepository(_testDirectory);
            SaveData data = SaveData.CreateForNewUser();
            data.player.level = 4;
            data.player.exp = 125;
            data.questionHistories = new[]
            {
                new QuestionHistory
                {
                    questionId = "q001",
                    correctCount = 3,
                    incorrectCount = 1,
                    lastAttemptUtc = "2026-11-30T07:00:00Z"
                }
            };
            data.subjectProgress = new[]
            {
                new SubjectProgress
                {
                    subjectId = "childcare_principles",
                    answeredCount = 4,
                    correctCount = 3
                }
            };
            data.clearedUnits = new[]
            {
                new ClearedUnitProgress
                {
                    unitId = "cp_unit01",
                    clearedAtUtc = "2026-11-30T07:10:00Z"
                }
            };
            data.dailyProgress.lastStudyLocalDate = "2026-11-30";
            data.dailyProgress.streakDays = 2;

            repository.Save(data);
            SaveData reloaded = repository.Load();

            Assert.That(reloaded.player.level, Is.EqualTo(4));
            Assert.That(reloaded.player.exp, Is.EqualTo(125));
            Assert.That(reloaded.questionHistories[0].questionId, Is.EqualTo("q001"));
            Assert.That(reloaded.subjectProgress[0].correctCount, Is.EqualTo(3));
            Assert.That(reloaded.clearedUnits[0].unitId, Is.EqualTo("cp_unit01"));
            Assert.That(reloaded.dailyProgress.lastStudyLocalDate, Is.EqualTo("2026-11-30"));
            Assert.That(reloaded.dailyProgress.streakDays, Is.EqualTo(2));
        }

        /// <summary>破損JSONが空セーブとして扱われず明示的な例外になることを確認します。</summary>
        [Test]
        public void Load_CorruptJson_ThrowsInvalidSaveDataException()
        {
            SaveRepository repository = new SaveRepository(_testDirectory);
            Directory.CreateDirectory(_testDirectory);
            File.WriteAllText(repository.SavePath, "{ broken json");

            ExpectSaveReadFailureLog();
            Assert.Throws<InvalidSaveDataException>(() => repository.Load());
        }

        /// <summary>ルートschemaVersionが欠落したデータを拒否することを確認します。</summary>
        [Test]
        public void Load_MissingRootSchemaVersion_ThrowsInvalidSaveDataException()
        {
            SaveRepository repository = new SaveRepository(_testDirectory);
            Directory.CreateDirectory(_testDirectory);
            File.WriteAllText(repository.SavePath, "{}");

            ExpectSaveReadFailureLog();
            Assert.Throws<InvalidSaveDataException>(() => repository.Load());
        }

        /// <summary>エスケープされたルートキーをschemaVersionとして読み取れることを確認します。</summary>
        [Test]
        public void Load_EscapedRootSchemaVersionKey_ReadsSave()
        {
            SaveRepository repository = new SaveRepository(_testDirectory);
            Directory.CreateDirectory(_testDirectory);
            File.WriteAllText(
                repository.SavePath,
                "{\"schema\\u0056ersion\":1,\"player\":{\"level\":1,\"exp\":0}," +
                "\"questionHistories\":[],\"subjectProgress\":[],\"clearedUnits\":[]," +
                "\"dailyProgress\":{}}");

            SaveData loaded = repository.Load();

            Assert.That(loaded.schemaVersion, Is.EqualTo(SaveData.CURRENT_SCHEMA_VERSION));
        }

        /// <summary>ネストされたschemaVersionをルート版番号として誤認しないことを確認します。</summary>
        [Test]
        public void Load_NestedSchemaVersionDoesNotSatisfyRootRequirement()
        {
            SaveRepository repository = new SaveRepository(_testDirectory);
            Directory.CreateDirectory(_testDirectory);
            File.WriteAllText(repository.SavePath, "{\"metadata\":{\"schemaVersion\":0}}");

            ExpectSaveReadFailureLog();
            Assert.Throws<InvalidSaveDataException>(() => repository.Load());
        }

        /// <summary>文字列内の区切り記号やschemaVersion風の文字列を読み飛ばせることを確認します。</summary>
        [Test]
        public void Load_StringWithJsonDelimiters_DoesNotInterruptRootScan()
        {
            SaveRepository repository = new SaveRepository(_testDirectory);
            Directory.CreateDirectory(_testDirectory);
            File.WriteAllText(
                repository.SavePath,
                "{\"metadata\":{\"text\":\"has } ] , \\\"schemaVersion\\\":99\"}," +
                "\"schemaVersion\":1,\"player\":{\"level\":1,\"exp\":0}," +
                "\"questionHistories\":[],\"subjectProgress\":[],\"clearedUnits\":[]," +
                "\"dailyProgress\":{}}");

            SaveData loaded = repository.Load();

            Assert.That(loaded.schemaVersion, Is.EqualTo(SaveData.CURRENT_SCHEMA_VERSION));
        }

        /// <summary>入れ子に重複したschemaVersionキーだけではルート版番号にならないことを確認します。</summary>
        [Test]
        public void Load_NestedDuplicateSchemaVersionKeysDoNotSatisfyRootRequirement()
        {
            SaveRepository repository = new SaveRepository(_testDirectory);
            Directory.CreateDirectory(_testDirectory);
            File.WriteAllText(
                repository.SavePath,
                "{\"metadata\":{\"schemaVersion\":0,\"schemaVersion\":1}}");

            ExpectSaveReadFailureLog();
            Assert.Throws<InvalidSaveDataException>(() => repository.Load());
        }

        /// <summary>有効なバックアップから以前の進捗を復元できることを確認します。</summary>
        [Test]
        public void RestoreBackup_RestoresPreviousSave()
        {
            SaveRepository repository = new SaveRepository(_testDirectory);
            SaveData initial = repository.Load();
            initial.player.exp = 50;
            repository.Save(initial);

            initial.player.exp = 999;
            repository.Save(initial);

            SaveData restored = repository.RestoreBackup();

            Assert.That(restored.player.exp, Is.EqualTo(50));
            Assert.That(repository.Load().player.exp, Is.EqualTo(50));
        }

        /// <summary>現在のセーブが欠損していてもバックアップから新規復元できることを確認します。</summary>
        [Test]
        public void RestoreBackup_WhenSaveFileIsMissing_CreatesSaveFromBackup()
        {
            SaveRepository repository = new SaveRepository(_testDirectory);
            SaveData initial = repository.Load();
            initial.player.exp = 50;
            repository.Save(initial);

            initial.player.exp = 999;
            repository.Save(initial);
            File.Delete(repository.SavePath);

            SaveData restored = repository.RestoreBackup();

            Assert.That(restored.player.exp, Is.EqualTo(50));
            Assert.That(File.Exists(repository.SavePath), Is.True);
            Assert.That(repository.Load().player.exp, Is.EqualTo(50));
            Assert.That(File.Exists(repository.BackupPath), Is.True);
        }

        /// <summary>ルートschemaVersionが欠落したバックアップを復元前に拒否することを確認します。</summary>
        [Test]
        public void RestoreBackup_MissingRootSchemaVersion_ThrowsInvalidSaveDataException()
        {
            SaveRepository repository = new SaveRepository(_testDirectory);
            repository.Load();
            File.WriteAllText(repository.BackupPath, "{}");

            Assert.Throws<InvalidSaveDataException>(() => repository.RestoreBackup());
        }

        /// <summary>未対応の将来スキーマを読み込み成功として扱わないことを確認します。</summary>
        [Test]
        public void Load_UnsupportedSchema_ThrowsUnsupportedSaveSchemaException()
        {
            SaveRepository repository = new SaveRepository(_testDirectory);
            Directory.CreateDirectory(_testDirectory);
            File.WriteAllText(
                repository.SavePath,
                "{\"schemaVersion\":99,\"player\":{\"level\":1,\"exp\":0}}");

            ExpectSaveReadFailureLog();
            Assert.Throws<UnsupportedSaveSchemaException>(() => repository.Load());
        }

        /// <summary>明示された旧版0のデータが現行スキーマへ移行されることを確認します。</summary>
        [Test]
        public void Load_LegacySchema_MigratesToCurrentSchema()
        {
            SaveRepository repository = new SaveRepository(_testDirectory);
            Directory.CreateDirectory(_testDirectory);
            SaveData legacy = SaveData.CreateForNewUser();
            legacy.schemaVersion = 0;
            legacy.questionHistories = null;
            legacy.subjectProgress = null;
            legacy.clearedUnits = null;
            legacy.dailyProgress = null;
            File.WriteAllText(repository.SavePath, JsonUtility.ToJson(legacy));

            SaveData migrated = repository.Load();

            Assert.That(migrated.schemaVersion, Is.EqualTo(SaveData.CURRENT_SCHEMA_VERSION));
            Assert.That(migrated.questionHistories, Is.Empty);
            Assert.That(migrated.subjectProgress, Is.Empty);
            Assert.That(migrated.clearedUnits, Is.Empty);
            Assert.That(migrated.dailyProgress, Is.Not.Null);
        }

        /// <summary>版1のセーブを移行しても全項目が残り、移行前の内容が控えに残ることを確認します。</summary>
        [Test]
        public void Load_Version1_KeepsAllProgressAndBacksUpOriginal()
        {
            const string VERSION_1_JSON =
                "{\"schemaVersion\":1,\"player\":{\"level\":3,\"exp\":190}," +
                "\"questionHistories\":[{\"questionId\":\"q1\",\"correctCount\":2,\"incorrectCount\":5," +
                "\"lastAttemptUtc\":\"2026-12-07T14:38:49.1900349Z\"}]," +
                "\"subjectProgress\":[{\"subjectId\":\"child_health\",\"answeredCount\":7,\"correctCount\":2}]," +
                "\"clearedUnits\":[{\"unitId\":\"u1\",\"clearedAtUtc\":\"2026-12-07T14:00:56Z\"}]," +
                "\"appliedResultIds\":[\"r1\",\"r2\"]," +
                "\"dailyProgress\":{\"lastStudyLocalDate\":\"2026-12-29\",\"streakDays\":4}}";
            SaveRepository repository = new SaveRepository(_testDirectory);
            Directory.CreateDirectory(_testDirectory);
            File.WriteAllText(repository.SavePath, VERSION_1_JSON);

            SaveData migrated = repository.Load();
            repository.Save(migrated);
            repository.Save(migrated);
            SaveData reloaded = repository.Load();

            Assert.That(reloaded.schemaVersion, Is.EqualTo(SaveData.CURRENT_SCHEMA_VERSION));
            Assert.That(reloaded.earnedBadges, Is.Empty);
            Assert.That(reloaded.player.level, Is.EqualTo(3));
            Assert.That(reloaded.player.exp, Is.EqualTo(190));
            Assert.That(reloaded.questionHistories, Has.Length.EqualTo(1));
            Assert.That(reloaded.questionHistories[0].questionId, Is.EqualTo("q1"));
            Assert.That(reloaded.questionHistories[0].correctCount, Is.EqualTo(2));
            Assert.That(reloaded.questionHistories[0].incorrectCount, Is.EqualTo(5));
            Assert.That(
                reloaded.questionHistories[0].lastAttemptUtc,
                Is.EqualTo("2026-12-07T14:38:49.1900349Z"));
            Assert.That(reloaded.subjectProgress[0].subjectId, Is.EqualTo("child_health"));
            Assert.That(reloaded.subjectProgress[0].answeredCount, Is.EqualTo(7));
            Assert.That(reloaded.subjectProgress[0].correctCount, Is.EqualTo(2));
            Assert.That(reloaded.clearedUnits[0].unitId, Is.EqualTo("u1"));
            Assert.That(reloaded.clearedUnits[0].clearedAtUtc, Is.EqualTo("2026-12-07T14:00:56Z"));
            Assert.That(reloaded.appliedResultIds, Is.EqualTo(new[] { "r1", "r2" }));
            Assert.That(reloaded.dailyProgress.lastStudyLocalDate, Is.EqualTo("2026-12-29"));
            Assert.That(reloaded.dailyProgress.streakDays, Is.EqualTo(4));
            Assert.That(
                File.ReadAllText(Path.Combine(_testDirectory, "save.v1.json")),
                Is.EqualTo(VERSION_1_JSON));
        }

        /// <summary>移行前の控えを作れない場合は読み込みを中止し、元のセーブを変えないことを確認します。</summary>
        [Test]
        public void Load_MigrationBackupFails_KeepsOriginalSave()
        {
            const string JSON =
                "{\"schemaVersion\":1,\"player\":{\"level\":3,\"exp\":1},\"questionHistories\":[]," +
                "\"subjectProgress\":[],\"clearedUnits\":[],\"dailyProgress\":{\"lastStudyLocalDate\":\"\"}}";
            SaveRepository repository = new SaveRepository(_testDirectory);
            Directory.CreateDirectory(Path.Combine(_testDirectory, "save.v1.json"));
            File.WriteAllText(repository.SavePath, JSON);

            ExpectSaveReadFailureLog();
            Assert.Throws<SaveIoException>(() => repository.Load());

            Assert.That(File.ReadAllText(repository.SavePath), Is.EqualTo(JSON));
        }

        /// <summary>リセットで全項目が初期化され、直前の進捗へ戻せることを確認します。</summary>
        [Test]
        public void ResetProgress_ClearsEverythingAndCanBeRestored()
        {
            SaveRepository repository = new SaveRepository(_testDirectory);
            SaveData current = CreateProgress(7);
            repository.Save(current);
            DateTime resetTime = new DateTime(2026, 12, 29, 17, 5, 0);

            SaveData reset = repository.ResetProgress(current, resetTime);
            SaveData loaded = repository.Load();

            Assert.That(reset.player.level, Is.EqualTo(1));
            Assert.That(loaded.player.level, Is.EqualTo(1));
            Assert.That(loaded.player.exp, Is.EqualTo(0));
            Assert.That(loaded.questionHistories, Is.Empty);
            Assert.That(loaded.subjectProgress, Is.Empty);
            Assert.That(loaded.clearedUnits, Is.Empty);
            Assert.That(loaded.appliedResultIds, Is.Empty);
            Assert.That(loaded.earnedBadges, Is.Empty);
            Assert.That(loaded.dailyProgress.streakDays, Is.EqualTo(0));
            DateTime latest;
            Assert.That(repository.TryGetLatestResetTime(out latest), Is.True);
            Assert.That(latest, Is.EqualTo(resetTime));

            loaded.player.level = 2;
            SaveData restored = repository.RestoreLatestReset(loaded);

            Assert.That(JsonUtility.ToJson(restored), Is.EqualTo(JsonUtility.ToJson(current)));
            Assert.That(JsonUtility.ToJson(repository.Load()), Is.EqualTo(JsonUtility.ToJson(current)));
            SaveData beforeRestore = JsonUtility.FromJson<SaveData>(File.ReadAllText(
                Path.Combine(_testDirectory, "save.before-restore.json")));
            Assert.That(beforeRestore.player.level, Is.EqualTo(2));
        }

        /// <summary>控えは直近3件だけ残り、端末の時計が戻っても最後のリセットへ戻ることを確認します。</summary>
        [Test]
        public void ResetProgress_KeepsLatestThreeBackups()
        {
            SaveRepository repository = new SaveRepository(_testDirectory);
            DateTime resetTime = new DateTime(2026, 12, 29, 17, 5, 0);
            for (int index = 0; index < 5; index++)
            {
                repository.ResetProgress(CreateProgress(10 + index), resetTime.AddDays(-index));
            }

            Assert.That(
                Directory.GetFiles(_testDirectory, "save.reset-*.json"),
                Has.Length.EqualTo(3));
            Assert.That(
                repository.RestoreLatestReset(SaveData.CreateForNewUser()).player.level,
                Is.EqualTo(14));
        }

        /// <summary>控えを作れない場合はリセットせず、今のセーブを変えないことを確認します。</summary>
        [Test]
        public void ResetProgress_BackupFails_KeepsCurrentSave()
        {
            SaveRepository repository = new SaveRepository(_testDirectory);
            SaveData current = CreateProgress(7);
            repository.Save(current);
            string before = File.ReadAllText(repository.SavePath);
            DateTime resetTime = new DateTime(2026, 12, 29, 17, 5, 0);
            Directory.CreateDirectory(
                Path.Combine(_testDirectory, "save.reset-20261229-170500-000.json.tmp"));

            LogAssert.Expect(LogType.Exception, new Regex("UnauthorizedAccessException"));
            Assert.Throws<SaveIoException>(() => repository.ResetProgress(current, resetTime));

            Assert.That(File.ReadAllText(repository.SavePath), Is.EqualTo(before));
            DateTime latest;
            Assert.That(repository.TryGetLatestResetTime(out latest), Is.False);
        }

        /// <summary>控えがない、または壊れている場合は戻さず、今のセーブを変えないことを確認します。</summary>
        [Test]
        public void RestoreLatestReset_MissingOrBrokenBackup_KeepsCurrentSave()
        {
            SaveRepository repository = new SaveRepository(_testDirectory);
            SaveData current = CreateProgress(7);
            repository.Save(current);
            string before = File.ReadAllText(repository.SavePath);

            Assert.Throws<InvalidSaveDataException>(() => repository.RestoreLatestReset(current));
            File.WriteAllText(
                Path.Combine(_testDirectory, "save.reset-20261229-170500-000.json"),
                "{ broken");
            Assert.Throws<InvalidSaveDataException>(() => repository.RestoreLatestReset(current));

            Assert.That(File.ReadAllText(repository.SavePath), Is.EqualTo(before));
        }

        /// <summary>全項目に値を持つ進捗を作ります。</summary>
        private static SaveData CreateProgress(int level)
        {
            SaveData data = SaveData.CreateForNewUser();
            data.player.level = level;
            data.player.exp = 30;
            data.questionHistories = new[]
            {
                new QuestionHistory { questionId = "q1", correctCount = 1, lastAttemptUtc = "2026-12-29T00:00:00Z" }
            };
            data.subjectProgress = new[]
            {
                new SubjectProgress { subjectId = "child_health", answeredCount = 3, correctCount = 1 }
            };
            data.clearedUnits = new[]
            {
                new ClearedUnitProgress { unitId = "u1", clearedAtUtc = "2026-12-29T00:00:00Z" }
            };
            data.appliedResultIds = new[] { "r1" };
            data.dailyProgress.lastStudyLocalDate = "2026-12-29";
            data.dailyProgress.streakDays = 5;
            data.earnedBadges = new[]
            {
                new EarnedBadge { badgeId = "level_5", earnedAtUtc = "2026-12-29T00:00:00Z" }
            };
            return data;
        }

        /// <summary>読み込み失敗を呼び出し側へ返す際のエラーログを許可します。</summary>
        private static void ExpectSaveReadFailureLog()
        {
            LogAssert.Expect(LogType.Error, "セーブデータの読み込みに失敗しました。");
        }
    }
}
