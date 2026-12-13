namespace SliceRush.Services
{
    /// <summary>How strong a vibration should feel.</summary>
    public enum HapticStrength
    {
        /// <summary>A small tick.</summary>
        Light = 0,

        /// <summary>A clear bump.</summary>
        Medium = 1,

        /// <summary>A heavy hit.</summary>
        Heavy = 2
    }

    /// <summary>Vibrates the device.</summary>
    public interface IHapticsService
    {
        /// <summary>Whether the device may vibrate.</summary>
        bool IsEnabled { get; set; }

        /// <summary>Vibrates once, if enabled and supported.</summary>
        void Play(HapticStrength strength);
    }
}
