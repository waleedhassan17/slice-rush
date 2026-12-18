using UnityEngine;

namespace SliceRush.Services
{
    /// <summary>Stand-in that makes no sound. Remembers the volumes it is given, and what it was asked to play.</summary>
    public sealed class NullAudioService : IAudioService
    {
        private float _musicDarkness;

        /// <inheritdoc />
        public float MusicVolume { get; set; } = 1f;

        /// <inheritdoc />
        public float SfxVolume { get; set; } = 1f;

        /// <inheritdoc />
        public float MusicDarkness
        {
            get => _musicDarkness;
            set => _musicDarkness = Mathf.Clamp01(value);
        }

        /// <summary>The name of the last sound it was asked to play, or null.</summary>
        public string LastSfxKey { get; private set; }

        /// <summary>How many sounds it was asked to play.</summary>
        public int SfxRequestCount { get; private set; }

        /// <inheritdoc />
        public void PlaySfx(string key)
        {
            LastSfxKey = key;
            SfxRequestCount++;
        }
    }
}
