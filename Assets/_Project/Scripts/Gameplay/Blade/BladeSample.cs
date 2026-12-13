using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>One reading from the finger that controls the blade, on the Z = 0 plane.</summary>
    public readonly struct BladeSample
    {
        /// <summary>Creates a sample.</summary>
        public BladeSample(PointerPhase phase, Vector2 position, double time)
        {
            Phase = phase;
            Position = position;
            Time = time;
        }

        /// <summary>What the finger was doing.</summary>
        public PointerPhase Phase { get; }

        /// <summary>World position on the Z = 0 plane.</summary>
        public Vector2 Position { get; }

        /// <summary>When the device took the reading, in seconds.</summary>
        public double Time { get; }
    }
}
