using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>A straight piece of the blade's path that cuts whatever it crosses.</summary>
    public readonly struct BladeSegment
    {
        /// <summary>Creates a segment.</summary>
        public BladeSegment(BladePoint from, BladePoint to, float speed)
        {
            From = from;
            To = to;
            Speed = speed;
        }

        /// <summary>Where and when the segment starts.</summary>
        public BladePoint From { get; }

        /// <summary>Where and when the segment ends.</summary>
        public BladePoint To { get; }

        /// <summary>Smoothed blade speed at the end of the segment, in world units per second.</summary>
        public float Speed { get; }
    }
}
