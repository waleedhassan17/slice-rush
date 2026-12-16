namespace SliceRush.Gameplay
{
    /// <summary>Where a launch starts, how fast it goes, and where its arc peaks.</summary>
    public readonly struct LaunchResult
    {
        /// <summary>Creates the result.</summary>
        public LaunchResult(
            float startX, float startY, float velocityX, float velocityY, float apexX, float apexY, float flightTime)
        {
            StartX = startX;
            StartY = startY;
            VelocityX = velocityX;
            VelocityY = velocityY;
            ApexX = apexX;
            ApexY = apexY;
            FlightTime = flightTime;
        }

        /// <summary>Starting X. The requested X moved inside the bounds if it was outside.</summary>
        public float StartX { get; }

        /// <summary>Starting Y, below the bottom edge.</summary>
        public float StartY { get; }

        /// <summary>Sideways velocity.</summary>
        public float VelocityX { get; }

        /// <summary>Upward velocity.</summary>
        public float VelocityY { get; }

        /// <summary>X at the top of the arc.</summary>
        public float ApexX { get; }

        /// <summary>Y at the top of the arc.</summary>
        public float ApexY { get; }

        /// <summary>Seconds until the arc comes back down to <see cref="StartY"/>.</summary>
        public float FlightTime { get; }
    }
}
