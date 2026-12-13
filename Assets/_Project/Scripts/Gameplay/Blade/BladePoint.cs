using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>A place the blade has been.</summary>
    public readonly struct BladePoint
    {
        /// <summary>Creates a point.</summary>
        public BladePoint(Vector2 position, double time, int swipeId)
        {
            Position = position;
            Time = time;
            SwipeId = swipeId;
        }

        /// <summary>World position on the Z = 0 plane.</summary>
        public Vector2 Position { get; }

        /// <summary>When the blade was there, in seconds.</summary>
        public double Time { get; }

        /// <summary>The swipe it belongs to. Points of different swipes are never connected.</summary>
        public int SwipeId { get; }
    }
}
