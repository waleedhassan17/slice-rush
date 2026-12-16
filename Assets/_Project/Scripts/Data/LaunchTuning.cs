namespace SliceRush.Data
{
    /// <summary>The numbers that shape a launch arc. Plain values, so the solver needs no scene objects.</summary>
    public readonly struct LaunchTuning
    {
        /// <summary>Creates a set of rules.</summary>
        public LaunchTuning(
            float gravity, float minApexFraction, float maxApexFraction, float spawnOffset, float maxHorizontalSpeed)
        {
            Gravity = gravity;
            MinApexFraction = minApexFraction;
            MaxApexFraction = maxApexFraction;
            SpawnOffset = spawnOffset;
            MaxHorizontalSpeed = maxHorizontalSpeed;
        }

        /// <summary>Downward acceleration in world units per second squared. Positive.</summary>
        public float Gravity { get; }

        /// <summary>Lowest allowed peak, as a fraction of the visible height above the bottom edge.</summary>
        public float MinApexFraction { get; }

        /// <summary>Highest allowed peak, as a fraction of the visible height above the bottom edge.</summary>
        public float MaxApexFraction { get; }

        /// <summary>How far below the bottom edge a launch starts, beyond the object's own radius.</summary>
        public float SpawnOffset { get; }

        /// <summary>The fastest sideways speed, in world units per second.</summary>
        public float MaxHorizontalSpeed { get; }
    }
}
