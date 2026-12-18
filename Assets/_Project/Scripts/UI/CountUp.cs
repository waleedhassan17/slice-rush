using System;

namespace SliceRush.UI
{
    /// <summary>
    /// A number that counts up to a target over a time, quickly at first and slowing at the end. Pure: the caller
    /// says how much time has passed, so it is the same at any frame rate.
    /// </summary>
    public sealed class CountUp
    {
        private int _target;
        private float _duration;
        private float _elapsed;

        /// <summary>The number to show now.</summary>
        public int Value { get; private set; }

        /// <summary>True once it has reached the target.</summary>
        public bool IsDone { get; private set; } = true;

        /// <summary>How far through it is, from 0 to 1.</summary>
        public float Progress => IsDone ? 1f : _elapsed / _duration;

        /// <summary>Starts counting from 0.</summary>
        /// <param name="target">The number to reach. Below 0 counts as 0.</param>
        /// <param name="durationSeconds">How long it takes. 0 or less jumps straight to the target.</param>
        public void Begin(int target, float durationSeconds)
        {
            _target = Math.Max(0, target);
            _duration = durationSeconds;
            _elapsed = 0f;
            Value = 0;
            IsDone = false;
            if (_duration <= 0f || _target == 0)
            {
                Finish();
            }
        }

        /// <summary>Moves it on in time. Returns true if <see cref="Value"/> changed.</summary>
        public bool Advance(float deltaSeconds)
        {
            if (IsDone)
            {
                return false;
            }

            _elapsed += Math.Max(0f, deltaSeconds);
            if (_elapsed >= _duration)
            {
                int before = Value;
                Finish();
                return Value != before;
            }

            float remaining = 1f - (_elapsed / _duration);
            float eased = 1f - (remaining * remaining * remaining);
            int next = (int)Math.Round(_target * eased);
            if (next == Value)
            {
                return false;
            }

            Value = next;
            return true;
        }

        /// <summary>Jumps to the target.</summary>
        public void Finish()
        {
            Value = _target;
            _elapsed = _duration;
            IsDone = true;
        }
    }
}
