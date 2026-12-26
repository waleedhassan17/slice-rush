using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>Where and when the blade went through a fruit.</summary>
    public readonly struct SliceResult
    {
        // A chord shorter than this says nothing about which way the blade went.
        private const float MinimumChordSquared = 1e-8f;

        private readonly float _centerOffset;
        private readonly bool _hasCenterOffset;

        /// <summary>Creates a result with a direction that is already a unit vector.</summary>
        /// <param name="centerOffset">How far from the fruit's centre the blade passed. Negative if it is not known.</param>
        public SliceResult(Vector2 entry, Vector2 exit, Vector2 direction, int swipeId, double time, float centerOffset = -1f)
        {
            _centerOffset = centerOffset;
            _hasCenterOffset = centerOffset >= 0f;
            Entry = entry;
            Exit = exit;
            Direction = direction;
            SwipeId = swipeId;
            Time = time;
        }

        /// <summary>Where the blade went in.</summary>
        public Vector2 Entry { get; }

        /// <summary>Where the blade came out, or where the swipe ended if it stopped inside.</summary>
        public Vector2 Exit { get; }

        /// <summary>The way the blade went, as a unit vector.</summary>
        public Vector2 Direction { get; }

        /// <summary>The swipe that made the cut.</summary>
        public int SwipeId { get; }

        /// <summary>When the blade came out, on the blade's clock.</summary>
        public double Time { get; }

        /// <summary>
        /// How far from the fruit's centre the blade passed, in world units, or -1 if the cutter did not measure it. See
        /// <see cref="SliceGeometry.CenterOffset"/>.
        /// </summary>
        public float CenterOffset => _hasCenterOffset ? _centerOffset : -1f;

        /// <summary>True if <see cref="CenterOffset"/> was measured.</summary>
        public bool HasCenterOffset => _hasCenterOffset;

        /// <summary>The unit vector at a right angle to <see cref="Direction"/> on its left. The halves move apart along it.</summary>
        public Vector2 Normal => new Vector2(-Direction.y, Direction.x);

        /// <summary>The swipe's angle in degrees, anticlockwise from the +X axis.</summary>
        public float AngleDegrees => Mathf.Atan2(Direction.y, Direction.x) * Mathf.Rad2Deg;

        /// <summary>
        /// Makes a result. The direction is from the entry to the exit. If those are almost the same place, which
        /// happens when a swipe stops just inside a fruit, the fallback direction is used.
        /// </summary>
        /// <param name="entry">Where the blade went in.</param>
        /// <param name="exit">Where it came out.</param>
        /// <param name="fallbackDirection">The blade's direction of travel, used when the chord is too short.</param>
        /// <param name="swipeId">The swipe's number.</param>
        /// <param name="time">When it came out.</param>
        /// <param name="centerOffset">How far from the fruit's centre the blade passed. Negative if it is not known.</param>
        public static SliceResult Create(
            Vector2 entry, Vector2 exit, Vector2 fallbackDirection, int swipeId, double time, float centerOffset = -1f)
        {
            Vector2 chord = exit - entry;
            Vector2 direction;
            if (chord.sqrMagnitude > MinimumChordSquared)
            {
                direction = chord.normalized;
            }
            else if (fallbackDirection.sqrMagnitude > MinimumChordSquared)
            {
                direction = fallbackDirection.normalized;
            }
            else
            {
                direction = Vector2.right;
            }

            return new SliceResult(entry, exit, direction, swipeId, time, centerOffset);
        }
    }
}
