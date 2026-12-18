using System;
using System.IO;
using NUnit.Framework;
using SliceRush.Core;
using SliceRush.Data;
using SliceRush.Gameplay;
using SliceRush.Services;

namespace SliceRush.Tests.EditMode
{
    /// <summary>The best score of each mode in the real save file, and files from before version 2.</summary>
    public sealed class BestScorePersistenceTests
    {
        private string _directory;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "SliceRushScores_" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }

        private JsonFileSaveService Open()
        {
            var service = new JsonFileSaveService(_directory, new SaveMigrator());
            service.Load();
            return service;
        }

        [Test]
        public void ABestScoreSurvivesRestartingTheGame()
        {
            JsonFileSaveService first = Open();
            var score = new ScoreSystem();
            score.Add(new ScoreContext("apple", 42, 1, 0d));
            score.CommitBest(GameMode.Survival, new SaveBestScoreStore(first));

            JsonFileSaveService second = Open();

            Assert.That(second.Current.GetBestScore(GameMode.Survival), Is.EqualTo(42));
            Assert.That(second.Current.GetBestScore(GameMode.Rush), Is.Zero);
        }

        [Test]
        public void EachModesBestIsKeptApart()
        {
            JsonFileSaveService first = Open();
            first.Current.SetBestScore(GameMode.Survival, 10);
            first.Current.SetBestScore(GameMode.Rush, 20);
            first.Current.SetBestScore(GameMode.Calm, 30);
            Assert.That(first.Save(), Is.True);

            SaveData loaded = Open().Current;

            Assert.That(loaded.GetBestScore(GameMode.Survival), Is.EqualTo(10));
            Assert.That(loaded.GetBestScore(GameMode.Rush), Is.EqualTo(20));
            Assert.That(loaded.GetBestScore(GameMode.Calm), Is.EqualTo(30));
        }

        [Test]
        public void ANewSaveHasNoBestScoresAndTheCurrentVersion()
        {
            SaveData data = SaveData.CreateDefault();

            Assert.That(data.Version, Is.EqualTo(2));
            Assert.That(data.GetBestScore(GameMode.Survival), Is.Zero);
            Assert.That(data.GetBestScore(GameMode.Rush), Is.Zero);
            Assert.That(data.GetBestScore(GameMode.Calm), Is.Zero);
        }

        [Test]
        public void AVersionOneFileLoadsWithItsSettingsAndNoBestScores()
        {
            Directory.CreateDirectory(_directory);
            File.WriteAllText(
                Path.Combine(_directory, JsonFileSaveService.FileName),
                "{\"_version\":1,\"_musicVolume\":0.25,\"_sfxVolume\":0.5,\"_hapticsEnabled\":false}");

            SaveData loaded = Open().Current;

            Assert.That(loaded.Version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(loaded.MusicVolume, Is.EqualTo(0.25f));
            Assert.That(loaded.SfxVolume, Is.EqualTo(0.5f));
            Assert.That(loaded.HapticsEnabled, Is.False);
            Assert.That(loaded.GetBestScore(GameMode.Survival), Is.Zero);

            loaded.SetBestScore(GameMode.Survival, 5);
            Assert.That(loaded.GetBestScore(GameMode.Survival), Is.EqualTo(5), "The migrated file can take a score.");
        }

        [Test]
        public void AMigratedFileKeepsItsScoresWhenSavedAndLoadedAgain()
        {
            Directory.CreateDirectory(_directory);
            File.WriteAllText(Path.Combine(_directory, JsonFileSaveService.FileName), "{\"_version\":1,\"_musicVolume\":0.3}");
            JsonFileSaveService service = Open();
            service.Current.SetBestScore(GameMode.Calm, 99);
            Assert.That(service.Save(), Is.True);

            SaveData again = Open().Current;

            Assert.That(again.GetBestScore(GameMode.Calm), Is.EqualTo(99));
            Assert.That(again.MusicVolume, Is.EqualTo(0.3f));
        }

        [Test]
        public void AScoreForAModeTheFileHasNoSlotForIsReadAsZeroAndCanBeSet()
        {
            var data = SaveData.CreateDefault();

            Assert.That(data.GetBestScore((GameMode)7), Is.Zero);
            data.SetBestScore((GameMode)7, 12);
            Assert.That(data.GetBestScore((GameMode)7), Is.EqualTo(12));
            Assert.That(data.GetBestScore(GameMode.Survival), Is.Zero);
        }

        [Test]
        public void ANegativeBestScoreIsKeptAsZero()
        {
            var data = SaveData.CreateDefault();

            data.SetBestScore(GameMode.Survival, -5);

            Assert.That(data.GetBestScore(GameMode.Survival), Is.Zero);
        }

        [Test]
        public void TheRunResultKnowsItsAccuracy()
        {
            var some = new RunResult(GameMode.Survival, 10, 30f, 6, 2, 0, RunEndCause.FreshnessEmpty);
            var none = new RunResult(GameMode.Survival, 0, 5f, 0, 0, 1, RunEndCause.Bomb);
            var all = new RunResult(GameMode.Survival, 20, 40f, 8, 0, 0, RunEndCause.Quit);

            Assert.That(some.Accuracy, Is.EqualTo(0.75f));
            Assert.That(none.Accuracy, Is.Zero);
            Assert.That(all.Accuracy, Is.EqualTo(1f));
        }

        [Test]
        public void TheRunResultCarriesTheBest()
        {
            var result = new RunResult(GameMode.Survival, 10, 30f, 6, 2, 0, RunEndCause.Quit, 10, true);

            Assert.That(result.Best, Is.EqualTo(10));
            Assert.That(result.IsNewBest, Is.True);
            Assert.That(new RunResult(GameMode.Survival, 1, 1f, 1, 0, 0, RunEndCause.Quit).IsNewBest, Is.False);
        }
    }
}
