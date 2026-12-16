namespace SliceRush.Gameplay
{
    /// <summary>
    /// The area a launch must stay in: the sides come from the safe area, the bottom and top from the
    /// visible screen. Plain numbers, so the solver needs no camera.
    /// </summary>
    public readonly struct LaunchBounds
    {
        /// <summary>Creates the bounds.</summary>
        public LaunchBounds(float minX, float maxX, float bottom, float top)
        {
            MinX = minX;
            MaxX = maxX;
            Bottom = bottom;
            Top = top;
        }

        /// <summary>Left edge.</summary>
        public float MinX { get; }

        /// <summary>Right edge.</summary>
        public float MaxX { get; }

        /// <summary>Bottom edge of the visible screen.</summary>
        public float Bottom { get; }

        /// <summary>Top edge of the visible screen.</summary>
        public float Top { get; }

        /// <summary>Visible height. Apex fractions are measured against it.</summary>
        public float Height => Top - Bottom;
    }
}
