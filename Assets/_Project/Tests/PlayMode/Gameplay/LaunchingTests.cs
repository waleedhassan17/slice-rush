using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
    /// Runs the real Game scene with its real GameplaySystems. Time.captureFramerate makes every frame exactly
    /// 1/60 s long whatever the machine, so "60 seconds at 4x speed" is always exactly 900 frames.
    /// </summary>
    public sealed class LaunchingTests
    {
        private const int FramesPerSecond = 60;
        private const float Epsilon = 0.001f;

        private readonly List<FruitLaunched> _launched = new List<FruitLaunched>();
        private readonly List<int> _launchFrames = new List<int>();
        private readonly List<FruitMissed> _missed = new List<FruitMissed>();
        private TemporarySpawner _spawner;
        private GameplayClock _clock;
        private PoolRegistry _registry;
        private CameraBounds _bounds;
        private GameObject _probes;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureFramerate = FramesPerSecond;
            SceneManager.LoadScene("Game");
            yield return null;

            _spawner = Object.FindAnyObjectByType<TemporarySpawner>();
            _clock = Object.FindAnyObjectByType<GameplayClock>();
            _registry = Object.FindAnyObjectByType<PoolRegistry>();
            _bounds = Object.FindAnyObjectByType<CameraBounds>();

            // The scene starts a run by itself. Each test starts from a quiet, empty scene with no run going.
            QuietScene.Apply();
            _spawner.StopSpawning();
            _spawner.ClearAll();
            _launched.Clear();
            _launchFrames.Clear();
            _missed.Clear();
            EventBus.Subscribe<FruitLaunched>(OnLaunched);
            EventBus.Subscribe<FruitMissed>(OnMissed);
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = 0;
            EventBus.Unsubscribe<FruitLaunched>(OnLaunched);
            EventBus.Unsubscribe<FruitMissed>(OnMissed);
            if (_probes != null)
            {
                Object.Destroy(_probes);
            }

            if (_clock != null)
            {
                _clock.Scale = 1f;
            }
        }

        [UnityTest]
        public IEnumerator SixtySimulatedSecondsAtFourTimesSpeedEveryFruitIsMissedOrStillFlying()
        {
            _clock.Scale = 4f;
            _spawner.Restart(1234);

            // 60 gameplay seconds at 4x speed is 15 real seconds: 900 frames of a 60th of a second.
            const int Frames = 900;
            float simulated = 0f;
            for (int i = 0; i < Frames; i++)
            {
                yield return null;
                simulated += Time.deltaTime * _clock.Scale;
                CheckEveryFruitIsFlyingAndInsideTheSides();
            }

            Assert.That(simulated, Is.EqualTo(60f).Within(0.05f));
            Assert.That(_launched.Count, Is.GreaterThan(50), "About 75 launches are expected.");
            Assert.That(_launchFrames.GroupBy(frame => frame).Any(group => group.Count() >= 2), Is.True, "Some launches should be pairs or triples.");

            var flying = new HashSet<int>();
            for (int i = 0; i < _spawner.Active.Count; i++)
            {
                flying.Add(((Fruit)_spawner.Active[i]).SpawnId);
            }

            Assert.That(_missed.Select(m => m.SpawnId).Distinct().Count(), Is.EqualTo(_missed.Count), "A fruit was missed twice.");
            foreach (FruitLaunched launch in _launched)
            {
                bool wasMissed = _missed.Any(m => m.SpawnId == launch.SpawnId);
                bool isFlying = flying.Contains(launch.SpawnId);
                Assert.That(wasMissed ^ isFlying, Is.True, $"Fruit {launch.SpawnId}: missed={wasMissed}, flying={isFlying}. It must be exactly one.");
            }

            CheckEveryPeakIsInTheAllowedRange();
            Assert.That(_spawner.Pool.GrowCount, Is.Zero, "The pool had to grow. Raise its prewarm count.");
        }

        [UnityTest]
        public IEnumerator ClearingReturnsEveryFruitToThePool()
        {
            _clock.Scale = 4f;
            _spawner.Restart(77);
            yield return RunFrames(200);
            Assert.That(_spawner.ActiveCount, Is.GreaterThan(0), "There should be fruit to clear.");

            _spawner.StopSpawning();
            _spawner.ClearAll();

            Assert.That(_spawner.ActiveCount, Is.Zero);
            Assert.That(_spawner.Pool.ActiveCount, Is.Zero);
            Assert.That(_registry.TotalActive, Is.Zero);
            Assert.That(_spawner.Pool.FreeCount, Is.EqualTo(_spawner.Pool.TotalCount));
        }

        [UnityTest]
        public IEnumerator WhenSpawningStopsEveryFruitComesDownAndThePoolEmpties()
        {
            _clock.Scale = 4f;
            _spawner.Restart(5);
            yield return RunFrames(300);
            _spawner.StopSpawning();
            int launchedBeforeStop = _launched.Count;

            // The highest arc lasts about 2.2 seconds, so 10 gameplay seconds is plenty.
            yield return RunFrames(150);

            Assert.That(_launched.Count, Is.EqualTo(launchedBeforeStop), "Nothing may launch after a stop.");
            Assert.That(_spawner.ActiveCount, Is.Zero);
            Assert.That(_registry.TotalActive, Is.Zero);
            Assert.That(_missed.Count, Is.EqualTo(_launched.Count), "Nothing cuts the fruit yet, so every one must be missed.");
        }

        [UnityTest]
        public IEnumerator SpawningAndMissingAllocateNothing()
        {
            const int Frames = 600;
            const int WarmUpFrames = 150;
            _clock.Scale = 4f;
            _spawner.Restart(31);

            _probes = new GameObject("Probes");
            var meter = new AllocationMeter();
            AllocationProbeStart first = _probes.AddComponent<AllocationProbeStart>();
            AllocationProbeEnd last = _probes.AddComponent<AllocationProbeEnd>();

            // The first frames create the event channels and compile code, which happens only once.
            yield return RunFrames(WarmUpFrames);
            int launchedBeforeMeasuring = _launched.Count;
            int missedBeforeMeasuring = _missed.Count;
            Assert.That(missedBeforeMeasuring, Is.GreaterThan(0), "The warm-up should have covered a miss.");

            _launched.Capacity = 512;
            _missed.Capacity = 512;
            _launchFrames.Capacity = 512;
            EventBus.Unsubscribe<FruitLaunched>(OnLaunched);
            EventBus.Unsubscribe<FruitMissed>(OnMissed);
            var counter = new Counter();
            EventBus.Subscribe<FruitLaunched>(counter.OnLaunched);
            EventBus.Subscribe<FruitMissed>(counter.OnMissed);

            first.Meter = meter;
            last.Meter = meter;
            yield return RunFrames(Frames);
            first.Meter = null;
            last.Meter = null;
            EventBus.Unsubscribe<FruitLaunched>(counter.OnLaunched);
            EventBus.Unsubscribe<FruitMissed>(counter.OnMissed);

            Assert.That(meter.Measurements, Is.EqualTo(Frames * 2), "Update and LateUpdate of every frame.");
            Assert.That(counter.Launches, Is.GreaterThan(30), "Many fruit must have been launched while measuring.");
            Assert.That(counter.Misses, Is.GreaterThan(30), "Many fruit must have been missed while measuring.");
            Assert.That(_spawner.Pool.GrowCount, Is.Zero);
            Assert.That(meter.Allocations, Is.Zero);
            Assert.That(launchedBeforeMeasuring, Is.GreaterThan(0));
        }

        [UnityTest]
        public IEnumerator TheSameSeedLaunchesTheSameFruit()
        {
            _spawner.Restart(2024);
            yield return RunFrames(300);
            var first = new List<FruitLaunched>(_launched);

            _launched.Clear();
            _spawner.Restart(2024);
            yield return RunFrames(300);

            Assert.That(first.Count, Is.GreaterThan(5));
            Assert.That(_launched.Count, Is.EqualTo(first.Count));
            for (int i = 0; i < first.Count; i++)
            {
                Assert.That(_launched[i].Position, Is.EqualTo(first[i].Position), $"Launch {i}");
                Assert.That(_launched[i].Velocity, Is.EqualTo(first[i].Velocity), $"Launch {i}");
            }
        }

        [UnityTest]
        public IEnumerator GameplayScaleOfHalfHalvesTravelAndTheUiClockIsUntouched()
        {
            const float StartX = -3f;
            const float SpeedX = 2f;

            // A menu animation or a tween reads Time.deltaTime. Its total over a second must not depend on the gameplay scale.
            Fruit fruit = LaunchByHand(new Vector2(StartX, 0f), new Vector2(SpeedX, 0f), gravity: 0f);

            _clock.Scale = 1f;
            float uiAtNormal = 0f;
            for (int i = 0; i < FramesPerSecond; i++)
            {
                yield return null;
                uiAtNormal += Time.deltaTime;
            }

            float travelAtNormal = fruit.Position.x - StartX;
            float ageAtNormal = fruit.Age;
            fruit.ReturnToPool();

            fruit = LaunchByHand(new Vector2(StartX, 0f), new Vector2(SpeedX, 0f), gravity: 0f);
            _clock.Scale = 0.5f;
            float uiAtHalf = 0f;
            for (int i = 0; i < FramesPerSecond; i++)
            {
                yield return null;
                uiAtHalf += Time.deltaTime;
            }

            float travelAtHalf = fruit.Position.x - StartX;

            Assert.That(travelAtNormal, Is.EqualTo(SpeedX * 1f).Within(Epsilon));
            Assert.That(travelAtHalf, Is.EqualTo(travelAtNormal * 0.5f).Within(Epsilon));
            Assert.That(fruit.Age, Is.EqualTo(ageAtNormal * 0.5f).Within(Epsilon));
            Assert.That(uiAtNormal, Is.EqualTo(1f).Within(Epsilon));
            Assert.That(uiAtHalf, Is.EqualTo(uiAtNormal).Within(Epsilon), "The UI's clock must not follow the gameplay scale.");
            Assert.That(Time.timeScale, Is.EqualTo(1f), "Unity's own time scale must stay as it was.");
        }

        [UnityTest]
        public IEnumerator OneLongStepEndsWhereManyShortOnesDo()
        {
            _clock.Scale = 0f;
            Fruit single = LaunchByHand(new Vector2(-2f, -5f), new Vector2(1.5f, 12f), gravity: 14f);
            Fruit many = LaunchByHand(new Vector2(-2f, -5f), new Vector2(1.5f, 12f), gravity: 14f);

            single.Step(0.8f);
            for (int i = 0; i < 80; i++)
            {
                many.Step(0.01f);
            }

            Assert.That(many.Position.x, Is.EqualTo(single.Position.x).Within(Epsilon));
            Assert.That(many.Position.y, Is.EqualTo(single.Position.y).Within(Epsilon));
            Assert.That(many.Velocity.y, Is.EqualTo(single.Velocity.y).Within(Epsilon));
            Assert.That(many.Age, Is.EqualTo(single.Age).Within(Epsilon));
            yield break;
        }

        [UnityTest]
        public IEnumerator ThePlacedObjectFollowsThePhysicsAndSpins()
        {
            Fruit fruit = _spawner.Pool.Get();
            fruit.Bind(_clock, _bounds, _spawner.Pool);
            fruit.Launch(new Vector2(1f, 1f), new Vector2(2f, 0f), 0f, 90f, 1.1f, 9001);
            _clock.Scale = 0f;

            fruit.Step(1f);

            Assert.That(fruit.transform.position.x, Is.EqualTo(3f).Within(Epsilon));
            Assert.That(fruit.transform.position.z, Is.Zero);
            Assert.That(fruit.transform.eulerAngles.z, Is.EqualTo(90f).Within(Epsilon));
            Assert.That(fruit.transform.localScale.x, Is.EqualTo(1.1f).Within(Epsilon));
            Assert.That(fruit.Radius, Is.EqualTo(fruit.BaseRadius * 1.1f).Within(Epsilon));
            yield break;
        }

        [UnityTest]
        public IEnumerator AFruitMovesAfterTheBladeAndBeforeOrdinaryScriptsInTheSameFrame()
        {
            Fruit fruit = LaunchByHand(new Vector2(0f, 0f), new Vector2(1f, 0f), gravity: 0f);
            _clock.Scale = 1f;
            _probes = new GameObject("Probes");
            var before = _probes.AddComponent<FruitOrderProbeBefore>();
            var after = _probes.AddComponent<FruitOrderProbeAfter>();
            before.Target = fruit;
            after.Target = fruit;

            yield return RunFrames(3);

            float step = Time.deltaTime * 1f;
            Assert.That(after.SeenX - before.SeenX, Is.EqualTo(step).Within(Epsilon), "The fruit must step between the two probes.");
        }

        [UnityTest]
        public IEnumerator NothingLaunchesBeforeTheFirstDelayAndSomethingSoonAfter()
        {
            _spawner.Restart(3);

            yield return RunFrames(15);
            Assert.That(_launched, Is.Empty, "The first launch waits a moment.");

            yield return RunFrames(60);
            Assert.That(_launched, Is.Not.Empty);
        }

        [UnityTest]
        public IEnumerator ClearingDoesNotCountAsMissing()
        {
            _spawner.Restart(11);
            yield return RunFrames(60);
            Assert.That(_spawner.ActiveCount, Is.GreaterThan(0));

            _spawner.StopSpawning();
            _spawner.ClearAll();

            Assert.That(_missed, Is.Empty);
        }

        [UnityTest]
        public IEnumerator AFrozenGameplayClockFreezesFruitInTheAir()
        {
            Fruit fruit = LaunchByHand(new Vector2(0f, 0f), new Vector2(2f, 3f), gravity: 14f);
            _clock.Scale = 0f;
            Vector2 before = fruit.Position;

            yield return RunFrames(30);

            Assert.That(fruit.Position, Is.EqualTo(before));
            Assert.That(fruit.State, Is.EqualTo(FruitState.Flying));
        }

        [UnityTest]
        public IEnumerator AFruitRisingFromBelowTheScreenIsNotMissedButOneThatFallsBackIs()
        {
            float bottom = _bounds.Visible.yMin;
            float startY = bottom - 0.5f - 0.3f;
            Fruit fruit = LaunchByHand(new Vector2(0f, startY), new Vector2(0f, 12f), gravity: 14f);
            _clock.Scale = 0f;

            Assert.That(fruit.Position.y + fruit.Radius, Is.LessThan(bottom), "It starts below the screen.");
            fruit.Step(0.05f);
            Assert.That(fruit.State, Is.EqualTo(FruitState.Flying), "Below the screen but rising is not a miss.");
            Assert.That(_missed, Is.Empty);

            for (int i = 0; i < 400 && fruit.State == FruitState.Flying; i++)
            {
                fruit.Step(0.01f);
            }

            Assert.That(fruit.State, Is.EqualTo(FruitState.Missed));
            Assert.That(_missed.Count, Is.EqualTo(1));
            Assert.That(_missed[0].SpawnId, Is.EqualTo(fruit.SpawnId));
            Assert.That(fruit.gameObject.activeSelf, Is.False, "A missed fruit goes back to the pool.");
            Assert.That(_spawner.Pool.ActiveCount, Is.Zero);
            yield break;
        }

        [UnityTest]
        public IEnumerator ASlicedFruitStopsAndIsNotMissed()
        {
            Fruit fruit = LaunchByHand(new Vector2(0f, 0f), new Vector2(1f, 5f), gravity: 14f);
            _clock.Scale = 1f;
            yield return RunFrames(10);

            Assert.That(fruit.MarkSliced(), Is.True);
            Vector2 stoppedAt = fruit.Position;
            Assert.That(fruit.MarkSliced(), Is.False, "It can only be cut once.");

            yield return RunFrames(120);

            Assert.That(fruit.State, Is.EqualTo(FruitState.Sliced));
            Assert.That(fruit.Position, Is.EqualTo(stoppedAt));
            Assert.That(_missed, Is.Empty);
            fruit.ReturnToPool();
            Assert.That(_spawner.Pool.ActiveCount, Is.Zero);
        }

        [UnityTest]
        public IEnumerator AFruitTakenFromThePoolAgainStartsClean()
        {
            Fruit fruit = LaunchByHand(new Vector2(0f, 0f), new Vector2(1f, 5f), gravity: 14f);
            fruit.MarkSliced();
            fruit.ReturnToPool();

            Fruit again = _spawner.Pool.Get();
            yield return null;

            Assert.That(again, Is.SameAs(fruit), "The pool should reuse the fruit it has.");
            Assert.That(again.State, Is.EqualTo(FruitState.Waiting));
            Assert.That(again.IsLaunched, Is.False);
            Assert.That(again.Velocity, Is.EqualTo(Vector2.zero));
            Assert.That(again.Age, Is.Zero);
            _spawner.Pool.Release(again);
        }

        [UnityTest]
        public IEnumerator PoolsLiveUnderThePoolsRootAndTheRegistryIsAService()
        {
            GameObject poolsRoot = GameObject.Find("Pools");
            Assert.That(poolsRoot, Is.Not.Null);
            Transform container = poolsRoot.transform.Find("Pool Fruit");
            Assert.That(container, Is.Not.Null);
            Assert.That(container.childCount, Is.EqualTo(_spawner.Pool.TotalCount));
            Assert.That(_spawner.Pool.TotalCount, Is.GreaterThanOrEqualTo(24), "The fruit pool is prewarmed from the config.");

            Assert.That(ServiceLocator.TryGet(out PoolRegistry found), Is.True);
            Assert.That(found, Is.SameAs(_registry));
            yield break;
        }

        [UnityTest]
        public IEnumerator TheLaunchDebugViewIsOffByDefaultAndCanBeToggledWhileFruitFly()
        {
            LaunchDebugDraw debugDraw = Object.FindAnyObjectByType<LaunchDebugDraw>(FindObjectsInactive.Include);
            Assert.That(debugDraw, Is.Not.Null);
            Assert.That(debugDraw.enabled, Is.False, "It must be off by default.");

            _spawner.Restart(9);
            for (int i = 0; i < 200; i++)
            {
                debugDraw.enabled = i % 20 < 10;
                yield return null;
            }

            // Any error logged on the way fails the test by itself.
            Assert.That(_launched.Count, Is.GreaterThan(0));
        }

        private void CheckEveryFruitIsFlyingAndInsideTheSides()
        {
            Rect safe = _bounds.Safe;
            for (int i = 0; i < _spawner.Active.Count; i++)
            {
                var fruit = (Fruit)_spawner.Active[i];
                Assert.That(fruit.State, Is.EqualTo(FruitState.Flying), $"Fruit {fruit.SpawnId} is in the pool's active list but not flying.");
                Assert.That(fruit.Position.x - fruit.Radius, Is.GreaterThanOrEqualTo(safe.xMin - Epsilon), $"Fruit {fruit.SpawnId} left the left side.");
                Assert.That(fruit.Position.x + fruit.Radius, Is.LessThanOrEqualTo(safe.xMax + Epsilon), $"Fruit {fruit.SpawnId} left the right side.");
            }
        }

        private void CheckEveryPeakIsInTheAllowedRange()
        {
            LaunchTuning tuning = _spawner.LaunchSettings.Tuning;
            Rect visible = _bounds.Visible;
            float lowest = visible.yMin + (tuning.MinApexFraction * visible.height);
            float highest = visible.yMin + (tuning.MaxApexFraction * visible.height);
            foreach (FruitLaunched launch in _launched)
            {
                // A fruit with a speed multiplier m leaves m times as fast under m squared times the gravity, which is the same
                // arc, only quicker.
                float speed = _spawner.Catalog.Find(launch.FruitId).LaunchSpeedMultiplier;
                float gravity = tuning.Gravity * speed * speed;
                float peak = launch.Position.y + (launch.Velocity.y * launch.Velocity.y / (2f * gravity));
                Assert.That(peak, Is.InRange(lowest - Epsilon, highest + Epsilon), $"Fruit {launch.SpawnId} peaks off target.");
            }
        }

        // Takes a fruit from the pool and launches it at a chosen place, bypassing the spawner.
        private Fruit LaunchByHand(Vector2 position, Vector2 velocity, float gravity)
        {
            Fruit fruit = _spawner.Pool.Get();
            fruit.Bind(_clock, _bounds, _spawner.Pool);
            fruit.Launch(position, velocity, gravity, 0f, 1f, 9000 + _spawner.Pool.ActiveCount);
            return fruit;
        }

        private static IEnumerator RunFrames(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                yield return null;
            }
        }

        private void OnLaunched(FruitLaunched launch)
        {
            _launched.Add(launch);
            _launchFrames.Add(Time.frameCount);
        }

        private void OnMissed(FruitMissed miss) => _missed.Add(miss);

        // Counts without allocating, so it can listen while the allocation meter runs.
        private sealed class Counter
        {
            public int Launches { get; private set; }

            public int Misses { get; private set; }

            public void OnLaunched(FruitLaunched launch) => Launches++;

            public void OnMissed(FruitMissed miss) => Misses++;
        }
    }
}
