using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SliceRush.Data;
using SliceRush.Services;
using UnityEngine;
using UnityEngine.TestTools;

namespace SliceRush.Tests.EditMode
{
    public sealed class JsonFileSaveServiceTests
    {
        private string _directory;
        private string _path;

        private sealed class RecordingMigrator : ISaveMigrator
        {
            public int Calls { get; private set; }

            public int FromVersion { get; private set; } = -1;

            public SaveData Migrate(SaveData data, int fromVersion)
            {
                Calls++;
                FromVersion = fromVersion;
                data.MusicVolume = 0.25f;
                return data;
            }
        }

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "SliceRushTests_" + Guid.NewGuid().ToString("N"));
            _path = Path.Combine(_directory, JsonFileSaveService.FileName);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }

        [Test]
        public void MissingFileGivesDefaults()
        {
            JsonFileSaveService service = CreateAndLoad();
            AssertIsDefault(service.Current);
        }

        [Test]
        public void SaveThenLoadReturnsTheSameData()
        {
            JsonFileSaveService writer = CreateAndLoad();
            writer.Current.MusicVolume = 0.4f;
            writer.Current.SfxVolume = 0.7f;
            writer.Current.HapticsEnabled = false;
            Assert.That(writer.Save(), Is.True);

            SaveData loaded = CreateAndLoad().Current;
            Assert.That(loaded.Version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(loaded.MusicVolume, Is.EqualTo(0.4f));
            Assert.That(loaded.SfxVolume, Is.EqualTo(0.7f));
            Assert.That(loaded.HapticsEnabled, Is.False);
        }

        [Test]
        public void SavingAgainReplacesTheFileAndLeavesNoTempFile()
        {
            JsonFileSaveService service = CreateAndLoad();
            service.Save();
            service.Current.MusicVolume = 0.1f;
            Assert.That(service.Save(), Is.True);

            Assert.That(CreateAndLoad().Current.MusicVolume, Is.EqualTo(0.1f));
            Assert.That(Directory.GetFiles(_directory), Is.EqualTo(new[] { _path }));
        }

        [Test]
        public void HalfWrittenTempFileIsIgnored()
        {
            JsonFileSaveService service = CreateAndLoad();
            service.Current.MusicVolume = 0.3f;
            service.Save();
            File.WriteAllText(_path + ".tmp", "{\"_vers");

            JsonFileSaveService reloaded = CreateAndLoad();
            Assert.That(reloaded.Current.MusicVolume, Is.EqualTo(0.3f));
            Assert.That(reloaded.Save(), Is.True);
        }

        [TestCase("")]
        [TestCase("this is not json")]
        [TestCase("{\"_version\":1,\"_musicVo")]
        [TestCase("{\"_version\":-5}")]
        public void CorruptFileFallsBackToDefaultsAndIsKept(string contents)
        {
            WriteFile(contents);
            LogAssert.Expect(LogType.Warning, new Regex("could not be read"));

            JsonFileSaveService service = CreateAndLoad();

            AssertIsDefault(service.Current);
            Assert.That(File.ReadAllText(_path + JsonFileSaveService.CorruptSuffix), Is.EqualTo(contents));
            Assert.That(service.Save(), Is.True);
        }

        [Test]
        public void OlderFileGoesThroughTheMigrator()
        {
            WriteFile("{\"_version\":0,\"_sfxVolume\":0.5}");
            var migrator = new RecordingMigrator();

            SaveData loaded = CreateAndLoad(migrator).Current;

            Assert.That(migrator.Calls, Is.EqualTo(1));
            Assert.That(migrator.FromVersion, Is.EqualTo(0));
            Assert.That(loaded.Version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(loaded.MusicVolume, Is.EqualTo(0.25f));
            Assert.That(loaded.SfxVolume, Is.EqualTo(0.5f));
        }

        [Test]
        public void FileWithoutAVersionCountsAsVersionZero()
        {
            WriteFile("{}");
            var migrator = new RecordingMigrator();
            CreateAndLoad(migrator);
            Assert.That(migrator.FromVersion, Is.EqualTo(0));
        }

        [Test]
        public void CurrentFileIsNotMigrated()
        {
            CreateAndLoad().Save();
            var migrator = new RecordingMigrator();
            CreateAndLoad(migrator);
            Assert.That(migrator.Calls, Is.Zero);
        }

        [Test]
        public void SaveThatCannotBeWrittenReturnsFalse()
        {
            // A file where the folder should be makes every write fail.
            File.WriteAllText(_directory, "in the way");
            try
            {
                JsonFileSaveService service = CreateAndLoad();
                LogAssert.Expect(LogType.Exception, new Regex("."));
                Assert.That(service.Save(), Is.False);
            }
            finally
            {
                File.Delete(_directory);
            }
        }

        private static void AssertIsDefault(SaveData data)
        {
            Assert.That(JsonUtility.ToJson(data), Is.EqualTo(JsonUtility.ToJson(SaveData.CreateDefault())));
        }

        private JsonFileSaveService CreateAndLoad(ISaveMigrator migrator = null)
        {
            var service = new JsonFileSaveService(_directory, migrator ?? new SaveMigrator());
            service.Load();
            return service;
        }

        private void WriteFile(string contents)
        {
            Directory.CreateDirectory(_directory);
            File.WriteAllText(_path, contents);
        }
    }
}
