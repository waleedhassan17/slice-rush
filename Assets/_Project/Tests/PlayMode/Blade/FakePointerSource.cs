using System;
using System.Collections.Generic;
using SliceRush.Gameplay;
using UnityEngine;

namespace SliceRush.Tests.PlayMode
{
    /// <summary>
    /// Plays back a script of samples against a clock the test controls. Samples are delivered once
    /// the clock reaches their time, just as a frame receives everything that happened before it.
    /// </summary>
    public sealed class FakePointerSource : IPointerSource
    {
        private const int Capacity = 4096;

        private readonly List<PointerSample> _script = new List<PointerSample>(Capacity);
        private readonly List<int> _down = new List<int>();
        private int _next;

        public double Now { get; set; }

        public bool IsEnabled { get; private set; }

        /// <summary>Whether every scripted sample has been delivered.</summary>
        public bool IsFinished => _next == _script.Count;

        public void Add(int pointerId, PointerPhase phase, Vector2 screenPosition, double time)
        {
            if (_script.Count > 0 && time < _script[_script.Count - 1].Time)
            {
                throw new ArgumentException("Script samples in time order.");
            }

            _script.Add(new PointerSample(pointerId, phase, screenPosition, time));
        }

        /// <summary>Forgets a contact without reporting a lift, as losing focus can do.</summary>
        public void LoseContact(int pointerId)
        {
            _down.Remove(pointerId);
        }

        public void Enable()
        {
            IsEnabled = true;
        }

        public void Disable()
        {
            IsEnabled = false;
        }

        public void ReadSamples(List<PointerSample> samples)
        {
            while (_next < _script.Count && _script[_next].Time <= Now)
            {
                PointerSample sample = _script[_next++];
                samples.Add(sample);
                if (sample.Phase == PointerPhase.Down)
                {
                    _down.Add(sample.PointerId);
                }
                else if (sample.Phase == PointerPhase.Up)
                {
                    _down.Remove(sample.PointerId);
                }
            }
        }

        public bool IsDown(int pointerId)
        {
            return _down.Contains(pointerId);
        }
    }
}
