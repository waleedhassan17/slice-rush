using System;

namespace SliceRush.UI
{
    /// <summary>
    /// Measures frame rate over the last second or so of frames: the average, the worst frame and the "1% low" (the
    /// average rate of the slowest hundredth of the frames). Pure and allocation-free. Feed it every frame with
    /// <see cref="Record"/> and read the numbers now and then.
    /// </summary>
    public sealed class FpsCounter
    {
        private const int Capacity = 512;

        private readonly float[] _frames = new float[Capacity];
        private readonly float[] _sorted = new float[Capacity];
        private readonly float _windowSeconds;
        private int _head;
        private int _count;
        private float _sum;

        /// <summary>Creates a counter.</summary>
        /// <param name="windowSeconds">How much recent time the numbers cover.</param>
        public FpsCounter(float windowSeconds = 1f)
        {
            _windowSeconds = Math.Max(0.1f, windowSeconds);
        }

        /// <summary>How many frames are in the window.</summary>
        public int FrameCount => _count;

        /// <summary>Frames a second, on average over the window. 0 with no frames.</summary>
        public float Fps => _sum > 0f ? _count / _sum : 0f;

        /// <summary>The longest frame in the window, in seconds. 0 with no frames.</summary>
        public float WorstFrameSeconds
        {
            get
            {
                float worst = 0f;
                for (int i = 0; i < _count; i++)
                {
                    worst = Math.Max(worst, _frames[(_head + i) % Capacity]);
                }

                return worst;
            }
        }

        /// <summary>The frame rate of the slowest 1% of the frames in the window, at least one frame. 0 with no frames.</summary>
        public float OnePercentLowFps
        {
            get
            {
                if (_count == 0)
                {
                    return 0f;
                }

                for (int i = 0; i < _count; i++)
                {
                    _sorted[i] = _frames[(_head + i) % Capacity];
                }

                Array.Sort(_sorted, 0, _count);
                int worstCount = Math.Max(1, (int)Math.Ceiling(_count * 0.01d));
                float total = 0f;
                for (int i = 0; i < worstCount; i++)
                {
                    total += _sorted[_count - 1 - i];
                }

                return total > 0f ? worstCount / total : 0f;
            }
        }

        /// <summary>Adds a frame. Frames that are zero or negative in length are ignored.</summary>
        /// <param name="frameSeconds">How long the frame took.</param>
        public void Record(float frameSeconds)
        {
            if (!(frameSeconds > 0f) || float.IsInfinity(frameSeconds))
            {
                return;
            }

            if (_count == Capacity)
            {
                DropOldest();
            }

            _frames[(_head + _count) % Capacity] = frameSeconds;
            _count++;
            _sum += frameSeconds;

            // Keep only the window, but never drop the frame just added.
            while (_count > 1 && _sum - _frames[_head] >= _windowSeconds)
            {
                DropOldest();
            }
        }

        /// <summary>Forgets every frame.</summary>
        public void Clear()
        {
            _head = 0;
            _count = 0;
            _sum = 0f;
        }

        private void DropOldest()
        {
            _sum -= _frames[_head];
            _head = (_head + 1) % Capacity;
            _count--;
            if (_count == 0)
            {
                _sum = 0f;
            }
        }
    }
}
