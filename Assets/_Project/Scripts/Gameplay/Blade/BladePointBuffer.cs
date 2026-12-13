using System;

namespace SliceRush.Gameplay
{
    /// <summary>The blade's most recent points. Once full, each new point replaces the oldest.</summary>
    public sealed class BladePointBuffer
    {
        /// <summary>How many points are kept.</summary>
        public const int Capacity = 32;

        private readonly BladePoint[] _points = new BladePoint[Capacity];
        private int _newest = -1;

        /// <summary>How many points are stored.</summary>
        public int Count { get; private set; }

        /// <summary>Gets a point by age: 0 is the newest, <see cref="Count"/> - 1 the oldest.</summary>
        public BladePoint this[int age]
        {
            get
            {
                if (age < 0 || age >= Count)
                {
                    throw new ArgumentOutOfRangeException(nameof(age));
                }

                return _points[(_newest - age + Capacity) % Capacity];
            }
        }

        /// <summary>Adds a point, dropping the oldest one if the buffer is full.</summary>
        public void Add(BladePoint point)
        {
            _newest = (_newest + 1) % Capacity;
            _points[_newest] = point;
            Count = Math.Min(Count + 1, Capacity);
        }

        /// <summary>Removes every point.</summary>
        public void Clear()
        {
            Count = 0;
        }
    }
}
