using System;
using SliceRush.Core;
using UnityEngine;

namespace SliceRush.Data
{
    /// <summary>
    /// Everything the game writes to disk. When the meaning of a field changes, raise
    /// <see cref="CurrentVersion"/> and add a step to SaveMigrator.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        /// <summary>The version this build writes.</summary>
        public const int CurrentVersion = 2;

        /// <summary>How many best-score slots there are: one for each <see cref="GameMode"/>. Grows when a mode is added.</summary>
        public const int BestScoreSlots = 3;

        // No initialiser on purpose: a file without a version must load as 0 so it gets migrated.
        [SerializeField] private int _version;
        [SerializeField] private float _musicVolume = 1f;
        [SerializeField] private float _sfxVolume = 1f;
        [SerializeField] private bool _hapticsEnabled = true;

        // The best score of each mode, indexed by GameMode. Added in version 2.
        [SerializeField] private int[] _bestScores = new int[BestScoreSlots];

        /// <summary>The version of the data format. 0 means the file had no version.</summary>
        public int Version
        {
            get => _version;
            set => _version = value;
        }

        /// <summary>Music volume from 0 to 1.</summary>
        public float MusicVolume
        {
            get => _musicVolume;
            set => _musicVolume = Mathf.Clamp01(value);
        }

        /// <summary>Sound effects volume from 0 to 1.</summary>
        public float SfxVolume
        {
            get => _sfxVolume;
            set => _sfxVolume = Mathf.Clamp01(value);
        }

        /// <summary>Whether the device may vibrate.</summary>
        public bool HapticsEnabled
        {
            get => _hapticsEnabled;
            set => _hapticsEnabled = value;
        }

        /// <summary>The best score reached in a mode. 0 if there is none yet.</summary>
        public int GetBestScore(GameMode mode)
        {
            int index = (int)mode;
            return _bestScores != null && index >= 0 && index < _bestScores.Length ? _bestScores[index] : 0;
        }

        /// <summary>Remembers the best score of a mode. A lower number than the one kept is still stored: the caller decides what is best.</summary>
        public void SetBestScore(GameMode mode, int score)
        {
            int index = (int)mode;
            if (index < 0)
            {
                return;
            }

            EnsureBestScores();
            if (index >= _bestScores.Length)
            {
                Array.Resize(ref _bestScores, index + 1);
            }

            _bestScores[index] = Mathf.Max(0, score);
        }

        /// <summary>Gives the best-score list its slots. Files written before version 2 have none.</summary>
        public void EnsureBestScores()
        {
            if (_bestScores == null)
            {
                _bestScores = new int[BestScoreSlots];
            }
            else if (_bestScores.Length < BestScoreSlots)
            {
                Array.Resize(ref _bestScores, BestScoreSlots);
            }
        }

        /// <summary>Returns the data of a first launch, at the current version.</summary>
        public static SaveData CreateDefault()
        {
            return new SaveData { _version = CurrentVersion };
        }
    }
}
