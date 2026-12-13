namespace SliceRush.Services
{
    /// <summary>Plays music and sound effects. Playback is added with the audio system.</summary>
    public interface IAudioService
    {
        /// <summary>Music volume from 0 to 1.</summary>
        float MusicVolume { get; set; }

        /// <summary>Sound effects volume from 0 to 1.</summary>
        float SfxVolume { get; set; }
    }
}
