using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using StudyRPG.Application;
using StudyRPG.Domain;
using StudyRPG.Infrastructure;
using UnityEngine;

namespace StudyRPG.Tests.EditMode
{
    /// <summary>どの出来事でどの音を鳴らすか、同時に鳴る数、音の設定の保存を検証します。</summary>
    public sealed class SoundTests
    {
        private string _directory;

        /// <summary>テスト専用の保存先を用意します。</summary>
        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "StudyRPG-Sound-" + Guid.NewGuid());
            Directory.CreateDirectory(_directory);
        }

        /// <summary>テスト専用の保存先を消します。</summary>
        [TearDown]
        public void TearDown()
        {
            Directory.Delete(_directory, true);
        }

        /// <summary>戻る・閉じるボタンだけが戻る音で、回答のボタンは押しただけでは鳴らないことを確認します。</summary>
        [TestCase("HomeSelectSubjectButton", SoundId.Button)]
        [TestCase("BattleNextButton", SoundId.Button)]
        [TestCase("SettingsMusicUpButton", SoundId.Button)]
        [TestCase("SubjectBackButton", SoundId.Back)]
        [TestCase("HelpCloseButton", SoundId.Back)]
        [TestCase("SettingsResetCancelButton", SoundId.Back)]
        [TestCase("BattleAbortNoButton", SoundId.Back)]
        [TestCase("BattleChoice0", null)]
        [TestCase("BattleChoice4", null)]
        [TestCase("AnswerConfirmButton", null)]
        [TestCase("SettingsEffectUpButton", null)]
        public void GetButtonSound_DependsOnButton(string buttonName, SoundId? expected)
        {
            Assert.That(SoundRules.GetButtonSound(buttonName), Is.EqualTo(expected));
        }

        /// <summary>1問目の正解と不正解では、答え合わせの音だけが鳴ることを確認します。</summary>
        [Test]
        public void GetAnswerSounds_StartWithCorrectOrWrong()
        {
            BattleSession session = CreateSession(99);
            Assert.That(GetSounds(session, true), Is.EqualTo(new[] { SoundId.Correct }));

            session = CreateSession(99);
            Assert.That(GetSounds(session, false), Is.EqualTo(new[] { SoundId.Wrong }));
        }

        /// <summary>連続正解ではコンボの音が続き、必殺技を使った正解では必殺技の音だけが続くことを確認します。</summary>
        [Test]
        public void GetAnswerSounds_PreferSpecialToCombo()
        {
            BattleSession session = CreateSession(0);
            GetSounds(session, true);
            Assert.That(GetSounds(session, true), Is.EqualTo(new[] { SoundId.Correct, SoundId.Combo }));
            GetSounds(session, true);
            Assert.That(session.SelectTactic(BattleTactic.Special), Is.True);
            Assert.That(GetSounds(session, true), Is.EqualTo(new[] { SoundId.Correct, SoundId.Special }));
        }

        /// <summary>必殺技を外したときと、まもりでダメージがないときは、必殺技やコンボの音が鳴らないことを確認します。</summary>
        [Test]
        public void GetAnswerSounds_HaveNoSecondSoundWithoutDamage()
        {
            BattleSession session = CreateSession(0);
            GetSounds(session, true);
            GetSounds(session, true);
            GetSounds(session, true);
            session.SelectTactic(BattleTactic.Special);
            IReadOnlyList<SoundId> missed = GetSounds(session, false);
            Assert.That(missed[0], Is.EqualTo(SoundId.Wrong));
            Assert.That(missed, Has.No.Member(SoundId.Special).And.No.Member(SoundId.Combo));

            session = CreateSession(0);
            GetSounds(session, true);
            session.SelectTactic(BattleTactic.Guard);
            Assert.That(GetSounds(session, true), Is.EqualTo(new[] { SoundId.Correct }));
        }

        /// <summary>ライバルの必殺技の音は、必殺技のダメージを受けたときだけ鳴ることを確認します。</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void GetAnswerSounds_RivalSpecialPlaysOnlyWithDamage(bool isPlayerCorrect)
        {
            BattleSession session = CreateSession(0);
            bool wasUsed = false;
            for (int index = 0; index < 8 && !wasUsed; index++)
            {
                wasUsed = session.IsRivalSpecialComing;
                IReadOnlyList<SoundId> sounds = GetSounds(session, !wasUsed || isPlayerCorrect);
                Assert.That(
                    sounds,
                    wasUsed && !isPlayerCorrect
                        ? Is.EqualTo(new[] { SoundId.Wrong, SoundId.RivalSpecial })
                        : Has.No.Member(SoundId.RivalSpecial));
            }

            Assert.That(wasUsed, Is.True);
        }

        /// <summary>結果画面では、勝敗、レベルアップ、バッジの順に、起きた分だけ鳴ることを確認します。</summary>
        [Test]
        public void GetBattleResultSounds_AreInOrder()
        {
            BattleResult victory = new BattleResult { isVictory = true };
            BattleResult draw = new BattleResult { isDraw = true };
            Assert.That(
                SoundRules.GetBattleResultSounds(victory, true, true),
                Is.EqualTo(new[] { SoundId.Victory, SoundId.LevelUp, SoundId.Badge }));
            Assert.That(
                SoundRules.GetBattleResultSounds(draw, false, true),
                Is.EqualTo(new[] { SoundId.Draw, SoundId.Badge }));
            Assert.That(
                SoundRules.GetBattleResultSounds(new BattleResult(), false, false),
                Is.EqualTo(new[] { SoundId.Defeat }));
        }

        /// <summary>同じ音は1つの枠だけを使い、短い連打では鳴らし直さないことを確認します。</summary>
        [Test]
        public void VoicePool_DoesNotStackSameSound()
        {
            SoundVoicePool pool = new SoundVoicePool();
            int voice = pool.Take(SoundId.Button, 10d, 1d);
            Assert.That(pool.Take(SoundId.Button, 10.01d, 1d), Is.EqualTo(SoundVoicePool.NO_VOICE));
            Assert.That(pool.Take(SoundId.Button, 10.5d, 1d), Is.EqualTo(voice));
            Assert.That(pool.Take(SoundId.Back, 10.6d, 1d), Is.Not.EqualTo(voice));
        }

        /// <summary>枠が埋まったら最も古い音を止め、終わった枠があれば先に使うことを確認します。</summary>
        [Test]
        public void VoicePool_LimitsVoices()
        {
            SoundVoicePool pool = new SoundVoicePool();
            HashSet<int> voices = new HashSet<int>();
            for (int index = 0; index < SoundVoicePool.VOICE_COUNT; index++)
            {
                voices.Add(pool.Take((SoundId)index, index, index == 2 ? 3d : 100d));
            }

            Assert.That(voices.Count, Is.EqualTo(SoundVoicePool.VOICE_COUNT));
            int oldest = pool.Take(SoundId.Special, 4d, 100d);
            int finished = pool.Take(SoundId.Badge, 6d, 100d);
            Assert.That(oldest, Is.EqualTo(0));
            Assert.That(finished, Is.EqualTo(2));
        }

        /// <summary>初期の音量、オフ、最大と最小の倍率を確認します。</summary>
        [Test]
        public void Gains_FollowSettings()
        {
            SoundSettings settings = new SoundSettings();
            Assert.That(SoundRules.GetMusicGain(settings), Is.EqualTo(0.4f).Within(0.001f));
            Assert.That(SoundRules.GetEffectGain(settings), Is.EqualTo(0.4f).Within(0.001f));

            settings.musicVolume = SoundSettings.MAX_VOLUME;
            settings.effectVolume = 0;
            Assert.That(SoundRules.GetMusicGain(settings), Is.InRange(0.4f, 1f));
            Assert.That(SoundRules.GetEffectGain(settings), Is.Zero);

            settings.isMusicOn = false;
            Assert.That(SoundRules.GetMusicGain(settings), Is.Zero);
            Assert.That(SoundSettings.StepVolume(SoundSettings.MAX_VOLUME, true), Is.EqualTo(100));
            Assert.That(SoundSettings.StepVolume(0, false), Is.Zero);
            Assert.That(SoundSettings.StepVolume(70, false), Is.EqualTo(60));
        }

        /// <summary>設定が保存後も残り、ファイルがないか壊れていれば初期の設定になることを確認します。</summary>
        [Test]
        public void Settings_AreSavedAndFallBackToDefault()
        {
            SoundSettingsRepository repository = new SoundSettingsRepository(_directory);
            AssertDefault(repository.Load());
            Assert.That(Directory.GetFiles(_directory), Is.Empty);

            repository.Save(new SoundSettings { isMusicOn = false, musicVolume = 30, effectVolume = 100 });
            SoundSettings loaded = repository.Load();
            Assert.That(loaded.isMusicOn, Is.False);
            Assert.That(loaded.musicVolume, Is.EqualTo(30));
            Assert.That(loaded.isEffectOn, Is.True);
            Assert.That(loaded.effectVolume, Is.EqualTo(100));

            string path = Directory.GetFiles(_directory)[0];
            File.WriteAllText(path, "{\"musicVolume\":999}");
            Assert.That(repository.Load().musicVolume, Is.EqualTo(SoundSettings.MAX_VOLUME));
            Assert.That(repository.Load().isEffectOn, Is.True);
            File.WriteAllText(path, "{壊れた");
            AssertDefault(repository.Load());
        }

        /// <summary>進捗のリセットと復元の前後で、音の設定が変わらないことを確認します。</summary>
        [Test]
        public void Settings_AreNotChangedByProgressReset()
        {
            SoundSettingsRepository repository = new SoundSettingsRepository(_directory);
            repository.Save(new SoundSettings { isEffectOn = false, musicVolume = 20 });
            SaveRepository saveRepository = new SaveRepository(_directory);
            SaveData saveData = saveRepository.Load();
            saveData.player.level = 5;
            saveRepository.Save(saveData);

            SaveData reset = saveRepository.ResetProgress(saveData, new DateTime(2026, 12, 30, 12, 0, 0));
            Assert.That(reset.player.level, Is.EqualTo(1));
            AssertChanged(repository.Load());
            Assert.That(saveRepository.RestoreLatestReset(reset).player.level, Is.EqualTo(5));
            AssertChanged(repository.Load());
        }

        /// <summary>音源を登録していないカタログでは、例外を出さずにnullを返すことを確認します。</summary>
        [Test]
        public void Catalog_ReturnsNullWithoutClips()
        {
            SoundCatalogAsset catalog = ScriptableObject.CreateInstance<SoundCatalogAsset>();
            foreach (SoundId soundId in Enum.GetValues(typeof(SoundId)))
            {
                Assert.That(catalog.GetSound(soundId) == null, Is.True);
                Assert.That(SoundRules.GetTrim(soundId), Is.InRange(0.1f, 1f));
            }

            Assert.That(catalog.GetMusic(MusicId.Home) == null, Is.True);
            UnityEngine.Object.DestroyImmediate(catalog);
        }

        /// <summary>初期の設定と同じことを確認します。</summary>
        private static void AssertDefault(SoundSettings settings)
        {
            Assert.That(settings.isMusicOn && settings.isEffectOn, Is.True);
            Assert.That(settings.musicVolume, Is.EqualTo(SoundSettings.DEFAULT_VOLUME));
            Assert.That(settings.effectVolume, Is.EqualTo(SoundSettings.DEFAULT_VOLUME));
        }

        /// <summary>リセットの前に変えた設定のままであることを確認します。</summary>
        private static void AssertChanged(SoundSettings settings)
        {
            Assert.That(settings.isEffectOn, Is.False);
            Assert.That(settings.musicVolume, Is.EqualTo(20));
        }

        /// <summary>今の問題に答えて次へ進み、鳴らす音を返します。</summary>
        private static IReadOnlyList<SoundId> GetSounds(BattleSession session, bool isCorrect)
        {
            int correctIndex = session.CurrentQuestion.correctIndex;
            BattleAnswerResult answer =
                session.SubmitAnswer(ChoiceSet.Of(isCorrect ? correctIndex : (correctIndex + 1) % 5));
            session.AdvanceToNextQuestion();
            return SoundRules.GetAnswerSounds(answer);
        }

        /// <summary>8問の対戦を作ります。乱数が0ならライバルは必ず正解し、99なら必ず外します。</summary>
        private static BattleSession CreateSession(int randomValue)
        {
            List<QuestionData> questions = new List<QuestionData>();
            for (int index = 0; index < 8; index++)
            {
                questions.Add(new QuestionData
                {
                    id = "q" + index,
                    subjectId = "child_health",
                    unitId = "u1",
                    questionText = "問題",
                    choices = new[] { "ア", "イ", "ウ", "エ", "オ" },
                    correctIndex = 1,
                    explanation = "理由"
                });
            }

            return new BattleService(new FixedRandomSource(randomValue)).CreateSession(questions);
        }

        /// <summary>いつも同じ値を、指定の範囲に収めて返す乱数です。</summary>
        private sealed class FixedRandomSource : IBattleRandomSource
        {
            private readonly int _value;

            /// <summary>返す値を指定します。</summary>
            public FixedRandomSource(int value)
            {
                _value = value;
            }

            /// <summary>指定した値を返します。</summary>
            public int Next(int maxExclusive)
            {
                return Math.Min(_value, maxExclusive - 1);
            }
        }
    }
}
