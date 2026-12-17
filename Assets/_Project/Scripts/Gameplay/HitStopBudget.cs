using System;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// How much gameplay time is still to be frozen after a hit. Plain arithmetic, so it can be tested without
    /// frames. Each frame takes what it can from the budget, so a freeze of 30 ms is exactly 30 ms however long
    /// the frames are.
    /// </summary>
    public sealed class HitStopBudget
    {
        /// <summary>The longest freeze one request may ask for. A mistake can't freeze the game for long.</summary>
        public const float MaxSeconds = 0.25f;

        /// <summary>Seconds still to freeze.</summary>
        public float Remaining { get; private set; }

        /// <summary>
        /// Asks for a freeze. Requests don't add up: the budget becomes the longer of what is left and what is asked,
        /// so many cuts in a row can't keep the game frozen.
        /// </summary>
        public void Request(float seconds)
        {
            if (float.IsNaN(seconds) || seconds <= 0f)
            {
                return;
            }

            Remaining = Math.Max(Remaining, Math.Min(seconds, MaxSeconds));
        }

        /// <summary>Takes the frozen part out of one frame's duration and returns it.</summary>
        /// <param name="frameSeconds">How long the frame lasted.</param>
        /// <returns>How much of the frame is frozen: from 0 up to the frame's length.</returns>
        public float Consume(float frameSeconds)
        {
            float frozen = Math.Min(Remaining, Math.Max(0f, frameSeconds));
            Remaining -= frozen;
            return frozen;
        }

        /// <summary>Forgets any freeze that is left.</summary>
        public void Clear()
        {
            Remaining = 0f;
        }
    }
}
