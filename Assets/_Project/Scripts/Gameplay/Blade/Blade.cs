using System.Collections.Generic;
using SliceRush.Core;
using SliceRush.Data;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// The player's blade. Feeds the finger's path to a <see cref="BladeTracker"/> and publishes
    /// <see cref="BladeStarted"/>, <see cref="BladeSegments"/> and <see cref="BladeEnded"/>, in that
    /// order, for each swipe.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BladeInput))]
    public sealed class Blade : MonoBehaviour
    {
        // After BladeInput and before everything that reacts to the blade.
        private const int ExecutionOrder = -50;

        [SerializeField] private BladeSettings _settings;

        private readonly BladeTracker _tracker = new BladeTracker();
        private BladeInput _input;
        private int _publishedSegments;

        /// <summary>The asset with the blade's tunable values.</summary>
        public BladeSettings Settings => _settings;

        /// <summary>The blade's most recent points, newest first.</summary>
        public BladePointBuffer Points => _tracker.Points;

        /// <summary>Number of the current or last swipe. 0 before the first touch.</summary>
        public int SwipeId => _tracker.SwipeId;

        /// <summary>Smoothed speed in world units per second.</summary>
        public float Speed => _tracker.Speed;

        /// <summary>Whether the blade cuts right now.</summary>
        public bool IsCutting => _tracker.IsCutting;

        /// <summary>
        /// Every segment cut this frame. If two swipes fit in one frame, the points tell them apart.
        /// </summary>
        public BladeSegments Segments => _tracker.SegmentsFrom(0);

        /// <summary>The time of this frame, on the same clock as the points.</summary>
        public double Now => _input.Now;

        private void Awake()
        {
            _input = GetComponent<BladeInput>();
        }

        private void OnDisable()
        {
            EndSwipe();
            _tracker.BeginFrame();
            _tracker.Points.Clear();
            _publishedSegments = 0;
        }

        private void Update()
        {
            _tracker.Tuning = _settings.Tuning;
            _tracker.BeginFrame();
            _publishedSegments = 0;

            IReadOnlyList<BladeSample> samples = _input.Samples;
            for (int i = 0; i < samples.Count; i++)
            {
                Apply(samples[i]);
            }

            if (!_input.IsTracking)
            {
                // Does nothing after a normal lift. Covers a finger that was lost without one.
                EndSwipe();
            }

            _tracker.EndFrame(_input.Now);
            PublishSegments();
        }

        private void Apply(BladeSample sample)
        {
            switch (sample.Phase)
            {
                case PointerPhase.Down:
                    _tracker.BeginSwipe(sample.Position, sample.Time);
                    EventBus.Publish(new BladeStarted(_tracker.SwipeId, sample.Position));
                    break;
                case PointerPhase.Move:
                    _tracker.MoveTo(sample.Position, sample.Time);
                    break;
                case PointerPhase.Up:
                    _tracker.MoveTo(sample.Position, sample.Time);
                    EndSwipe();
                    break;
            }
        }

        private void EndSwipe()
        {
            PublishSegments();

            // Checked after publishing, because a listener may have switched the blade off.
            if (_tracker.InSwipe)
            {
                _tracker.EndSwipe();
                EventBus.Publish(new BladeEnded(_tracker.SwipeId));
            }
        }

        // Called at the end of each swipe and of each frame, so one event never mixes two swipes.
        private void PublishSegments()
        {
            int start = _publishedSegments;
            if (_tracker.SegmentCount > start)
            {
                _publishedSegments = _tracker.SegmentCount;
                EventBus.Publish(_tracker.SegmentsFrom(start));
            }
        }
    }
}
