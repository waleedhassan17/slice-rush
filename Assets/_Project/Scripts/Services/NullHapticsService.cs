namespace SliceRush.Services
{
    /// <summary>Stand-in that never vibrates.</summary>
    public sealed class NullHapticsService : IHapticsService
    {
        /// <inheritdoc />
        public bool IsEnabled { get; set; } = true;

        /// <inheritdoc />
        public void Play(HapticStrength strength)
        {
        }
    }
}
