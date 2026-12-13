using System;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>Published when a finger touches the screen and starts a swipe.</summary>
    public readonly struct BladeStarted
    {
        /// <summary>Creates the event.</summary>
        public BladeStarted(int swipeId, Vector2 position)
        {
            SwipeId = swipeId;
            Position = position;
        }

        /// <summary>The new swipe's number.</summary>
        public int SwipeId { get; }

        /// <summary>World position on the Z = 0 plane.</summary>
        public Vector2 Position { get; }
    }

    /// <summary>Published when the finger lifts or is lost. Follows the swipe's last segments.</summary>
    public readonly struct BladeEnded
    {
        /// <summary>Creates the event.</summary>
        public BladeEnded(int swipeId)
        {
            SwipeId = swipeId;
        }

        /// <summary>The number of the swipe that ended.</summary>
        public int SwipeId { get; }
    }

    /// <summary>
    /// Published with the path a swipe cut this frame. Not published if it was too slow to cut.
    /// The segments are only valid during the call: copy any that are needed later.
    /// </summary>
    public readonly struct BladeSegments
    {
        private readonly BladeSegment[] _segments;
        private readonly int _start;

        /// <summary>Creates a view over part of an array.</summary>
        public BladeSegments(int swipeId, BladeSegment[] segments, int start, int count)
        {
            SwipeId = swipeId;
            Count = count;
            _segments = segments;
            _start = start;
        }

        /// <summary>The swipe the segments belong to.</summary>
        public int SwipeId { get; }

        /// <summary>How many segments there are.</summary>
        public int Count { get; }

        /// <summary>Gets a segment, oldest first.</summary>
        public BladeSegment this[int index]
        {
            get
            {
                if (index < 0 || index >= Count)
                {
                    throw new ArgumentOutOfRangeException(nameof(index));
                }

                return _segments[_start + index];
            }
        }
    }
}
