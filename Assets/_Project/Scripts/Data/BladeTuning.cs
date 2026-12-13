namespace SliceRush.Data
{
    /// <summary>The numbers that decide when the blade cuts.</summary>
    public readonly struct BladeTuning
    {
        /// <summary>Creates a set of rules.</summary>
        public BladeTuning(float startCutSpeed, float stopCutSpeed, float smoothingTime, float stillTime)
        {
            StartCutSpeed = startCutSpeed;
            StopCutSpeed = stopCutSpeed;
            SmoothingTime = smoothingTime;
            StillTime = stillTime;
        }

        /// <summary>Cutting starts above this speed, in world units per second.</summary>
        public float StartCutSpeed { get; }

        /// <summary>Once cutting, it continues until the speed drops to this.</summary>
        public float StopCutSpeed { get; }

        /// <summary>Time constant of the speed average, in seconds. 0 turns smoothing off.</summary>
        public float SmoothingTime { get; }

        /// <summary>Seconds without a sample before the finger counts as still.</summary>
        public float StillTime { get; }
    }
}
