using System;
using System.Collections.Generic;
using NUnit.Framework;
using SliceRush.Data;
using SliceRush.Gameplay;
using UnityEngine;

namespace SliceRush.Tests.EditMode
{
    public sealed class BladeTrackerTests
    {
        private const float StartSpeed = 10f;
        private const float StopSpeed = 7f;
        private const float SmoothingTime = 0.025f;
        private const float StillTime = 0.05f;
        private const double TouchInterval = 1d / 120d;

        private BladeTracker _tracker;
        private double _time;
        private Vector2 _position;

        [SetUp]
        public void SetUp()
        {
            _tracker = NewTracker(SmoothingTime);
            _time = 5d;
            _position = Vector2.zero;
        }

        [Test]
        public void SpeedIsDistanceOverTimeWithoutSmoothing()
        {
            _tracker = NewTracker(0f);
            _tracker.BeginSwipe(Vector2.zero, 1d);
            _tracker.MoveTo(new Vector2(3f, 4f), 1.1);
            Assert.That(_tracker.Speed, Is.EqualTo(50f).Within(0.001f));

            _tracker.MoveTo(new Vector2(3f, 6f), 1.2);
            Assert.That(_tracker.Speed, Is.EqualTo(20f).Within(0.001f));
        }

        [Test]
        public void SmoothedSpeedSettlesOnTheRealSpeed()
        {
            Touch();
            Move(speed: 30f, samples: 1);
            Assert.That(_tracker.Speed, Is.EqualTo(30f * (1f - Mathf.Exp(-(float)TouchInterval / SmoothingTime))).Within(0.01f));

            Move(speed: 30f, samples: 40);
            Assert.That(_tracker.Speed, Is.EqualTo(30f).Within(0.01f));
        }

        [TestCase(60)]
        [TestCase(120)]
        [TestCase(240)]
        public void SmoothingDoesNotDependOnTheTouchRate(int samplesPerSecond)
        {
            _tracker.BeginSwipe(Vector2.zero, 0d);
            int samples = samplesPerSecond / 20;
            for (int i = 1; i <= samples; i++)
            {
                double time = i / (double)samplesPerSecond;
                _tracker.MoveTo(new Vector2((float)(30d * time), 0f), time);
            }

            // 50 ms at 30 units per second, which is two time constants.
            Assert.That(_tracker.Speed, Is.EqualTo(30f * (1f - Mathf.Exp(-2f))).Within(0.01f));
        }

        [Test]
        public void SamplesThatShareATimestampKeepTheirDistance()
        {
            _tracker = NewTracker(0f);
            _tracker.BeginSwipe(Vector2.zero, 1d);
            _tracker.MoveTo(new Vector2(1f, 0f), 1d);
            Assert.That(_tracker.Speed, Is.Zero);

            _tracker.MoveTo(new Vector2(2f, 0f), 1.1);
            Assert.That(_tracker.Speed, Is.EqualTo(20f).Within(0.001f));
        }

        [Test]
        public void CuttingStartsAboveTheStartSpeedOnly()
        {
            Touch();
            Move(speed: StartSpeed - 0.5f, samples: 60);
            Assert.That(_tracker.IsCutting, Is.False);

            Move(speed: StartSpeed + 0.5f, samples: 60);
            Assert.That(_tracker.IsCutting, Is.True);
        }

        [Test]
        public void CuttingContinuesUntilTheStopSpeed()
        {
            Touch();
            Move(speed: 20f, samples: 30);
            Move(speed: StopSpeed + 0.5f, samples: 60);
            Assert.That(_tracker.IsCutting, Is.True);

            Move(speed: StopSpeed - 0.5f, samples: 60);
            Assert.That(_tracker.IsCutting, Is.False);
        }

