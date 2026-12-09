using System;
using System.IO;
using NUnit.Framework;
using StudyRPG.Application;
using StudyRPG.Domain;
using StudyRPG.Infrastructure;

namespace StudyRPG.Tests.EditMode
{
    /// <summary>端末ローカル日付によるストリーク更新と日付境界を検証します。</summary>
    public sealed class DailyProgressServiceTests
    {
        /// <summary>同日中の複数回答では学習日とストリークを重複更新しません。</summary>
        [Test]
        public void RecordStudyDay_DoesNotIncrementTwiceOnSameDay()
        {
            DailyProgress progress = new DailyProgress
            {
                lastStudyLocalDate = "2026-12-08",
                streakDays = 4
            };
            DailyProgressService service = new DailyProgressService();

            bool wasUpdated = service.RecordStudyDay(
                progress,
                new DateTime(2026, 12, 8, 23, 59, 0, DateTimeKind.Local));

            Assert.That(wasUpdated, Is.False);
            Assert.That(progress.streakDays, Is.EqualTo(4));
            Assert.That(progress.lastStudyLocalDate, Is.EqualTo("2026-12-08"));
        }

        /// <summary>前日から学習を続けた場合にストリークを1日加算します。</summary>
        [Test]
        public void RecordStudyDay_IncrementsWhenPreviousStudyWasYesterday()
        {
            DailyProgress progress = new DailyProgress
            {
                lastStudyLocalDate = "2026-12-08",
                streakDays = 4
            };

            bool wasUpdated = new DailyProgressService().RecordStudyDay(
                progress,
                new DateTime(2026, 12, 9, 0, 1, 0, DateTimeKind.Local));

            Assert.That(wasUpdated, Is.True);
            Assert.That(progress.streakDays, Is.EqualTo(5));
            Assert.That(progress.lastStudyLocalDate, Is.EqualTo("2026-12-09"));
        }

        /// <summary>学習日が前日でなければストリークを1日に戻します。</summary>
        [Test]
        public void RecordStudyDay_ResetsAfterSkippedDay()
        {
            DailyProgress progress = new DailyProgress
            {
                lastStudyLocalDate = "2026-12-07",
                streakDays = 4
            };

            new DailyProgressService().RecordStudyDay(
                progress,
                new DateTime(2026, 12, 9, 12, 0, 0, DateTimeKind.Local));

            Assert.That(progress.streakDays, Is.EqualTo(1));
            Assert.That(progress.lastStudyLocalDate, Is.EqualTo("2026-12-09"));
        }

        /// <summary>初回学習日を記録してストリークを1日に設定します。</summary>
        [Test]
        public void RecordStudyDay_StartsAtOneWhenNoPreviousDateExists()
        {
            DailyProgress progress = new DailyProgress();

            new DailyProgressService().RecordStudyDay(
                progress,
                new DateTime(2026, 12, 9, 12, 0, 0, DateTimeKind.Local));

            Assert.That(progress.streakDays, Is.EqualTo(1));
            Assert.That(progress.lastStudyLocalDate, Is.EqualTo("2026-12-09"));
        }

        /// <summary>更新済みストリークがセーブ再読込後にも復元されます。</summary>
        [Test]
        public void RecordStudyDay_IsRestoredAfterSaveAndReload()
        {
            string saveDirectory = Path.Combine(
                Path.GetTempPath(),
                "StudyRPG-DailyProgress-" + Guid.NewGuid().ToString("N"));
            SaveRepository repository = new SaveRepository(saveDirectory);
            SaveData saveData = SaveData.CreateForNewUser();
            try
            {
                new DailyProgressService().RecordStudyDay(
                    saveData.dailyProgress,
                    new DateTime(2026, 12, 9, 23, 50, 0, DateTimeKind.Local));
                repository.Save(saveData);

                SaveData reloadedData = repository.Load();

                Assert.That(
                    reloadedData.dailyProgress.lastStudyLocalDate,
                    Is.EqualTo("2026-12-09"));
                Assert.That(reloadedData.dailyProgress.streakDays, Is.EqualTo(1));
            }
            finally
            {
                if (Directory.Exists(saveDirectory))
                {
                    Directory.Delete(saveDirectory, true);
                }
            }
        }
    }
}
