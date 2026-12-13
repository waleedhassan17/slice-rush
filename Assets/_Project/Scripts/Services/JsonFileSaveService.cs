using System;
using System.IO;
using System.Text;
using SliceRush.Core;
using SliceRush.Data;
using UnityEngine;

namespace SliceRush.Services
{
    /// <summary>
    /// Stores the data as one JSON file. Each save goes to a temporary file that then replaces the
    /// real one in a single step, so a crash or a flat battery can't leave half a file behind.
    /// </summary>
    public sealed class JsonFileSaveService : ISaveService
    {
        /// <summary>Name of the save file.</summary>
        public const string FileName = "save.json";

        /// <summary>Suffix of the copy kept when a save file can't be read.</summary>
        public const string CorruptSuffix = ".corrupt";

        private const string TempSuffix = ".tmp";

        private readonly string _directory;
        private readonly string _path;
        private readonly ISaveMigrator _migrator;

        /// <summary>Creates the service. Call <see cref="Load"/> before using <see cref="Current"/>.</summary>
        /// <param name="directory">Folder for the save file, normally Application.persistentDataPath.</param>
        /// <param name="migrator">Upgrades files written by older versions.</param>
        public JsonFileSaveService(string directory, ISaveMigrator migrator)
        {
            _directory = directory ?? throw new ArgumentNullException(nameof(directory));
            _migrator = migrator ?? throw new ArgumentNullException(nameof(migrator));
            _path = Path.Combine(directory, FileName);
        }

        /// <inheritdoc />
        public SaveData Current { get; private set; } = SaveData.CreateDefault();

        /// <inheritdoc />
        public void Load()
        {
            Current = SaveData.CreateDefault();
            if (!File.Exists(_path))
            {
                return;
            }

            try
            {
                Current = Parse(File.ReadAllText(_path, Encoding.UTF8));
            }
            catch (Exception exception)
            {
                GameLog.Warning(LogCategory.Save, $"Save file could not be read, using defaults. {exception.Message}");
                KeepCorruptCopy();
            }
        }

        /// <inheritdoc />
        public bool Save()
        {
            string tempPath = _path + TempSuffix;
            try
            {
                Directory.CreateDirectory(_directory);
                byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(Current));
                using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }

                if (File.Exists(_path))
                {
                    File.Replace(tempPath, _path, null);
                }
                else
                {
                    File.Move(tempPath, _path);
                }

                return true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                GameLog.Exception(exception);
                return false;
            }
        }

        private SaveData Parse(string json)
        {
            SaveData data = JsonUtility.FromJson<SaveData>(json);
            if (data == null || data.Version < 0)
            {
                throw new InvalidDataException("The file holds no valid save data.");
            }

            if (data.Version > SaveData.CurrentVersion)
            {
                GameLog.Warning(LogCategory.Save, $"Save file is from a newer version ({data.Version}).");
            }
            else if (data.Version < SaveData.CurrentVersion)
            {
                data = _migrator.Migrate(data, data.Version)
                    ?? throw new InvalidDataException("Migration returned no data.");
                data.Version = SaveData.CurrentVersion;
            }

            return data;
        }

        // Moves the damaged file aside, so the next save can't destroy something recoverable.
        private void KeepCorruptCopy()
        {
            try
            {
                string corruptPath = _path + CorruptSuffix;
                File.Delete(corruptPath);
                File.Move(_path, corruptPath);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                GameLog.Exception(exception);
            }
        }
    }
}