        [Test]
        public void CuttingDoesNotFlickerAroundTheStartSpeed()
        {
            Touch();
            int changes = 0;
            bool wasCutting = false;
            for (int i = 0; i < 400; i++)
            {
                Move(speed: StartSpeed + (i / 6 % 2 == 0 ? 2f : -2f), samples: 1);
                if (_tracker.IsCutting != wasCutting)
                {
                    wasCutting = _tracker.IsCutting;
                    changes++;
                }
            }

            Assert.That(wasCutting, Is.True);
            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void AFingerThatSendsNothingCountsAsStill()
        {
            Touch();
            Move(speed: 30f, samples: 20);

            _tracker.EndFrame(_time + StillTime - 0.01);
            Assert.That(_tracker.IsCutting, Is.True);

            _tracker.EndFrame(_time + StillTime + 0.01);
            Assert.That(_tracker.IsCutting, Is.False);
            Assert.That(_tracker.Speed, Is.Zero);
        }

        [Test]
        public void EachTouchGetsTheNextSwipeId()
        {
            Assert.That(_tracker.SwipeId, Is.Zero);
            for (int expected = 1; expected <= 3; expected++)
            {
                Touch();
                Move(speed: 30f, samples: 3);
                Assert.That(_tracker.SwipeId, Is.EqualTo(expected));
                Assert.That(_tracker.InSwipe, Is.True);

                _tracker.EndSwipe();
                Assert.That(_tracker.SwipeId, Is.EqualTo(expected));
                Assert.That(_tracker.InSwipe, Is.False);
            }
        }

        [Test]
        public void SegmentsJoinUpAcrossAFrameBoundary()
        {
            Touch();
            Move(speed: 40f, samples: 10);

            _tracker.BeginFrame();
            Assert.That(_tracker.SegmentCount, Is.Zero);
            Vector2 lastPointOfThePreviousFrame = _position;
            Move(speed: 40f, samples: 3);

            BladeSegments segments = _tracker.SegmentsFrom(0);
            Assert.That(segments.Count, Is.EqualTo(3));
            Assert.That(segments[0].From.Position, Is.EqualTo(lastPointOfThePreviousFrame));
            Assert.That(segments[1].From.Position, Is.EqualTo(segments[0].To.Position));
            Assert.That(segments[2].From.Position, Is.EqualTo(segments[1].To.Position));
            Assert.That(segments[2].To.Position, Is.EqualTo(_position));
            Assert.That(segments[2].To.Time, Is.EqualTo(_time));
        }

        [Test]
        public void NoSegmentJoinsTwoSwipes()
        {
            _tracker.BeginFrame();
            Touch();
            Move(speed: 40f, samples: 10);
            _tracker.EndSwipe();

            _position = new Vector2(-6f, 3f);
            Touch();
            Move(speed: 40f, samples: 10);

            BladeSegments segments = _tracker.SegmentsFrom(0);
            Assert.That(segments.Count, Is.GreaterThan(10));
            for (int i = 0; i < segments.Count; i++)
            {
                Assert.That(segments[i].From.SwipeId, Is.EqualTo(segments[i].To.SwipeId), $"Segment {i}");
            }
        }

        [Test]
        public void ANewSwipeStartsFromRest()
        {
            Touch();
            Move(speed: 40f, samples: 10);
            _tracker.EndSwipe();
            Assert.That(_tracker.IsCutting, Is.False);

            _tracker.BeginFrame();
            Touch();
            Move(speed: 5f, samples: 5);
            Assert.That(_tracker.IsCutting, Is.False);
            Assert.That(_tracker.SegmentCount, Is.Zero);
        }

        [Test]
        public void MovingWithoutATouchDoesNothing()
        {
            _tracker.MoveTo(Vector2.one, 1d);
            Assert.That(_tracker.Points.Count, Is.Zero);
        }

        [Test]
        public void MoreSegmentsThanExpectedAreAllKept()
        {
            Touch();
            Move(speed: 40f, samples: 10);
            _tracker.BeginFrame();
            Move(speed: 40f, samples: 300);
            Assert.That(_tracker.SegmentCount, Is.EqualTo(300));
        }

        [Test]
        public void TheSameTouchesGiveTheSameCutsAtEveryFrameRate()
        {
            List<string> at30 = CutsAt(30);
            Assert.That(at30.Count, Is.GreaterThan(20));
            Assert.That(CutsAt(60), Is.EqualTo(at30));
            Assert.That(CutsAt(120), Is.EqualTo(at30));
            Assert.That(CutsAt(7), Is.EqualTo(at30), "Even a badly stuttering game must cut the same.");
        }

        [Test]
        public void HigherSensitivityNeedsLessSpeed()
        {
            BladeSettings settings = ScriptableObject.CreateInstance<BladeSettings>();
            try
            {
                float normal = settings.Tuning.StartCutSpeed;
                Assert.That(settings.Tuning.StopCutSpeed, Is.LessThan(normal));

                settings.Sensitivity = 2f;
                Assert.That(settings.Tuning.StartCutSpeed, Is.EqualTo(normal * 0.5f).Within(0.001f));

                settings.Sensitivity = 100f;
                Assert.That(settings.Sensitivity, Is.EqualTo(2f), "Out-of-range values are clamped.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(settings);
            }
        }

        // Plays one second of a 120 Hz touch that speeds up, slows down and turns, split into frames.
        private static List<string> CutsAt(int framesPerSecond)
        {
            BladeTracker tracker = NewTracker(SmoothingTime);
            var cuts = new List<string>();
            tracker.BeginSwipe(Vector2.zero, 0d);
            int sample = 1;
            for (int frame = 1; frame <= framesPerSecond; frame++)
            {
                double now = frame / (double)framesPerSecond;
                tracker.BeginFrame();
                for (; sample <= 120 && sample * TouchInterval <= now + 1e-9; sample++)
                {
                    double time = sample * TouchInterval;
                    tracker.MoveTo(WavyPath(time), time);
                }

                tracker.EndFrame(now);
                BladeSegments segments = tracker.SegmentsFrom(0);
                for (int i = 0; i < segments.Count; i++)
                {
                    BladeSegment segment = segments[i];
                    cuts.Add(FormattableString.Invariant(
                        $"{segment.From.Time:R} {segment.From.Position.x:R} > {segment.To.Time:R} {segment.To.Position.x:R} @ {segment.Speed:R}"));
                }
            }

            return cuts;
        }

        private static Vector2 WavyPath(double time)
        {
            float t = (float)time;
            return new Vector2(5f * Mathf.Sin(t * 9f), 2f * Mathf.Sin(t * 4f));
        }

        private static BladeTracker NewTracker(float smoothingTime)
        {
            return new BladeTracker { Tuning = new BladeTuning(StartSpeed, StopSpeed, smoothingTime, StillTime) };
        }

        private void Touch()
        {
            _time += TouchInterval;
            _tracker.BeginSwipe(_position, _time);
        }

        private void Move(float speed, int samples)
        {
            for (int i = 0; i < samples; i++)
            {
                _time += TouchInterval;
                _position += new Vector2((float)(speed * TouchInterval), 0f);
                _tracker.MoveTo(_position, _time);
            }
        }
    }
}
