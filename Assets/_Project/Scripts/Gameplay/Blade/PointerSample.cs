using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>What a finger or mouse button was doing at the moment of a sample.</summary>
    public enum PointerPhase
    {
        /// <summary>It has just touched the screen.</summary>
        Down = 0,

        /// <summary>It is on the screen and may have moved.</summary>
        Move = 1,

        /// <summary>It has left the screen, or the device cancelled the touch.</summary>
        Up = 2
    }

    /// <summary>One raw reading from a finger or the mouse, in screen pixels.</summary>
    public readonly struct PointerSample
    {
        /// <summary>Creates a sample.</summary>
        public PointerSample(int pointerId, PointerPhase phase, Vector2 screenPosition, double time)
        {
            PointerId = pointerId;
            Phase = phase;
            ScreenPosition = screenPosition;
            Time = time;
        }

        /// <summary>Identifies one contact, from touching the screen to leaving it.</summary>
        public int PointerId { get; }

        /// <summary>What the pointer was doing.</summary>
        public PointerPhase Phase { get; }

        /// <summary>Position in pixels, measured from the bottom left of the screen.</summary>
        public Vector2 ScreenPosition { get; }

        /// <summary>When the device took the reading, in seconds on the source's clock.</summary>
        public double Time { get; }
    }
}
