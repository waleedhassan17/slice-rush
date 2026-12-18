using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SliceRush.Core;
using SliceRush.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SliceRush.Tests.PlayMode
{
    /// <summary>Swipes with the real Blade prefab in the Game scene. Only the finger is scripted.</summary>
    public sealed class BladeTests
    {
        private const double TouchInterval = 1d / 120d;

        private readonly List<string> _events = new List<string>();
        private readonly List<BladeSegment> _segments = new List<BladeSegment>();
        private FakePointerSource _source;
        private Blade _blade;
        private MeshFilter _trail;
        private double _scriptTime;
        private int _pointerId;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SceneManager.LoadScene("Game");
            yield return null;

            // The scene launches fruit by itself, and a swipe would cut them. These tests are about the blade alone.
            QuietScene.Apply();
            var spawner = Object.FindAnyObjectByType<TemporarySpawner>();
            spawner.StopSpawning();
            spawner.ClearAll();

            _blade = Object.FindAnyObjectByType<Blade>();
            _trail = _blade.GetComponentInChildren<MeshFilter>();
            StartScript();

            _events.Clear();
            _segments.Clear();
            EventBus.Subscribe<BladeStarted>(OnStarted);
            EventBus.Subscribe<BladeSegments>(OnSegments);
            EventBus.Subscribe<BladeEnded>(OnEnded);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<BladeStarted>(OnStarted);
            EventBus.Unsubscribe<BladeSegments>(OnSegments);
            EventBus.Unsubscribe<BladeEnded>(OnEnded);
            EventBus.Unsubscribe<BladeSegments>(AllocateSomething);
            EventBus.Unsubscribe<BladeSegments>(SwitchBladeOff);
        }

        [UnityTest]
        public IEnumerator AFastSwipeCuts()
        {
            Swipe(new Vector2(-5f, -1f), new Vector2(5f, 1f), 0.15);
            yield return Play(60);

            Assert.That(_segments.Count, Is.GreaterThan(10));
            Assert.That(_segments[_segments.Count - 1].To.Position.x, Is.EqualTo(5f).Within(0.01f));
            Assert.That(_events.First(), Is.EqualTo("started 1"));
            Assert.That(_events.Last(), Is.EqualTo("ended 1"));
            Assert.That(_events.Skip(1).Take(_events.Count - 2), Is.All.EqualTo("segments 1"));
            for (int i = 1; i < _segments.Count; i++)
            {
                Assert.That(_segments[i].From.Position, Is.EqualTo(_segments[i - 1].To.Position), $"Gap before segment {i}");
            }
        }

        [UnityTest]
        public IEnumerator ASlowDragCutsNothing()
        {
            Swipe(new Vector2(-1f, 0f), new Vector2(2f, 0f), 1.0);
            yield return Play(60);

            Assert.That(_segments, Is.Empty);
            Assert.That(_events, Is.EqualTo(new[] { "started 1", "ended 1" }));
        }

        [UnityTest]
        public IEnumerator NothingJoinsALiftToTheNextTouch([Values(10, 30, 60)] int framesPerSecond)
        {
            // The second touch comes 8 ms after the lift, on the other side of the screen.
            Swipe(new Vector2(-5f, -2f), new Vector2(-1f, -2f), 0.1);
            Swipe(new Vector2(5f, 2f), new Vector2(1f, 2f), 0.1);

            double end = _scriptTime + 0.05;
            bool sawBothTrails = false;
            while (_source.Now < end)
            {
                // The test resumes before LateUpdate, so it looks at the mesh of the frame before.
                yield return Frame(framesPerSecond);
                sawBothTrails |= LongestTrailTriangle(out bool hasLowerTrail, out bool hasUpperTrail) > 0f
                    && hasLowerTrail && hasUpperTrail;
                Assert.That(LongestTrailTriangle(out _, out _), Is.LessThan(3f), "The trail draws a stray line.");
            }

            Assert.That(sawBothTrails, Is.True, "The old trail should still be fading when the new one starts.");
            Assert.That(_segments.Select(segment => segment.From.SwipeId).Distinct(), Is.EqualTo(new[] { 1, 2 }));
            foreach (BladeSegment segment in _segments)
            {
                Assert.That(segment.From.SwipeId, Is.EqualTo(segment.To.SwipeId));
                Assert.That(Vector2.Distance(segment.From.Position, segment.To.Position), Is.LessThan(1f));
            }
        }

        [UnityTest]
        public IEnumerator TheSameSwipeCutsTheSameAt30And60And120Fps()
        {
            var results = new List<List<string>>();
            foreach (int framesPerSecond in new[] { 30, 60, 120 })
            {
                StartScript();
                _events.Clear();
                _segments.Clear();
                Swipe(new Vector2(-5f, -2f), new Vector2(4f, 2f), 0.2);
                Swipe(new Vector2(2f, 0f), new Vector2(0f, 0f), 0.4);
                Swipe(new Vector2(4f, 3f), new Vector2(-4f, -3f), 0.25);
                yield return Play(framesPerSecond);
                results.Add(_segments.Select(Describe).ToList());
            }

            Assert.That(results[0].Count, Is.GreaterThan(30));
            Assert.That(results[1], Is.EqualTo(results[0]), "60 fps differs from 30 fps.");
            Assert.That(results[2], Is.EqualTo(results[0]), "120 fps differs from 30 fps.");
        }

        [UnityTest]
        public IEnumerator TheTrailDisappearsAfterTheLift()
        {
            var renderer = _trail.GetComponent<MeshRenderer>();
            Swipe(new Vector2(-5f, 0f), new Vector2(5f, 0f), 0.2);

            bool wasVisible = false;
            while (!_source.IsFinished)
            {
                yield return Frame(60);
                wasVisible |= renderer.enabled;
            }

            Assert.That(wasVisible, Is.True);

            double gone = _source.Now + _blade.Settings.TrailLifetime + 0.05;
            while (_source.Now < gone)
            {
                yield return Frame(60);
            }

            yield return Frame(60);
            Assert.That(renderer.enabled, Is.False);
        }

        [UnityTest]
        public IEnumerator SwitchingTheBladeOffEndsTheSwipeOnce()
        {
            EventBus.Subscribe<BladeSegments>(SwitchBladeOff);
            Swipe(new Vector2(-5f, 0f), new Vector2(5f, 0f), 0.2);
            yield return Play(60);

            Assert.That(_events.Count(name => name == "ended 1"), Is.EqualTo(1));
            Assert.That(_events.Count(name => name == "segments 1"), Is.EqualTo(1), "It must stop at once.");
            Assert.That(_blade.Points.Count, Is.Zero);
        }

        [UnityTest]
        public IEnumerator TheDebugViewCanBeSwitchedOnAndOffDuringASwipe()
        {
            BladeDebugDraw debugDraw = _blade.GetComponent<BladeDebugDraw>();
            Assert.That(debugDraw.enabled, Is.False, "It must be off by default.");

            Swipe(new Vector2(-5f, 0f), new Vector2(5f, 0f), 0.4);
            for (int i = 0; !_source.IsFinished; i++)
            {
                debugDraw.enabled = i % 10 < 5;
                yield return Frame(60);
            }

            // Any error logged on the way fails the test by itself.
            Assert.That(_segments.Count, Is.GreaterThan(10));
        }

        [UnityTest]
        public IEnumerator ThreeHundredFramesOfSwipingAllocateNothing()
        {
            var meter = new AllocationMeter();
            yield return MeasureSwiping(meter, 300);

            Assert.That(meter.Measurements, Is.EqualTo(600), "Update and LateUpdate of every frame.");
            Assert.That(_blade.SwipeId, Is.GreaterThan(10));
            Assert.That(meter.Allocations, Is.Zero);
        }

        [UnityTest]
        public IEnumerator TheAllocationMeterNoticesGarbage()
        {
            EventBus.Subscribe<BladeSegments>(AllocateSomething);
            var meter = new AllocationMeter();
            yield return MeasureSwiping(meter, 60);

            Assert.That(meter.Allocations, Is.GreaterThan(0));
        }

        // Swipes back and forth while the probes measure everything that runs in Update and LateUpdate.
        private IEnumerator MeasureSwiping(AllocationMeter meter, int frames)
        {
            const int WarmUpFrames = 90;
            const int FramesPerSecond = 60;
            double end = _scriptTime + ((WarmUpFrames + frames + 10d) / FramesPerSecond);
            for (int i = 0; _scriptTime < end; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                Swipe(new Vector2(-5f * side, -2f), new Vector2(5f * side, 2f), 0.2);
            }

            // These record lists of their own, which would count as garbage.
            EventBus.Unsubscribe<BladeStarted>(OnStarted);
            EventBus.Unsubscribe<BladeSegments>(OnSegments);
            EventBus.Unsubscribe<BladeEnded>(OnEnded);

            var probes = new GameObject("Probes");
            AllocationProbeStart first = probes.AddComponent<AllocationProbeStart>();
            AllocationProbeEnd last = probes.AddComponent<AllocationProbeEnd>();

            // The first frames compile code and create event channels, which happens only once.
            for (int i = 0; i < WarmUpFrames; i++)
            {
                yield return Frame(FramesPerSecond);
            }

            // The test resumes between Update and LateUpdate, so both probes switch on and off together.
            first.Meter = meter;
            last.Meter = meter;
            for (int i = 0; i < frames; i++)
            {
                yield return Frame(FramesPerSecond);
            }

            first.Meter = null;
            last.Meter = null;
        }

        private void StartScript()
        {
            _source = new FakePointerSource { Now = 1d };
            _scriptTime = 1.01;
            _blade.GetComponent<BladeInput>().UseSource(_source);
        }

        // Scripts a straight swipe at constant speed on a 120 Hz touchscreen, then an 8 ms pause.
        private void Swipe(Vector2 from, Vector2 to, double duration)
        {
            _pointerId++;
            int samples = (int)Math.Round(duration / TouchInterval);
            for (int i = 0; i <= samples; i++)
            {
                PointerPhase phase = i == 0 ? PointerPhase.Down : i == samples ? PointerPhase.Up : PointerPhase.Move;
                Vector3 world = Vector2.Lerp(from, to, i / (float)samples);
                _source.Add(_pointerId, phase, Camera.main.WorldToScreenPoint(world), _scriptTime);
                _scriptTime += TouchInterval;
            }
        }

        private IEnumerator Play(int framesPerSecond)
        {
            while (!_source.IsFinished)
            {
                yield return Frame(framesPerSecond);
            }

            yield return Frame(framesPerSecond);
        }

        private object Frame(int framesPerSecond)
        {
            _source.Now += 1d / framesPerSecond;
            return null;
        }

        private float LongestTrailTriangle(out bool hasLowerTrail, out bool hasUpperTrail)
        {
            hasLowerTrail = false;
            hasUpperTrail = false;
            if (!_trail.GetComponent<MeshRenderer>().enabled)
            {
                return 0f;
            }

            Vector3[] vertices = _trail.sharedMesh.vertices;
            int[] indices = _trail.sharedMesh.GetIndices(0);
            float longest = 0f;
            for (int i = 0; i < indices.Length; i += 3)
            {
                Vector3 a = vertices[indices[i]];
                Vector3 b = vertices[indices[i + 1]];
                Vector3 c = vertices[indices[i + 2]];
                longest = Mathf.Max(longest, (a - b).magnitude, (b - c).magnitude, (c - a).magnitude);
                hasLowerTrail |= a.y < 0f;
                hasUpperTrail |= a.y > 0f;
            }

            return longest;
        }

        private static string Describe(BladeSegment segment)
        {
            return FormattableString.Invariant(
                $"{segment.From.Time:F4} {segment.From.Position} > {segment.To.Time:F4} {segment.To.Position} @ {segment.Speed:F3}");
        }

        private void OnStarted(BladeStarted message) => _events.Add($"started {message.SwipeId}");

        private void OnEnded(BladeEnded message) => _events.Add($"ended {message.SwipeId}");

        private void OnSegments(BladeSegments message)
        {
            _events.Add($"segments {message.SwipeId}");
            for (int i = 0; i < message.Count; i++)
            {
                _segments.Add(message[i]);
            }
        }

        private static void AllocateSomething(BladeSegments message) => GC.KeepAlive(new byte[16]);

        private void SwitchBladeOff(BladeSegments message) => _blade.enabled = false;
    }
}
