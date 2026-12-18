namespace SliceRush.Gameplay
{
    /// <summary>Published on the event bus whenever Freshness changes, for the HUD, music and sound to follow.</summary>
    public readonly struct FreshnessChanged
    {
        /// <summary>Creates the event.</summary>
        public FreshnessChanged(float oldValue, float newValue, float max, FreshnessReason reason)
        {
            OldValue = oldValue;
            NewValue = newValue;
            Max = max;
            Reason = reason;
        }

        /// <summary>Freshness before.</summary>
        public float OldValue { get; }

        /// <summary>Freshness after.</summary>
        public float NewValue { get; }

        /// <summary>The most it can be.</summary>
        public float Max { get; }

        /// <summary>Why it changed.</summary>
        public FreshnessReason Reason { get; }
    }

    /// <summary>Published on the event bus, once per run, when Freshness reaches 0.</summary>
    public readonly struct FreshnessEmpty
    {
        /// <summary>Creates the event.</summary>
        public FreshnessEmpty(FreshnessReason reason)
        {
            Reason = reason;
        }

        /// <summary>What took the last of it: a miss or a bomb.</summary>
        public FreshnessReason Reason { get; }
    }
}
