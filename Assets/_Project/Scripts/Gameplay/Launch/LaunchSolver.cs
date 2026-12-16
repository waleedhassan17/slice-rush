using System;
using SliceRush.Data;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Works out launch velocities. Pure maths: no scene, no Unity types. The only input that varies is the
    /// random generator, so the same seed always gives the same launches.
    /// </summary>
    public static class LaunchSolver
    {
        /// <summary>
        /// Picks a launch from below the screen that peaks at a random height in the allowed range, and whose
        /// whole arc, from the start until it is back at the starting height, stays inside the left and right
        /// edges with <paramref name="radius"/> to spare. Draws exactly two numbers from
        /// <paramref name="random"/>, so a seeded generator gives repeatable results.
        /// </summary>
        /// <param name="random">The source of randomness. Seed it for repeatable launches.</param>
        /// <param name="bounds">The edges to stay inside.</param>
        /// <param name="tuning">Gravity and the allowed peak range.</param>
        /// <param name="startX">Where the launch should start. Moved inside the bounds if it is outside.</param>
        /// <param name="radius">The object's radius. Keeps the whole object, not just its centre, inside.</param>
        /// <param name="result">The launch. Default if this returns false.</param>
        /// <returns>
        /// False if no launch fits: the bounds are narrower than the object, the peak range is empty once the
        /// object's size is taken off the top of the screen, or the numbers are not usable.
        /// </returns>
        public static bool TrySolve(
            Random random,
            in LaunchBounds bounds,
            in LaunchTuning tuning,
            float startX,
            float radius,
            out LaunchResult result)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            result = default;

            float height = bounds.Height;
            float left = bounds.MinX + radius;
            float right = bounds.MaxX - radius;

            // Written so that a NaN fails every check.
            bool usable = tuning.Gravity > 0f && height > 0f && radius >= 0f && left <= right
                && tuning.MaxHorizontalSpeed >= 0f && tuning.SpawnOffset >= 0f;
            if (!usable)
            {
                return false;
            }

            float lowestApex = bounds.Bottom + (tuning.MinApexFraction * height);
            float highestApex = Math.Min(bounds.Bottom + (tuning.MaxApexFraction * height), bounds.Top - radius);
            if (!(lowestApex <= highestApex))
            {
                return false;
            }

            float x0 = Math.Min(Math.Max(startX, left), right);
            float y0 = bounds.Bottom - radius - tuning.SpawnOffset;

            float apexY = lowestApex + ((float)random.NextDouble() * (highestApex - lowestApex));
            float velocityY = MathF.Sqrt(2f * tuning.Gravity * (apexY - y0));
            float flightTime = 2f * velocityY / tuning.Gravity;

            // Sideways motion is constant, so the arc's furthest points are its start and its end.
            float slowest = Math.Max((left - x0) / flightTime, -tuning.MaxHorizontalSpeed);
            float fastest = Math.Min((right - x0) / flightTime, tuning.MaxHorizontalSpeed);
            float velocityX = slowest + ((float)random.NextDouble() * (fastest - slowest));

            float apexX = x0 + (velocityX * Ballistics.TimeToApex(velocityY, tuning.Gravity));
            result = new LaunchResult(x0, y0, velocityX, velocityY, apexX, apexY, flightTime);
            return true;
        }
    }
}
