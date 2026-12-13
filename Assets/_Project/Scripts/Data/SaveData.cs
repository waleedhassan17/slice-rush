using System;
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
        public const int CurrentVersion = 1;

        // No initialiser on purpose: a file without a version must load as 0 so it gets migrated.
        [SerializeField] private int _version;
        [SerializeField] private float _musicVolume = 1f;
        [SerializeField] private float _sfxVolume = 1f;
        [SerializeField] private bool _hapticsEnabled = true;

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

        /// <summary>Returns the data of a first launch, at the current version.</summary>
        public static SaveData CreateDefault()
        {
            return new SaveData { _version = CurrentVersion };
        }
    }
}
