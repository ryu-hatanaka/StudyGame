using System;
using System.IO;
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

        /// <summary>読み込み失敗を呼び出し側へ返す際のエラーログを許可します。</summary>
        private static void ExpectSaveReadFailureLog()
        {
            LogAssert.Expect(LogType.Error, "セーブデータの読み込みに失敗しました。");
        }
    }
}
