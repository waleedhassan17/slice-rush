namespace SliceRush.Services
{
    /// <summary>Stand-in that makes no sound. Remembers the volumes it is given.</summary>
    public sealed class NullAudioService : IAudioService
    {
        /// <inheritdoc />
        public float MusicVolume { get; set; } = 1f;

        /// <inheritdoc />
        public float SfxVolume { get; set; } = 1f;
    }
}
