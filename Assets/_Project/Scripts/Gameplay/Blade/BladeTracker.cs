using System;
using SliceRush.Data;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Works out the blade's speed, whether it cuts, and which parts of its path did.
    /// Everything is calculated per sample from the sample's own time, never from the frame time, so
    /// the same finger movement gives the same cuts at any frame rate.
    /// </summary>
    public sealed class BladeTracker
    {
        // More than a full touch history. Doubles if a frame ever holds more.
        private const int InitialSegmentCapacity = 128;

        private BladeSegment[] _segments = new BladeSegment[InitialSegmentCapacity];
        private float _speed;
        private double _speedTime;
        private float _unmeasuredDistance;
        private bool _isFastEnough;
        private bool _isStill;

        /// <summary>The rules for speed and cutting. May change at any time.</summary>
        public BladeTuning Tuning { get; set; }

        /// <summary>The most recent points, including those of earlier swipes.</summary>
        public BladePointBuffer Points { get; } = new BladePointBuffer();

        /// <summary>Number of the current or last swipe. Goes up by one each time the finger touches.</summary>
        public int SwipeId { get; private set; }

        /// <summary>Whether the finger is on the screen.</summary>
        public bool InSwipe { get; private set; }

        /// <summary>Smoothed speed in world units per second.</summary>
        public float Speed => _isStill ? 0f : _speed;

        /// <summary>Whether the blade cuts right now.</summary>
        public bool IsCutting => _isFastEnough && !_isStill;

        /// <summary>How many segments have been cut this frame.</summary>
        public int SegmentCount { get; private set; }

        /// <summary>Starts a new frame: forgets the previous frame's segments.</summary>
        public void BeginFrame()
        {
            SegmentCount = 0;
        }

        /// <summary>Ends a frame. A finger that has sent nothing for a while counts as still.</summary>
        public void EndFrame(double now)
        {
            _isStill = now - _speedTime >= Tuning.StillTime;
        }

        /// <summary>Starts a swipe where the finger touched.</summary>
        public void BeginSwipe(Vector2 position, double time)
        {
            SwipeId++;
            InSwipe = true;
            ResetSpeed(time);
            Points.Add(new BladePoint(position, time, SwipeId));
        }

        /// <summary>
        /// Moves the blade. Adds a segment if it is fast enough to cut. Does nothing outside a swipe.
        /// </summary>
        public void MoveTo(Vector2 position, double time)
        {
            if (!InSwipe)
            {
                return;
            }

            BladePoint from = Points[0];
            float distance = Vector2.Distance(from.Position, position);
            MeasureSpeed(distance, time);
            if (distance <= 0f)
            {
                return;
            }

            var to = new BladePoint(position, time, SwipeId);
            Points.Add(to);
            if (_isFastEnough)
            {
                AddSegment(new BladeSegment(from, to, _speed));
            }
        }

        /// <summary>Ends the swipe. Its points stay until newer ones replace them.</summary>
        public void EndSwipe()
        {
            InSwipe = false;
            ResetSpeed(_speedTime);
        }

        /// <summary>Returns a view of this frame's segments, from one index up to the latest.</summary>
        public BladeSegments SegmentsFrom(int start)
        {
            return new BladeSegments(SwipeId, _segments, start, SegmentCount - start);
        }

        private void ResetSpeed(double time)
        {
            _speed = 0f;
            _speedTime = time;
            _unmeasuredDistance = 0f;
            _isFastEnough = false;
            _isStill = false;
        }

        private void MeasureSpeed(float distance, double time)
        {
            _unmeasuredDistance += distance;
            double elapsed = time - _speedTime;
            if (elapsed <= 0d)
            {
                // Two samples can share a timestamp. Their distance counts towards the next one.
                return;
            }

            // An exponential moving average with a time constant. Unlike a fixed blend per sample, it
            // gives the same result at 60 Hz and 240 Hz.
            float sampleSpeed = (float)(_unmeasuredDistance / elapsed);
            float blend = Tuning.SmoothingTime > 0f ? 1f - Mathf.Exp((float)(-elapsed / Tuning.SmoothingTime)) : 1f;
            _speed += (sampleSpeed - _speed) * blend;
            _speedTime = time;
            _unmeasuredDistance = 0f;
            _isStill = false;

            _isFastEnough = _speed > (_isFastEnough ? Tuning.StopCutSpeed : Tuning.StartCutSpeed);
        }

        private void AddSegment(BladeSegment segment)
        {
            if (SegmentCount == _segments.Length)
            {
                Array.Resize(ref _segments, SegmentCount * 2);
            }

            _segments[SegmentCount++] = segment;
        }
    }
}
