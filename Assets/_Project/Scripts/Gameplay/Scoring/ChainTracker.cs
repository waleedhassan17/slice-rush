using System;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>What a finished Slice Chain adds up to.</summary>
    public readonly struct ChainResult
    {
        /// <summary>Creates the result.</summary>
        public ChainResult(int count, Vector2 centroid, int swipeId, double endTime)
        {
            Count = count;
            Centroid = centroid;
            SwipeId = swipeId;
            EndTime = endTime;
        }

        /// <summary>How many fruit the chain cut.</summary>
        public int Count { get; }

        /// <summary>The average place of its cuts.</summary>
        public Vector2 Centroid { get; }

        /// <summary>The swipe that made the chain.</summary>
        public int SwipeId { get; }

        /// <summary>When its last fruit was cut, on the blade's clock.</summary>
        public double EndTime { get; }
    }

    /// <summary>
    /// Groups the cuts of one swipe into Slice Chains. A cut joins the open chain when it is of the same swipe and comes
    /// no more than the window after the one before it; otherwise the open chain closes and the cut starts a new one.
    /// A chain also closes when its swipe ends, when the window passes with no new cut, and when a bomb is cut. A chain
    /// of at least <see cref="Minimum"/> fruit is reported once, through <see cref="Completed"/>, as it closes; a shorter
    /// one is dropped without a word. Pure C#: the caller says what happened and when.
    /// </summary>
    public sealed class ChainTracker
    {
        private float _window;
        private int _minimum;
        private bool _isOpen;
        private int _swipeId;
        private int _count;
        private double _lastTime;
        private float _sumX;
        private float _sumY;

        /// <summary>Creates a tracker.</summary>
        /// <param name="window">The longest gap that still joins, in seconds. A gap of exactly this joins.</param>
        /// <param name="minimum">How many fruit make a chain.</param>
        public ChainTracker(float window, int minimum)
        {
            Configure(window, minimum);
        }

        /// <summary>Raised once for each chain of at least the minimum, as it closes.</summary>
        public event Action<ChainResult> Completed;

        /// <summary>The longest gap that still joins, in seconds.</summary>
        public float Window => _window;

        /// <summary>How many fruit make a chain.</summary>
        public int Minimum => _minimum;

        /// <summary>How many fruit the open chain has so far. 0 when none is open.</summary>
        public int Length => _isOpen ? _count : 0;

        /// <summary>The swipe the open chain belongs to. Meaningful while <see cref="Length"/> is above 0.</summary>
        public int OpenSwipeId => _swipeId;

        /// <summary>Changes the numbers. An open chain keeps going under the new ones.</summary>
        public void Configure(float window, int minimum)
        {
            _window = window;
            _minimum = minimum;
        }

        /// <summary>A fruit was cut.</summary>
        /// <param name="swipeId">The swipe that cut it.</param>
        /// <param name="time">When, on the blade's clock, in seconds.</param>
        /// <param name="position">Where the fruit was.</param>
        /// <returns>How long the chain is now, this fruit included: 1 if it started a new one.</returns>
        public int RegisterSlice(int swipeId, double time, Vector2 position)
        {
            if (_isOpen && (swipeId != _swipeId || time - _lastTime > _window))
            {
                Close();
            }

            if (!_isOpen)
            {
                _isOpen = true;
                _swipeId = swipeId;
                _count = 0;
                _sumX = 0f;
                _sumY = 0f;
            }

            _count++;
            _sumX += position.x;
            _sumY += position.y;
            _lastTime = time;
            return _count;
        }

        /// <summary>A bomb was cut. It ends the open chain, and the next fruit starts a new one.</summary>
        public void RegisterBreak()
        {
            Close();
        }

        /// <summary>
        /// A swipe ended, so none of its cuts are still to come. Closes the open chain if it is that swipe's. Call it once
        /// the frame's cuts have been counted: a swipe that stops inside a fruit cuts it just after it ends.
        /// </summary>
        public void EndSwipe(int swipeId)
        {
            if (_isOpen && swipeId == _swipeId)
            {
                Close();
            }
        }

        /// <summary>Closes the open chain if the window has passed since its last cut.</summary>
        /// <param name="now">The time on the blade's clock.</param>
        public void Tick(double now)
        {
            if (_isOpen && now - _lastTime > _window)
            {
                Close();
            }
        }

        /// <summary>Forgets the open chain without reporting it, for a new run.</summary>
        public void Reset()
        {
            _isOpen = false;
            _count = 0;
            _sumX = 0f;
            _sumY = 0f;
        }

        private void Close()
        {
            if (!_isOpen)
            {
                return;
            }

            int count = _count;
            var result = new ChainResult(count, new Vector2(_sumX / count, _sumY / count), _swipeId, _lastTime);
            Reset();
            if (count >= _minimum)
            {
                Completed?.Invoke(result);
            }
        }
    }
}
