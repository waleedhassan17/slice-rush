namespace SliceRush.Gameplay
{
    /// <summary>
    /// Motion under constant gravity, as closed formulas. Because they are exact, a body stepped in one
    /// large step ends up where it would after many small ones: arcs don't depend on the frame rate.
    /// Gravity is always a positive number meaning "downward".
    /// </summary>
    public static class Ballistics
    {
        /// <summary>How far a body moves in <paramref name="time"/> with the given velocity and acceleration.</summary>
        public static float Displacement(float velocity, float acceleration, float time)
        {
            return (velocity * time) + (0.5f * acceleration * time * time);
        }

        /// <summary>Height after <paramref name="time"/>, for a body launched from <paramref name="startY"/>.</summary>
        public static float HeightAt(float startY, float velocityY, float gravity, float time)
        {
            return startY + Displacement(velocityY, -gravity, time);
        }

        /// <summary>Vertical velocity after <paramref name="time"/>. Negative means falling.</summary>
        public static float VelocityYAt(float velocityY, float gravity, float time)
        {
            return velocityY - (gravity * time);
        }

        /// <summary>How far above the start a body rises when launched upwards at <paramref name="upwardSpeed"/>.</summary>
        public static float RiseHeight(float upwardSpeed, float gravity)
        {
            return upwardSpeed * upwardSpeed / (2f * gravity);
        }

        /// <summary>How long a body rises before it starts to fall.</summary>
        public static float TimeToApex(float upwardSpeed, float gravity)
        {
            return upwardSpeed / gravity;
        }

        /// <summary>
        /// When a body launched upwards next passes down through <paramref name="targetY"/>, in seconds
        /// from the launch. Returns 0 if it never reaches that height.
        /// </summary>
        public static float TimeToFallTo(float startY, float velocityY, float gravity, float targetY)
        {
            float discriminant = (velocityY * velocityY) + (2f * gravity * (startY - targetY));
            if (discriminant < 0f)
            {
                return 0f;
            }

            return (velocityY + System.MathF.Sqrt(discriminant)) / gravity;
        }
    }
}
