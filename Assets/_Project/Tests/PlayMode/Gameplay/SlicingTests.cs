using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SliceRush.Core;
using SliceRush.Data;
using SliceRush.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SliceRush.Tests.PlayMode
{
    /// <summary>
    /// Cuts fruit in the real Game scene. Real swipes are scripted through a fake touchscreen. The awkward cases
    /// (a swipe that starts inside a fruit, one that ends inside, a fruit and a blade that cross between two frames)
    /// are made by publishing the blade's segments directly, so the exact positions and times are known.
    /// Time.captureFramerate makes every frame exactly 1/60 s.
    /// </summary>
    public sealed class SlicingTests
    {
        private const int FramesPerSecond = 60;
        private const double FrameLength = 1d / FramesPerSecond;
        private const double TouchInterval = 1d / 120d;
        private const float Epsilon = 1e-3f;
        private const float DropGravity = 14f;

        private readonly List<FruitSliced> _sliced = new List<FruitSliced>();
        private readonly List<HalfSnapshot> _snapshots = new List<HalfSnapshot>();
        private readonly BladeSegment[] _oneSegment = new BladeSegment[1];
        private FakePointerSource _source;
        private Blade _blade;
        private SliceDetector _detector;
        private TemporarySpawner _spawner;
        private GameplayClock _clock;
        private CameraBounds _bounds;
        private JuiceSystem _juice;
        private SliceSettings _settings;
        private GameObject _probes;
        private double _scriptTime;
        private int _pointerId;
        private int _nextSpawnId = 9000;
        private bool _hitStopWasOn;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureFramerate = FramesPerSecond;
            SceneManager.LoadScene("Game");
            yield return null;

            _blade = Object.FindAnyObjectByType<Blade>();
            _detector = Object.FindAnyObjectByType<SliceDetector>();
            _spawner = Object.FindAnyObjectByType<TemporarySpawner>();
            _clock = Object.FindAnyObjectByType<GameplayClock>();
            _bounds = Object.FindAnyObjectByType<CameraBounds>();
            _juice = Object.FindAnyObjectByType<JuiceSystem>();
            _settings = _detector.Kit.Settings;
            _hitStopWasOn = _settings.HitStopEnabled;

            // The scene launches fruit by itself. Each test starts from a quiet, empty scene and a fake touchscreen.
            _spawner.StopSpawning();
            _spawner.ClearAll();
            _source = new FakePointerSource { Now = 1d };
            _scriptTime = 1.01;
            _blade.GetComponent<BladeInput>().UseSource(_source);
            _detector.Reseed(7);

            _sliced.Clear();
            _snapshots.Clear();
            EventBus.Subscribe<FruitSliced>(OnSliced);
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = 0;
            EventBus.Unsubscribe<FruitSliced>(OnSliced);
            if (_probes != null)
            {
                Object.Destroy(_probes);
            }

            if (_settings != null)
            {
                SetHitStop(_hitStopWasOn);
            }

            if (_clock != null)
            {
                _clock.Scale = 1f;
            }
        }

        // ---- Real swipes ----------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator ASwipeAtEveryAngleCutsAStationaryFruitInTwoAlongTheSwipe(
            [Values(0f, 45f, 90f, 135f)] float degrees, [Values(1f, -1f)] float way)
        {
            var centre = new Vector2(0f, 1f);
            Fruit fruit = LaunchStationary(centre);
            Vector2 direction = Direction(degrees) * way;

            SwipeThrough(centre, direction, 2.5f, 0.12);
            yield return PlayScript();

            Assert.That(_sliced.Count, Is.EqualTo(1), "The fruit must be cut exactly once.");
            Assert.That(fruit.State, Is.EqualTo(FruitState.Sliced));
            FruitSliced result = _sliced[0];
            Assert.That(Vector2.Dot(result.Direction, direction), Is.GreaterThan(0.999f), "The cut must follow the swipe.");
            Assert.That(result.SwipeId, Is.EqualTo(1));
            Assert.That(result.Position, Is.EqualTo(centre));

            Assert.That(_snapshots.Count, Is.EqualTo(2), "A cut makes two halves.");
            HalfSnapshot left = _snapshots.Single(s => s.IsLeft);
            HalfSnapshot right = _snapshots.Single(s => !s.IsLeft);
            Vector2 normal = new Vector2(-direction.y, direction.x);
            float separation = _settings.HalfSeparationSpeed;

            // They move apart exactly across the swipe, and keep the whole fruit's speed (which was none).
            Vector2 relative = left.Velocity - right.Velocity;
            Assert.That(Vector2.Dot(relative, normal), Is.EqualTo(2f * separation).Within(Epsilon));
            Assert.That(Mathf.Abs(Vector2.Dot(relative, direction)), Is.LessThan(Epsilon), "They must separate at a right angle to the swipe.");
            Assert.That((left.Velocity + right.Velocity).magnitude, Is.LessThan(Epsilon));
            Assert.That(left.AngularVelocity * right.AngularVelocity, Is.LessThan(0f), "The halves spin in opposite directions.");
            Assert.That(Mathf.Abs(left.AngularVelocity), Is.InRange(_settings.MinHalfSpin - Epsilon, _settings.MaxHalfSpin + Epsilon));

            // The cut line lies along the swipe, and each flesh face looks toward the other half and the camera.
            Vector3 swipe3 = new Vector3(direction.x, direction.y, 0f);
            Assert.That(Vector3.Dot(left.Right, swipe3), Is.GreaterThan(0.999f), "The left half's cut is not along the swipe.");
            Assert.That(Vector3.Dot(right.Right, swipe3), Is.GreaterThan(0.999f), "The right half's cut is not along the swipe.");
            Assert.That(Vector3.Dot(left.CapNormal, Vector3.back), Is.GreaterThan(0.5f), "The left flesh face is turned away from the camera.");
            Assert.That(Vector3.Dot(right.CapNormal, Vector3.back), Is.GreaterThan(0.5f), "The right flesh face is turned away from the camera.");
            Assert.That(Vector2.Dot(left.CapNormal, normal), Is.LessThan(0f), "The left flesh face must look toward the cut.");
            Assert.That(Vector2.Dot(right.CapNormal, normal), Is.GreaterThan(0f), "The right flesh face must look toward the cut.");

            Debug.Log(
                $"[Slicing] swipe {degrees:0}° ({(way > 0 ? "forwards" : "backwards")}): "
                + $"left half euler {left.Euler}, right half euler {right.Euler}; "
                + $"left cap normal {left.CapNormal}, right cap normal {right.CapNormal}; "
                + $"left velocity {left.Velocity}, right velocity {right.Velocity}");

            // The halves keep drifting apart in a straight line at a right angle to the swipe.
            FruitHalf leftHalf = left.Half;
            FruitHalf rightHalf = right.Half;
            yield return Frames(30);
            Vector2 gap = leftHalf.Position - rightHalf.Position;
            Assert.That(leftHalf.Age, Is.GreaterThan(0.5f), "At least half a second has passed since the cut.");
            Assert.That(Vector2.Dot(gap, normal), Is.EqualTo(2f * separation * leftHalf.Age).Within(0.01f), "Apart by their speed times their age.");
            Assert.That(Mathf.Abs(Vector2.Dot(gap, direction)), Is.LessThan(0.01f));
        }

        [UnityTest]
        public IEnumerator ATapNeverCutsAFruit()
        {
            var centre = new Vector2(0f, 1f);
            Fruit fruit = LaunchStationary(centre);
            Vector3 screen = Camera.main.WorldToScreenPoint(centre);

            // Twenty taps right on it: down and up at the same place, then on a slightly different place.
            for (int i = 0; i < 20; i++)
            {
                _pointerId++;
                _scriptTime = System.Math.Max(_scriptTime, _source.Now + 0.02);
                _source.Add(_pointerId, PointerPhase.Down, screen, _scriptTime);
                _source.Add(_pointerId, PointerPhase.Up, screen + new Vector3(i % 3, i % 2, 0f), _scriptTime + 0.03);
                _scriptTime += 0.06;
            }

            yield return PlayScript();

            Assert.That(_sliced, Is.Empty, "A tap must never cut.");
            Assert.That(fruit.State, Is.EqualTo(FruitState.Flying));
            Assert.That(_blade.SwipeId, Is.EqualTo(20), "The taps did reach the blade.");
        }

        [UnityTest]
        public IEnumerator ASlowDragAcrossAFruitDoesNotCut()
        {
            var centre = new Vector2(0f, 1f);
            Fruit fruit = LaunchStationary(centre);

            Swipe(centre + new Vector2(-2f, 0f), centre + new Vector2(2f, 0f), 1.5);
            yield return PlayScript();

            Assert.That(_sliced, Is.Empty);
            Assert.That(fruit.State, Is.EqualTo(FruitState.Flying));
        }

        [UnityTest]
        public IEnumerator ASwipeThatOnlyGrazesTheEdgeDoesNotCutButOneJustInsideDoes()
        {
            var centre = new Vector2(0f, 1f);
            Fruit fruit = LaunchStationary(centre);
            float radius = fruit.Radius;

            Swipe(centre + new Vector2(-3f, radius + 0.03f), centre + new Vector2(3f, radius + 0.03f), 0.12);
            yield return PlayScript();
            Assert.That(_sliced, Is.Empty, "A swipe just outside the fruit must miss.");

            Swipe(centre + new Vector2(-3f, radius - 0.05f), centre + new Vector2(3f, radius - 0.05f), 0.12);
            yield return PlayScript();
            Assert.That(_sliced.Count, Is.EqualTo(1), "A swipe just inside the fruit must cut.");
        }

        [UnityTest]
        public IEnumerator ASwipeThroughSeveralFruitCutsEachOnceWithOneSwipeNumber()
        {
            var y = 1f;
            Fruit a = LaunchStationary(new Vector2(-3f, y));
            Fruit b = LaunchStationary(new Vector2(0f, y));
            Fruit c = LaunchStationary(new Vector2(3f, y));
            LaunchStationary(new Vector2(0f, y + 3f));

            Swipe(new Vector2(-5.5f, y), new Vector2(5.5f, y), 0.2);
            yield return PlayScript();

            Assert.That(_sliced.Count, Is.EqualTo(3));
            Assert.That(_sliced.Select(s => s.SwipeId).Distinct().Single(), Is.EqualTo(1));
            Assert.That(new[] { a, b, c }.All(f => f.State == FruitState.Sliced), Is.True);
            Assert.That(_sliced.Select(s => s.SpawnId).Distinct().Count(), Is.EqualTo(3));
            Assert.That(_spawner.Pool.ActiveCount, Is.EqualTo(1), "The fruit out of reach is untouched.");
        }

        [UnityTest]
        public IEnumerator AMovingFruitCutMidFlightKeepsItsSpeedInTheHalves()
        {
            Fruit fruit = Launch(new Vector2(-2f, -1f), new Vector2(2f, 9f), 14f);
            yield return Frames(15);
            Vector2 centre = fruit.Position;
            Vector2 velocityAtTheCut = default;

            // Cut it where it is going to be. The stored velocity is read right after the cut.
            Swipe(centre + new Vector2(-2.5f, 0f) + (fruit.Velocity * 0.15f), centre + new Vector2(2.5f, 0f) + (fruit.Velocity * 0.15f), 0.12);
            while (!_source.IsFinished && _sliced.Count == 0)
            {
                yield return Frame();
            }

            yield return Frame();
            velocityAtTheCut = fruit.Velocity;

            Assert.That(_sliced.Count, Is.EqualTo(1), "The moving fruit must be cut.");
            Assert.That(_snapshots.Count, Is.EqualTo(2));
            Vector2 average = (_snapshots[0].Velocity + _snapshots[1].Velocity) * 0.5f;
            Assert.That(average.x, Is.EqualTo(velocityAtTheCut.x).Within(0.05f));
            Assert.That(average.y, Is.EqualTo(velocityAtTheCut.y).Within(0.3f), "Within the frame of the cut, the halves carry on at the fruit's speed.");
            Assert.That(_snapshots[0].Half.Gravity, Is.EqualTo(fruit.Gravity));
        }

        // ---- Cases made by publishing segments --------------------------------------------------------------

        [UnityTest]
        public IEnumerator ASwipeThatStartsOnTheFruitAndLeavesCutsIt()
        {
            Fruit fruit = LaunchStationary(new Vector2(0f, 1f));
            yield return Frame();

            PublishInNextFrame(1, new Vector2(0.1f, 1f), new Vector2(3f, 1f), 0f, 1f);
            yield return Frame();

            Assert.That(_sliced.Count, Is.EqualTo(1));
            Assert.That(fruit.State, Is.EqualTo(FruitState.Sliced));
            Assert.That(_sliced[0].Direction.x, Is.GreaterThan(0.999f));
        }

        [UnityTest]
        public IEnumerator ASwipeThatEntersInOneFrameAndLeavesInTheNextCutsIt()
        {
            Fruit fruit = LaunchStationary(new Vector2(0f, 1f));
            yield return Frame();

            PublishInNextFrame(1, new Vector2(-3f, 1f), new Vector2(0f, 1f), 0f, 1f);
            yield return Frame();
            Assert.That(_sliced, Is.Empty, "The blade is still inside the fruit.");
            Assert.That(fruit.State, Is.EqualTo(FruitState.Flying));

            PublishInNextFrame(1, new Vector2(0f, 1f), new Vector2(3f, 1f), 0f, 1f);
            yield return Frame();

            Assert.That(_sliced.Count, Is.EqualTo(1));
            Assert.That(_sliced[0].Direction.x, Is.GreaterThan(0.999f));
            Assert.That(Mathf.Abs(_sliced[0].Direction.y), Is.LessThan(Epsilon));
        }

        [UnityTest]
        public IEnumerator ASwipeThatEndsInsideAfterEnteringCutsItWhenTheFingerLifts()
        {
            Fruit fruit = LaunchStationary(new Vector2(0f, 1f));
            yield return Frame();

            PublishInNextFrame(1, new Vector2(-3f, 1f), new Vector2(0.2f, 1f), 0f, 1f);
            yield return Frame();
            Assert.That(_sliced, Is.Empty, "Nothing is cut until the blade leaves or the finger lifts.");

            yield return Frames(5);
            Assert.That(_sliced, Is.Empty, "The blade stays inside the fruit, uncut.");

            EventBus.Publish(new BladeEnded(1));
            yield return Frame();

            Assert.That(_sliced.Count, Is.EqualTo(1));
            Assert.That(fruit.State, Is.EqualTo(FruitState.Sliced));
            Assert.That(_sliced[0].Direction.x, Is.GreaterThan(0.999f));
        }

        [UnityTest]
        public IEnumerator TheEndOfAnotherSwipeDoesNotCutAFruitThisSwipeIsInside()
        {
            Fruit fruit = LaunchStationary(new Vector2(0f, 1f));
            yield return Frame();

            PublishInNextFrame(1, new Vector2(-3f, 1f), new Vector2(0f, 1f), 0f, 1f);
            yield return Frame();
            EventBus.Publish(new BladeEnded(2));
            yield return Frame();

            Assert.That(_sliced, Is.Empty);
            Assert.That(fruit.State, Is.EqualTo(FruitState.Flying));
        }

        [UnityTest]
        public IEnumerator ATapOnAFruitThatNeverMovedProducesNoCutEvenWhenItEndsInside()
        {
            Fruit fruit = LaunchStationary(new Vector2(0f, 1f));
            yield return Frame();

            // A swipe that only ever existed as a finger down and up: no segments at all, then its end.
            EventBus.Publish(new BladeEnded(1));
            yield return Frame();

            Assert.That(_sliced, Is.Empty);
            Assert.That(fruit.State, Is.EqualTo(FruitState.Flying));
        }

        [UnityTest]
        public IEnumerator TwoSwipesThroughTheSameFruitInOneFrameCutItOnce()
        {
            Fruit fruit = LaunchStationary(new Vector2(0f, 1f));
            yield return Frame();

            PublishInNextFrame(1, new Vector2(-3f, 1f), new Vector2(3f, 1f), 0f, 0.4f);
            PublishInNextFrame(2, new Vector2(0f, -2f), new Vector2(0f, 4f), 0.5f, 0.9f);
            yield return Frame();

            Assert.That(_sliced.Count, Is.EqualTo(1));
            Assert.That(_sliced[0].SwipeId, Is.EqualTo(1), "The swipe that came first wins.");
            Assert.That(_detector.Halves.ActiveCount, Is.EqualTo(2));
            Assert.That(fruit.State, Is.EqualTo(FruitState.Sliced));
        }

        [UnityTest]
        public IEnumerator AFruitCanOnlyBeCutOnce()
        {
            Fruit fruit = LaunchStationary(new Vector2(0f, 1f));
            var result = new SliceResult(new Vector2(-0.5f, 1f), new Vector2(0.5f, 1f), Vector2.right, 1, 1d);

            Assert.That(fruit.Slice(result, _detector.Kit), Is.True);
            Assert.That(fruit.Slice(result, _detector.Kit), Is.False, "The second cut must do nothing.");

            Assert.That(_sliced.Count, Is.EqualTo(1));
            Assert.That(_detector.Halves.ActiveCount, Is.EqualTo(2), "Only two halves, not four.");
            Assert.That(_spawner.Pool.ActiveCount, Is.Zero, "The whole fruit went back to its pool.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator HalvesCannotBeCut()
        {
            Fruit fruit = LaunchStationary(new Vector2(0f, 1f));
            yield return Frame();
            PublishInNextFrame(1, new Vector2(-3f, 1f), new Vector2(3f, 1f), 0f, 1f);
            yield return Frame();
            Assert.That(_sliced.Count, Is.EqualTo(1));
            Assert.That(fruit.State, Is.EqualTo(FruitState.Sliced));

            // Let the halves fall apart, then swipe through both, with the halves offered to the detector as targets.
            var halvesAsTargets = new HalvesSpawner(_detector.Halves);
            _detector.AddSource(halvesAsTargets);
            Assert.That(halvesAsTargets.Active.Count, Is.EqualTo(2));
            FruitHalf first = (FruitHalf)halvesAsTargets.Active[0];
            FruitHalf second = (FruitHalf)halvesAsTargets.Active[1];
            Assert.That(first.CanBeSliced, Is.False);
            yield return Frames(3);

            Vector2 a = first.Position;
            Vector2 b = second.Position;
            PublishInNextFrame(2, a + new Vector2(-1.5f, 0f), a + new Vector2(1.5f, 0f), 0f, 0.5f);
            PublishInNextFrame(2, b + new Vector2(-1.5f, 0f), b + new Vector2(1.5f, 0f), 0.5f, 1f);
            yield return Frame();
            _detector.RemoveSource(halvesAsTargets);

            Assert.That(_sliced.Count, Is.EqualTo(1), "No new cut.");
            Assert.That(_detector.Halves.ActiveCount, Is.EqualTo(2), "The halves must still be there, whole.");
        }

        [UnityTest]
        public IEnumerator AFastFruitAndAFastBladeThatCrossBetweenTwoFramesStillMeet()
        {
            // The fruit moves two units in the frame and the blade five, in opposite directions. At the start of
            // the frame they are 3.5 apart and at the end 3.5 apart, but half way through they are in the same place.
            Fruit fruit = Launch(new Vector2(-1f, 1f), new Vector2(2f * FramesPerSecond, 0f), 0f);
            Assert.That(fruit.Radius, Is.EqualTo(0.5f).Within(Epsilon));

            PublishInNextFrame(1, new Vector2(2.5f, 1f), new Vector2(-2.5f, 1f), 0f, 1f);
            yield return Frame();

            Assert.That(fruit.PreviousPosition.x, Is.EqualTo(-1f).Within(Epsilon));
            Assert.That(fruit.Position.x, Is.EqualTo(1f).Within(Epsilon));
            Assert.That(_sliced.Count, Is.EqualTo(1), "They crossed, so the fruit must be cut.");
            Assert.That(_sliced[0].Direction.x, Is.LessThan(-0.999f));
        }

        [UnityTest]
        public IEnumerator AFastFruitAndAFastBladeThatPassAtDifferentTimesDoNotMeet()
        {
            // The blade passes the fruit's height while the fruit is still 0.8 to the side. The fruit arrives later.
            Fruit fruit = Launch(new Vector2(-1f, 1f), new Vector2(2f * FramesPerSecond, 0f), 0f);

            PublishInNextFrame(1, new Vector2(0.8f, 3.5f), new Vector2(0.8f, -1.5f), 0f, 1f);
            yield return Frame();

            Assert.That(fruit.Position.x, Is.EqualTo(1f).Within(Epsilon));
            Assert.That(_sliced, Is.Empty, "They never touched, even though the blade's line ends up on the fruit.");
            Assert.That(fruit.State, Is.EqualTo(FruitState.Flying));
        }

        // ---- Event, pools, juice ----------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator TheSlicedEventSaysWhatWasCutAndHow()
        {
            Fruit fruit = LaunchStationary(new Vector2(1f, 2f));
            int spawnId = fruit.SpawnId;
            yield return Frame();

            double before = _source.Now;
            PublishInNextFrame(5, new Vector2(1f, -1f), new Vector2(1f, 5f), 0f, 1f);
            yield return Frame();

            Assert.That(_sliced.Count, Is.EqualTo(1));
            FruitSliced e = _sliced[0];
            Assert.That(e.FruitId, Is.EqualTo(fruit.FruitId));
            Assert.That(e.SpawnId, Is.EqualTo(spawnId));
            Assert.That(e.SwipeId, Is.EqualTo(5));
            Assert.That(e.Position, Is.EqualTo(new Vector2(1f, 2f)));
            Assert.That(e.Direction.y, Is.GreaterThan(0.999f));
            Assert.That(e.Radius, Is.EqualTo(fruit.Radius));
            Assert.That(e.JuiceAmount, Is.GreaterThan(0f));
            Assert.That(e.JuiceColor.a, Is.EqualTo(1f));
            Assert.That(e.Time, Is.GreaterThan(before).And.LessThanOrEqualTo(_source.Now), "The time is on the blade's clock, inside the frame.");
        }

        [UnityTest]
        public IEnumerator JuiceIsPlayedInTheFruitsColourFromAPoolAndGivesItselfBack()
        {
            Fruit fruit = LaunchStationary(new Vector2(0f, 1f));
            yield return Frame();
            PublishInNextFrame(1, new Vector2(-3f, 1f), new Vector2(3f, 1f), 0f, 1f);
            yield return Frame();

            Assert.That(_sliced.Count, Is.EqualTo(1));
            Assert.That(_juice.Pool.ActiveCount, Is.EqualTo(1));
            JuiceBurst burst = _juice.Pool.Active[0];
            Assert.That(burst.IsPlaying, Is.True);
            Assert.That(burst.Color, Is.EqualTo(_sliced[0].JuiceColor));
            Assert.That(burst.transform.position.x, Is.EqualTo(0f).Within(Epsilon));
            Assert.That(burst.transform.position.y, Is.EqualTo(1f).Within(Epsilon));
            foreach (ParticleSystem system in burst.GetComponentsInChildren<ParticleSystem>())
            {
                Assert.That(system.main.startColor.color, Is.EqualTo(_sliced[0].JuiceColor), $"{system.name} has the wrong colour.");
            }

            // The spray shoots along the swipe, which here is the +X axis.
            Assert.That(burst.transform.right.x, Is.GreaterThan(0.999f));

            yield return Frames(4 * FramesPerSecond);

            // The halves of this cut never fall, because the fruit was held still with no gravity. The test that
            // cuts a real arc checks that halves go back to their pool.
            Assert.That(_juice.Pool.ActiveCount, Is.Zero, "The juice must give itself back.");
            Assert.That(_juice.Pool.GrowCount, Is.Zero);
            Assert.That(fruit.State, Is.EqualTo(FruitState.Sliced));
        }

        [UnityTest]
        public IEnumerator HalvesFallAndGoBackToTheirPoolWithoutAMissedEvent()
        {
            var missed = new List<FruitMissed>();
            void OnMissed(FruitMissed miss) => missed.Add(miss);
            EventBus.Subscribe<FruitMissed>(OnMissed);
            try
            {
                Fruit fruit = Launch(new Vector2(0f, -4f), new Vector2(0.5f, 11f), 14f);
                yield return Frames(20);
                PublishInNextFrame(1, fruit.Position + new Vector2(-2f, 0f), fruit.Position + new Vector2(2f, 0f), 0f, 1f);
                yield return Frame();
                Assert.That(_sliced.Count, Is.EqualTo(1));
                Assert.That(_detector.Halves.ActiveCount, Is.EqualTo(2));

                yield return Frames(5 * FramesPerSecond);

                Assert.That(_detector.Halves.ActiveCount, Is.Zero, "Both halves must return once they have fallen off the screen.");
                Assert.That(_detector.Halves.FreeCount, Is.EqualTo(_detector.Halves.TotalCount));
                Assert.That(missed, Is.Empty, "A cut fruit is not a missed one.");
            }
            finally
            {
                EventBus.Unsubscribe<FruitMissed>(OnMissed);
            }
        }

        [UnityTest]
        public IEnumerator FiveHundredSlicesInARowKeepEveryPoolBoundedAndReturnThemAllToZero()
        {
            const int Slices = 500;
            var fruitPool = _spawner.Pool;
            int maxFruit = 0;
            int maxHalves = 0;
            int maxJuice = 0;

            for (int i = 0; i < Slices; i++)
            {
                var centre = new Vector2(Mathf.Lerp(-4f, 4f, (i * 7 % 11) / 10f), Mathf.Lerp(0f, 3f, (i * 5 % 7) / 6f));
                Vector2 direction = Direction(i * 37 % 180) * ((i & 1) == 0 ? 1f : -1f);
                LaunchDropping(centre);
                SwipeThrough(centre, direction, 2.2f, 0.1);

                // About ten frames for the swipe, so the halves and juice of several cuts are in the air at once.
                for (int frame = 0; frame < 10; frame++)
                {
                    yield return Frame();
                }

                maxFruit = Mathf.Max(maxFruit, fruitPool.ActiveCount);
                maxHalves = Mathf.Max(maxHalves, _detector.Halves.ActiveCount);
                maxJuice = Mathf.Max(maxJuice, _juice.Pool.ActiveCount);
            }

            yield return PlayScript();
            yield return Frames(5 * FramesPerSecond);

            Assert.That(_sliced.Count, Is.EqualTo(Slices), "Every swipe must have cut its fruit, once.");
            Assert.That(_sliced.Select(s => s.SpawnId).Distinct().Count(), Is.EqualTo(Slices));
            Assert.That(fruitPool.ActiveCount, Is.Zero, "Every cut fruit must have gone back to its pool.");
            Assert.That(_detector.Halves.ActiveCount, Is.Zero);
            Assert.That(_juice.Pool.ActiveCount, Is.Zero);
            Assert.That(fruitPool.TotalCount, Is.LessThanOrEqualTo(fruitPool.Max));
            Assert.That(_detector.Halves.TotalCount, Is.LessThanOrEqualTo(_detector.Halves.Max));
            Assert.That(_juice.Pool.TotalCount, Is.LessThanOrEqualTo(_juice.Pool.Max));
            Assert.That(maxFruit, Is.LessThanOrEqualTo(2), "Cut fruit must not pile up.");
            Debug.Log($"[Slicing] 500 slices: most halves at once {maxHalves} of {_detector.Halves.Max}, most juice at once {maxJuice} of {_juice.Pool.Max}, halves pool grew {_detector.Halves.GrowCount} times, now {_detector.Halves.TotalCount}.");
        }

        // ---- Hit stop ---------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator HitStopIsOffByDefaultAndAFruitCutDoesNotFreezeTheClock()
        {
            Assert.That(_settings.HitStopEnabled, Is.False, "The setting must be off as shipped.");
            LaunchStationary(new Vector2(0f, 1f));
            yield return Frame();
            PublishInNextFrame(1, new Vector2(-3f, 1f), new Vector2(3f, 1f), 0f, 1f);
            yield return Frame();

            Assert.That(_sliced.Count, Is.EqualTo(1));
            Assert.That(_clock.HitStopRemaining, Is.Zero);
            float total = 0f;
            for (int i = 0; i < 6; i++)
            {
                yield return Frame();
                total += _clock.DeltaTime;
            }

            Assert.That(total, Is.EqualTo(6f / FramesPerSecond).Within(Epsilon));
        }

        [UnityTest]
        public IEnumerator WithHitStopOnACutFreezesGameplayForExactlyThirtyMilliseconds()
        {
            SetHitStop(true);
            LaunchStationary(new Vector2(0f, 1f));
            yield return Frame();
            PublishInNextFrame(1, new Vector2(-3f, 1f), new Vector2(3f, 1f), 0f, 1f);
            yield return Frame();
            Assert.That(_sliced.Count, Is.EqualTo(1));
            Assert.That(_clock.HitStopRemaining, Is.EqualTo(_settings.HitStopSeconds).Within(Epsilon));

            // Six frames after the cut: all of the freeze falls in them, so they hold 30 ms less gameplay time.
            float gameplay = 0f;
            float ui = 0f;
            for (int i = 0; i < 6; i++)
            {
                yield return Frame();
                gameplay += _clock.DeltaTime;
                ui += Time.deltaTime;
            }

            Assert.That(ui, Is.EqualTo(6f / FramesPerSecond).Within(Epsilon), "The interface's time is untouched.");
            Assert.That(gameplay, Is.EqualTo((6f / FramesPerSecond) - _settings.HitStopSeconds).Within(Epsilon));
            Assert.That(_clock.HitStopRemaining, Is.Zero);

            // Several cuts at once don't add up.
            LaunchStationary(new Vector2(-3f, 1f));
            LaunchStationary(new Vector2(3f, 1f));
            yield return Frame();
            PublishInNextFrame(2, new Vector2(-5f, 1f), new Vector2(5f, 1f), 0f, 1f);
            yield return Frame();
            Assert.That(_clock.HitStopRemaining, Is.EqualTo(_settings.HitStopSeconds).Within(Epsilon), "Two cuts must not freeze it twice as long.");
        }

        // ---- Garbage ----------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator CuttingFruitAllocatesNothing()
        {
            // One fruit is dropped and cut every 12 frames, which keeps the halves and the juice well inside the
            // pools' prewarmed sizes, as in the game. Only the cuts after the warm-up are measured.
            const int Slices = 40;
            const int WarmUpSlices = 6;
            const int FramesPerSlice = 12;

            EventBus.Unsubscribe<FruitSliced>(OnSliced);
            var counter = new SlicedCounter();
            EventBus.Subscribe<FruitSliced>(counter.OnSliced);

            // The first time a pooled burst really plays, the engine sets its particle systems up and makes one
            // small allocation. That is once for each burst and never again, so each one is used once up front.
            yield return PlayEveryJuiceBurstOnce();

            var meter = new AllocationMeter();
            AllocationProbeStart first = null;
            AllocationProbeEnd last = null;
            int halvesGrown = 0;
            int juiceGrown = 0;
            int fruitGrown = 0;

            for (int i = 0; i < Slices; i++)
            {
                if (i == WarmUpSlices)
                {
                    _probes = new GameObject("Probes");
                    first = _probes.AddComponent<AllocationProbeStart>();
                    last = _probes.AddComponent<AllocationProbeEnd>();
                    first.Meter = meter;
                    last.Meter = meter;
                    halvesGrown = _detector.Halves.GrowCount;
                    juiceGrown = _juice.Pool.GrowCount;
                    fruitGrown = _spawner.Pool.GrowCount;
                }

                var centre = new Vector2(Mathf.Lerp(-4f, 4f, (i * 7 % 11) / 10f), Mathf.Lerp(0f, 3f, (i * 5 % 7) / 6f));
                LaunchDropping(centre);
                SwipeThrough(centre, Direction(i * 37 % 180), 2.2f, 0.1);
                yield return Frames(FramesPerSlice);
            }

            yield return PlayScript();
            yield return Frames(2 * FramesPerSecond);
            first.Meter = null;
            last.Meter = null;
            EventBus.Unsubscribe<FruitSliced>(counter.OnSliced);

            Assert.That(counter.Count, Is.EqualTo(Slices), "Every fruit should have been cut.");
            Assert.That(meter.Measurements, Is.GreaterThan(200), "The meter must have run for a good while.");
            Assert.That(_detector.Halves.GrowCount, Is.EqualTo(halvesGrown), "The halves' pool had to make more halves while cutting.");
            Assert.That(_juice.Pool.GrowCount, Is.EqualTo(juiceGrown), "The juice pool had to make more bursts while cutting.");
            Assert.That(_spawner.Pool.GrowCount, Is.EqualTo(fruitGrown));
            Assert.That(meter.Allocations, Is.Zero, "Cutting made garbage.");
        }

        // ---- Helpers ----------------------------------------------------------------------------------------

        // Plays every burst in the juice pool at once, high above the screen, and waits for them all to give
        // themselves back.
        private IEnumerator PlayEveryJuiceBurstOnce()
        {
            int count = _juice.Pool.FreeCount;
            for (int i = 0; i < count; i++)
            {
                JuiceBurst burst = _juice.Pool.Get();
                burst.Bind(_juice.Pool);
                burst.Play(new Vector2(0f, 20f), Vector2.right, Color.red, 2, 2, 2);
            }

            Assert.That(_juice.Pool.ActiveCount, Is.EqualTo(count));
            yield return Frames(2 * FramesPerSecond);
            Assert.That(_juice.Pool.ActiveCount, Is.Zero, "The bursts must have finished and given themselves back.");
        }

        private Fruit LaunchStationary(Vector2 position)
        {
            return Launch(position, Vector2.zero, 0f);
        }

        // Starts still and drops, like a fruit at the top of its arc. A swipe that crosses it within a tenth of a
        // second still meets it (it has fallen less than 0.1 units, and the fruit is 0.5 wide), and the halves it
        // leaves fall off the screen as they do in the game.
        private Fruit LaunchDropping(Vector2 position)
        {
            return Launch(position, Vector2.zero, DropGravity);
        }

        private Fruit Launch(Vector2 position, Vector2 velocity, float gravity)
        {
            Fruit fruit = _spawner.Pool.Get();
            fruit.Bind(_clock, _bounds, _spawner.Pool);
            fruit.Launch(position, velocity, gravity, 0f, 1f, _nextSpawnId++);
            return fruit;
        }

        private static Vector2 Direction(float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }

        // A fast straight swipe that passes through a point half way along, on a 120 Hz touchscreen.
        private void SwipeThrough(Vector2 centre, Vector2 direction, float reach, double duration)
        {
            Swipe(centre - (direction * reach), centre + (direction * reach), duration);
        }

        private void Swipe(Vector2 from, Vector2 to, double duration)
        {
            _pointerId++;
            _scriptTime = System.Math.Max(_scriptTime, _source.Now + 0.02);
            int samples = (int)System.Math.Round(duration / TouchInterval);
            for (int i = 0; i <= samples; i++)
            {
                PointerPhase phase = i == 0 ? PointerPhase.Down : i == samples ? PointerPhase.Up : PointerPhase.Move;
                Vector3 world = Vector2.Lerp(from, to, i / (float)samples);
                _source.Add(_pointerId, phase, Camera.main.WorldToScreenPoint(world), _scriptTime);
                _scriptTime += TouchInterval;
            }

            // A short pause, so the next swipe is a new touch.
            _scriptTime += 0.016;
        }

        // Plays the scripted touches, then a few frames more.
        private IEnumerator PlayScript()
        {
            while (!_source.IsFinished)
            {
                yield return Frame();
            }

            yield return Frames(3);
        }

        private object Frame()
        {
            _source.Now += FrameLength;
            return null;
        }

        private IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return Frame();
            }
        }

        // Publishes a piece of the blade's path as if the blade had made it during the next frame. The fractions say
        // when in that frame it starts and ends. A real frame's segments carry the times of the touches in it.
        private void PublishInNextFrame(int swipeId, Vector2 from, Vector2 to, float startFraction, float endFraction)
        {
            double frameStart = _source.Now;
            double t0 = frameStart + (startFraction * FrameLength);
            double t1 = frameStart + (endFraction * FrameLength);
            _oneSegment[0] = new BladeSegment(new BladePoint(from, t0, swipeId), new BladePoint(to, t1, swipeId), 40f);
            EventBus.Publish(new BladeSegments(swipeId, _oneSegment, 0, 1));
        }

        private void SetHitStop(bool enabled)
        {
            typeof(SliceSettings).GetField("_hitStopEnabled", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_settings, enabled);
        }

        // Called while the halves are brand new, so their rotation is exactly what the cut gave them.
        private void OnSliced(FruitSliced sliced)
        {
            _sliced.Add(sliced);
            IReadOnlyList<FruitHalf> halves = _detector.Halves.Active;
            for (int i = 0; i < halves.Count; i++)
            {
                if (halves[i].Age == 0f)
                {
                    _snapshots.Add(new HalfSnapshot(halves[i]));
                }
            }
        }

        private readonly struct HalfSnapshot
        {
            public HalfSnapshot(FruitHalf half)
            {
                Half = half;
                IsLeft = half.IsLeft;
                Velocity = half.Velocity;
                AngularVelocity = half.AngularVelocity;
                Euler = half.transform.eulerAngles;
                Right = half.transform.right;
                CapNormal = half.CapNormal;
            }

            public FruitHalf Half { get; }

            public bool IsLeft { get; }

            public Vector2 Velocity { get; }

            public float AngularVelocity { get; }

            public Vector3 Euler { get; }

            public Vector3 Right { get; }

            public Vector3 CapNormal { get; }
        }

        // Offers the halves to the detector as things it might cut.
        private sealed class HalvesSpawner : ISpawner
        {
            private readonly ObjectPool<FruitHalf> _halves;

            public HalvesSpawner(ObjectPool<FruitHalf> halves)
            {
                _halves = halves;
            }

            public bool IsSpawning => false;

            public int ActiveCount => _halves.ActiveCount;

            public IReadOnlyList<Launchable> Active => _halves.Active;

            public void StartSpawning()
            {
            }

            public void StopSpawning()
            {
            }

            public void ClearAll()
            {
            }
        }

        // Counts without allocating, so it can listen while the allocation meter runs.
        private sealed class SlicedCounter
        {
            public int Count { get; private set; }

            public void OnSliced(FruitSliced sliced) => Count++;
        }
    }
}
