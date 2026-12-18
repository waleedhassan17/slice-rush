namespace SliceRush.Services
{
    /// <summary>Plays music and sound effects. Playback is added with the audio system.</summary>
    public interface IAudioService
    {
        /// <summary>Music volume from 0 to 1.</summary>
        float MusicVolume { get; set; }

        /// <summary>Sound effects volume from 0 to 1.</summary>
        float SfxVolume { get; set; }

        /// <summary>
        /// How much the music is muffled, from 0 (normal) to 1 (as dark as it gets). The game raises it while
        /// Freshness is low, and the audio system will turn it into a low-pass filter. Nothing filters yet.
        /// </summary>
        float MusicDarkness { get; set; }

        /// <summary>
        /// Plays a sound effect by name, for example <c>sfx_squelch</c>. A hook: nothing plays until the audio system
        /// exists, and a name it doesn't know is ignored.
        /// </summary>
        /// <param name="key">The sound's name.</param>
        void PlaySfx(string key);
    }
}
