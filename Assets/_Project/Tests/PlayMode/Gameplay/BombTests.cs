using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SliceRush.Core;
using SliceRush.Gameplay;
using UnityEngine;
using UnityEngine.TestTools;

namespace SliceRush.Tests.PlayMode
{
    /// <summary>
    /// The seed-pod bomb in the real Game scene: what cutting it does to Freshness, the blade and the run, that nothing the
    /// player does can interrupt the blast or the game over, and when bombs may and may not be launched.
    /// </summary>
    public sealed class BombTests
    {
        private GameSceneDriver _g;
        private readonly List<BombHit> _hits = new List<BombHit>();
        private readonly List<int> _hitFrames = new List<int>();
        private readonly List<FruitSliced> _sliced = new List<FruitSliced>();
        private readonly List<RunEnded> _ended = new List<RunEnded>();
        private readonly List<int> _armed = new List<int>();
        private readonly List<int> _disarmed = new List<int>();
        private readonly List<LaunchRecord> _launches = new List<LaunchRecord>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _g = new GameSceneDriver();
            yield return _g.Load();
            _hits.Clear();
            _hitFrames.Clear();
            _sliced.Clear();
            _ended.Clear();
            _armed.Clear();
            _disarmed.Clear();
            _launches.Clear();
            EventBus.Subscribe<BombHit>(OnHit);
            EventBus.Subscribe<FruitSliced>(OnSliced);
            EventBus.Subscribe<RunEnded>(OnEnded);
            EventBus.Subscribe<BombArmed>(OnArmed);
            EventBus.Subscribe<BombDisarmed>(OnDisarmed);
            EventBus.Subscribe<FruitLaunched>(OnLaunched);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<BombHit>(OnHit);
            EventBus.Unsubscribe<FruitSliced>(OnSliced);
            EventBus.Unsubscribe<RunEnded>(OnEnded);
            EventBus.Unsubscribe<BombArmed>(OnArmed);
            EventBus.Unsubscribe<BombDisarmed>(OnDisarmed);
            EventBus.Unsubscribe<FruitLaunched>(OnLaunched);
            _g.Dispose();
        }

        [UnityTest]
        public IEnumerator ABombAtFullFreshnessTakesFortyFiveStunsTheBladeAndTheRunGoesOn()
        {
            _g.StartQuietRun();
            Assert.That(_g.Freshness.Value, Is.EqualTo(100f));
            var centre = new Vector2(0f, 1f);
            _g.LaunchBomb(centre);

            _g.SwipeThrough(centre, Vector2.right, 2.5f, 0.12);
            yield return _g.PlayScript();

            Assert.That(_hits, Has.Count.EqualTo(1), "The bomb must go off exactly once.");
            Assert.That(_g.Freshness.Value, Is.EqualTo(55f), "100 less the bomb's 45.");
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Running), "A bomb that leaves Freshness above zero doesn't end the run.");
            Assert.That(_g.Run.BombsHit, Is.EqualTo(1));
            Assert.That(_g.Stun.IsStunned, Is.True, "The blade must be stunned.");
            Assert.That(_g.Trail.IsGrey, Is.True, "The trail must turn grey while the blade is stunned.");
            Assert.That(_g.Spawner.BombPool.ActiveCount, Is.Zero, "The bomb goes back to its pool.");
            Assert.That(_g.Detector.Halves.ActiveCount, Is.Zero, "A bomb leaves no halves.");
            Assert.That(_sliced, Is.Empty, "A bomb is not a sliced fruit.");
            Assert.That(_g.Detector.SliceCount, Is.Zero, "Bombs are not counted as slices.");
        }

        [UnityTest]
        public IEnumerator AStunnedBladeCutsNothingAndThenCutsAgainWhenTheStunIsOver()
        {
            _g.StartQuietRun();
            var bombAt = new Vector2(0f, 1f);
            var fruitAt = new Vector2(3f, 1f);
            _g.LaunchBomb(bombAt);
            Fruit fruit = _g.LaunchStationary(fruitAt);
            _g.SwipeThrough(bombAt, Vector2.right, 1.5f, 0.1);
            yield return _g.PlayScript();
            Assert.That(_g.Stun.IsStunned, Is.True);
            float remaining = _g.Stun.Remaining;
            Assert.That(remaining, Is.InRange(0.3f, 0.6f), "About 0.6 s from the blast, less the time that has passed.");

            // A swipe right through the fruit while the blade is stunned.
            _g.SwipeThrough(fruitAt, Vector2.right, 1.2f, 0.1);
            yield return _g.PlayScript();

            Assert.That(_sliced, Is.Empty, "A stunned blade must not cut.");
            Assert.That(fruit.State, Is.EqualTo(FruitState.Flying));

            yield return _g.Seconds(0.8f);
            Assert.That(_g.Stun.IsStunned, Is.False, "The stun is over.");
            Assert.That(_g.Trail.IsGrey, Is.False, "The trail has its colour back.");

            _g.SwipeThrough(fruitAt, Vector2.right, 1.2f, 0.1);
            yield return _g.PlayScript();

            Assert.That(_sliced, Has.Count.EqualTo(1), "The blade cuts again after the stun.");
            Assert.That(fruit.State, Is.EqualTo(FruitState.Sliced));
        }

        [UnityTest]
        public IEnumerator TheBladeIsStunnedForAboutSixTenthsOfASecondFromTheBlast()
        {
            _g.StartQuietRun();
            var centre = new Vector2(0f, 1f);
            _g.LaunchBomb(centre);
            _g.SwipeThrough(centre, Vector2.right, 2f, 0.1);

            while (_hits.Count == 0)
            {
                yield return _g.Frame();
            }

            float start = FrameTime.UnscaledNow;
            while (_g.Stun.IsStunned)
            {
                yield return _g.Frame();
            }

            float stunned = FrameTime.UnscaledNow - start;
            Assert.That(stunned, Is.InRange(0.55f, 0.65f), "The stun lasts the 0.6 s the rules say.");
        }

        [UnityTest]
        public IEnumerator ABlastFreezesGameplayThenBringsItBackAndLeavesNothingBehind()
        {
            _g.StartQuietRun();
            var centre = new Vector2(0f, 1f);
            _g.LaunchBomb(centre);
            Fruit witness = _g.LaunchStationary(new Vector2(-3f, 3f));
            _g.SwipeThrough(centre, Vector2.right, 2f, 0.1);

            while (_hits.Count == 0)
            {
                yield return _g.Frame();
            }

            yield return _g.Frame();
            Assert.That(_g.Clock.EffectiveScale, Is.EqualTo(0f), "Gameplay is frozen at the start of the blast.");
            Assert.That(_g.Blast.Phase, Is.EqualTo(BlastPhase.Freeze));
            Assert.That(_g.Ring.IsPlaying, Is.True, "The shockwave ring spreads.");
            Assert.That(_g.Shake.IsShaking, Is.True, "The camera shakes.");
            Assert.That(_g.Blast.Explosions.ActiveCount, Is.EqualTo(1), "An explosion bursts.");

            // A fruit launched flying would not move while frozen. The witness is still, so check the clock's delta instead.
            Assert.That(_g.Clock.DeltaTime, Is.EqualTo(0f));

            yield return _g.Seconds(0.1f);
            Assert.That(_g.Blast.Phase, Is.EqualTo(BlastPhase.Freeze));
            Assert.That(_g.Clock.EffectiveScale, Is.EqualTo(0f));

            yield return _g.Seconds(0.25f);
            Assert.That(_g.Blast.Phase, Is.EqualTo(BlastPhase.Recover));
            Assert.That(_g.Clock.EffectiveScale, Is.GreaterThan(0f).And.LessThan(1f), "Gameplay eases back.");

            yield return _g.Seconds(0.6f);
            Assert.That(_g.Blast.Phase, Is.EqualTo(BlastPhase.Idle), "The blast is over and ready for the next.");
            Assert.That(_g.Clock.EffectiveScale, Is.EqualTo(1f), "Normal speed is back.");
            Assert.That(_g.Shake.IsShaking, Is.False);
            Assert.That(_g.Shake.Offset.magnitude, Is.LessThan(1e-5f), "The camera is back where it was.");
            Assert.That(_g.Ring.IsPlaying, Is.False);
            Assert.That(witness.State, Is.EqualTo(FruitState.Flying));
        }

        [UnityTest]
        public IEnumerator AFatalBombPlaysTheBlastThenFadesToSepiaThenEndsTheRunWithCauseBomb()
        {
            _g.StartQuietRun();

            // Freshness 100 -> 55 (a bomb) -> 30 (a large fruit missed), then a second bomb ends it.
            var first = new Vector2(0f, 1f);
            _g.LaunchBomb(first);
            _g.SwipeThrough(first, Vector2.right, 2f, 0.1);
            yield return _g.PlayScript();
            yield return _g.Seconds(1f);
            Assert.That(_g.Freshness.Value, Is.EqualTo(55f));
            Assert.That(_g.Stun.IsStunned, Is.False);

            _g.LaunchToMiss(0f, "watermelon");
            yield return _g.Seconds(1f);
            Assert.That(_g.Freshness.Value, Is.EqualTo(30f), "A large fruit missed costs 25.");

            var second = new Vector2(1f, 1f);
            _g.LaunchBomb(second);
            _g.SwipeThrough(second, Vector2.right, 2f, 0.1);
            while (_hits.Count < 2)
            {
                yield return _g.Frame();
            }

            yield return _g.Frame();
            Assert.That(_g.Freshness.Value, Is.EqualTo(0f));
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Ending));
            Assert.That(_g.Spawner.IsSpawning, Is.False, "Spawning stops when the run ends.");
            Assert.That(_g.Blast.Phase, Is.EqualTo(BlastPhase.Freeze), "A fatal bomb freezes first.");
            Assert.That(_ended, Is.Empty, "The run is not over until its ending has played.");

            yield return _g.Seconds(0.5f);
            Assert.That(_g.Blast.Phase, Is.EqualTo(BlastPhase.Fade));
            Assert.That(_g.Sepia.Alpha, Is.GreaterThan(0f).And.LessThan(_g.Rules.SepiaMaxAlpha), "The sepia is coming in.");
            Assert.That(_ended, Is.Empty);

            yield return _g.Seconds(0.8f);
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Ended));
            Assert.That(_ended, Has.Count.EqualTo(1), "RunEnded is published exactly once.");
            RunResult result = _ended[0].Result;
            Assert.That(result.Cause, Is.EqualTo(RunEndCause.Bomb));
            Assert.That(result.BombsHit, Is.EqualTo(2));
            Assert.That(result.FruitsMissed, Is.EqualTo(1));
            Assert.That(result.FruitsSliced, Is.Zero);
            Assert.That(result.Mode, Is.EqualTo(GameMode.Survival));
            Assert.That(result.Score, Is.Zero, "The score is a placeholder until scoring is built.");
            Assert.That(result.DurationSeconds, Is.GreaterThan(1.5f), "Gameplay seconds: the freezes and the fade are not counted.");
            Assert.That(_g.Sepia.Alpha, Is.EqualTo(_g.Rules.SepiaMaxAlpha).Within(1e-3f));
            Assert.That(_g.Stun.IsStunned, Is.True, "The blade stays dead after the run is over.");
            Assert.That(_g.Clock.EffectiveScale, Is.EqualTo(0f), "Flying objects hang frozen under the sepia.");
        }

        [UnityTest]
        public IEnumerator NothingTheBladeDoesChangesABlastOrTheGameOverOrWhenTheyEnd()
        {
            _g.StartQuietRun();
            Fruit bystander = _g.LaunchStationary(new Vector2(-3f, 1f));

            // Take Freshness down so the bomb is fatal: 100 - 25 - 25 - 12 = 38, under the bomb's 45.
            _g.Freshness.Meter.DrainMiss(FruitSize.Large);
            _g.Freshness.Meter.DrainMiss(FruitSize.Large);
            _g.Freshness.Meter.DrainMiss(FruitSize.Small);
            Assert.That(_g.Freshness.Value, Is.EqualTo(38f));

            var centre = new Vector2(1f, 1f);
            _g.LaunchBomb(centre);
            _g.SwipeThrough(centre, Vector2.right, 2f, 0.1);
            while (_hits.Count == 0)
            {
                yield return _g.Frame();
            }

            int hitFrame = Time.frameCount;

            // From the first frame of the blast, the player swipes wildly through the bystander again and again.
            for (int i = 0; i < 6; i++)
            {
                _g.SwipeThrough(new Vector2(-3f, 1f), Vector2.right, 1.5f, 0.08);
                _g.SwipeThrough(new Vector2(-3f, 1f), Vector2.up, 1.5f, 0.08);
            }

            int leftFreeze = 0;
            while (_g.Blast.Phase == BlastPhase.Freeze || _g.Blast.Phase == BlastPhase.Idle)
            {
                yield return _g.Frame();
                if (++leftFreeze > 120)
                {
                    Assert.Fail("The freeze never ended.");
                }
            }

            int freezeFrames = Time.frameCount - hitFrame;
            Assert.That(freezeFrames, Is.InRange(14, 17), "The freeze lasts 0.25 s, 15 frames, whatever the player does.");
            Assert.That(_g.Blast.Phase, Is.EqualTo(BlastPhase.Fade));

            while (_g.Run.State != RunState.Ended)
            {
                yield return _g.Frame();
                if (++leftFreeze > 400)
                {
                    Assert.Fail("The run never ended.");
                }
            }

            int totalFrames = Time.frameCount - hitFrame;
            Assert.That(totalFrames, Is.InRange(62, 66), "Freeze 0.25 s plus fade 0.8 s is 63 frames.");
            Assert.That(_sliced, Is.Empty, "Nothing was cut by the swipes.");
            Assert.That(bystander.State, Is.EqualTo(FruitState.Flying));
            Assert.That(_ended, Has.Count.EqualTo(1));
            Assert.That(_ended[0].Result.Cause, Is.EqualTo(RunEndCause.Bomb));

            // Swiping after the end changes nothing either.
            _g.SwipeThrough(new Vector2(-3f, 1f), Vector2.right, 1.5f, 0.08);
            yield return _g.PlayScript();
            Assert.That(_sliced, Is.Empty);
            Assert.That(_ended, Has.Count.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ABombThatFallsOffTheScreenIsHarmlessAndSilent()
        {
            _g.StartQuietRun();

            _g.LaunchBomb(new Vector2(0f, _g.Bounds.Visible.yMin + 0.3f), new Vector2(0f, -4f), 0f, 0f);
            Assert.That(_g.Spawner.BombPool.ActiveCount, Is.EqualTo(1));
            yield return _g.Seconds(0.8f);

            Assert.That(_g.Spawner.BombPool.ActiveCount, Is.Zero, "It went back to its pool.");
            Assert.That(_hits, Is.Empty);
            Assert.That(_g.Freshness.Value, Is.EqualTo(100f), "A bomb that is missed costs nothing.");
            Assert.That(_g.Run.FruitsMissed, Is.Zero, "A bomb is not a missed fruit.");
            Assert.That(_g.Puddles.ActiveCount, Is.Zero, "A bomb leaves no puddle.");
            Assert.That(_g.Blast.Phase, Is.EqualTo(BlastPhase.Idle));
            Assert.That(_g.Stun.IsStunned, Is.False);
        }

        [UnityTest]
        public IEnumerator ABombIsArmedWhileItFliesAndDisarmedWhenItIsCutMissedOrCleared()
        {
            _g.StartQuietRun();
            Bomb cut = _g.LaunchBomb(new Vector2(-2f, 1f));
            Bomb missed = _g.LaunchBomb(new Vector2(2f, _g.Bounds.Visible.yMin + 0.3f), new Vector2(0f, -4f), 0f, 0f);
            Bomb cleared = _g.LaunchBomb(new Vector2(4f, 3f));
            int cutId = cut.SpawnId;
            int missedId = missed.SpawnId;
            int clearedId = cleared.SpawnId;
            Assert.That(_armed, Has.Count.EqualTo(3), "Each bomb arms as it launches: that is the ticking loop's cue.");
            Assert.That(cut.IsArmed && missed.IsArmed && cleared.IsArmed, Is.True);

            _g.SwipeThrough(new Vector2(-2f, 1f), Vector2.right, 1.5f, 0.1);
            yield return _g.PlayScript();
            Assert.That(_disarmed, Does.Contain(cutId), "A cut bomb stops ticking.");

            yield return _g.Seconds(1f);
            Assert.That(_disarmed, Does.Contain(missedId), "A missed bomb stops ticking.");

            _g.Spawner.ClearAll();
            Assert.That(_disarmed, Does.Contain(clearedId), "A cleared bomb stops ticking.");
            Assert.That(_disarmed.OrderBy(x => x), Is.EqualTo(_armed.OrderBy(x => x)), "Every arm has exactly one disarm.");
        }

        [UnityTest]
        public IEnumerator TheCoreIsInFrontOfThePodPulsesAndDoesNotSpinWithIt()
        {
            _g.StartQuietRun();
            Bomb bomb = _g.LaunchBomb(new Vector2(0f, 2f), Vector2.zero, 0f, 180f);
            SpriteRenderer core = bomb.Core;
            Assert.That(core, Is.Not.Null, "The bomb has a glowing core.");

            float lowest = float.MaxValue;
            float highest = float.MinValue;
            for (int i = 0; i < 60; i++)
            {
                yield return _g.Frame();
                lowest = Mathf.Min(lowest, core.color.a);
                highest = Mathf.Max(highest, core.color.a);

                // The pod spins in Update and the core is put straight in LateUpdate, which has not run yet when the
                // test wakes: allow the one frame of spin (3 degrees at 180 degrees a second), nothing more.
                Assert.That(Quaternion.Angle(core.transform.rotation, Quaternion.identity), Is.LessThan(4f), "The core faces the camera however the pod turns.");
                Assert.That(core.transform.position.z, Is.LessThan(bomb.transform.position.z - bomb.Radius), "The core is in front of the pod.");
            }

            Assert.That(highest, Is.EqualTo(1f).Within(0.05f));
            Assert.That(lowest, Is.LessThan(0.8f), "The core pulses: it dims and brightens.");
            Assert.That(Quaternion.Angle(bomb.transform.rotation, Quaternion.identity), Is.GreaterThan(10f), "The pod itself turns.");
            Assert.That(core.color.r, Is.GreaterThan(0.9f), "The glow is bright yellow.");
            Assert.That(bomb.Fuse.isPlaying, Is.True, "The fuse throws sparks while the bomb flies.");
        }

        [UnityTest]
        public IEnumerator ThePulseCarriesOnThroughAFreeze()
        {
            _g.StartQuietRun();
            Bomb bomb = _g.LaunchBomb(new Vector2(0f, 2f));
            _g.Clock.SlowMo(0f, 3f, 0f, 0f);
            Assert.That(_g.Clock.EffectiveScale, Is.EqualTo(0f));

            float first = bomb.Core.color.a;
            float lowest = first;
            float highest = first;
            for (int i = 0; i < 60; i++)
            {
                yield return _g.Frame();
                lowest = Mathf.Min(lowest, bomb.Core.color.a);
                highest = Mathf.Max(highest, bomb.Core.color.a);
            }

            Assert.That(highest - lowest, Is.GreaterThan(0.1f), "The core keeps pulsing while gameplay is frozen.");
        }

        [UnityTest]
        public IEnumerator BombsNeverLaunchInTheFirstFiveSecondsAndNeverTwoInABurstInTheFirstThirty()
        {
            // A bomb every time the rules allow, so the rules are all that holds them back.
            _g.Spawner.UseBombRules(new BombSpawnRules(1f, 5f, 30f));
            _g.Run.StartRun();
            _g.Spawner.Restart(1234);
            _g.Clock.Scale = 4f;

            // Misses would end the run, so Freshness is topped up. This test is about the launches.
            int frames = 0;
            while (_g.Run.RunSeconds < 70f)
            {
                yield return _g.Frame();
                _g.Freshness.ResetFreshness();
                Assert.That(++frames, Is.LessThan(3000), "The run never reached 70 seconds.");
            }

            var bombs = _launches.Where(l => l.Id == Bomb.BombId).ToList();
            Assert.That(bombs, Is.Not.Empty, "Bombs launch once the rules allow.");
            Assert.That(bombs.Min(b => b.RunSeconds), Is.GreaterThanOrEqualTo(5f), "No bomb in the first five seconds.");
            Assert.That(_launches.Any(l => l.Id != Bomb.BombId && l.RunSeconds < 5f), Is.True, "Fruit do launch in the first five seconds.");

            var early = bombs.Where(b => b.RunSeconds < 30f).GroupBy(b => b.Burst);
            Assert.That(early.All(group => group.Count() == 1), Is.True, "Two bombs in one burst in the first 30 s.");

            var late = bombs.Where(b => b.RunSeconds >= 30f).GroupBy(b => b.Burst);
            Assert.That(late.Any(group => group.Count() >= 2), Is.True, "After 30 s a burst may hold more than one bomb.");
        }

        [UnityTest]
        public IEnumerator NoBombsLaunchWhileNoRunIsGoing()
        {
            _g.Spawner.UseBombRules(new BombSpawnRules(1f, 0f, 0f));
            _g.Spawner.Restart(99);
            _g.Clock.Scale = 4f;
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Idle));

            yield return _g.Seconds(8f);

            Assert.That(_launches.Count, Is.GreaterThan(10), "Fruit launch.");
            Assert.That(_launches.Any(l => l.Id == Bomb.BombId), Is.False, "No bomb launches outside a run.");
            Assert.That(_g.Spawner.BombPool.TotalCount, Is.EqualTo(_g.Spawner.BombPool.FreeCount));
        }

        [UnityTest]
        public IEnumerator BombsAreLaunchedByTheSameSeedInTheSameWay()
        {
            var first = new List<LaunchRecord>();
            var second = new List<LaunchRecord>();
            _g.Spawner.UseBombRules(new BombSpawnRules(0.5f, 0f, 0f));

            yield return RecordSeededRun(first);
            yield return RecordSeededRun(second);

            Assert.That(first.Count, Is.GreaterThan(20));
            Assert.That(first.Select(l => l.Id), Is.EqualTo(second.Select(l => l.Id)), "The same seed launches the same things.");
            Assert.That(first.Any(l => l.Id == Bomb.BombId), Is.True);
        }

        private IEnumerator RecordSeededRun(List<LaunchRecord> into)
        {
            _launches.Clear();
            _g.Run.StartRun();
            _g.Spawner.Restart(4242);

            // Starting a run puts the clock back to normal speed, so speed it up after.
            _g.Clock.Scale = 4f;
            for (int i = 0; i < 600; i++)
            {
                yield return _g.Frame();
                _g.Freshness.ResetFreshness();
            }

            into.AddRange(_launches);
        }

        private void OnHit(BombHit hit)
        {
            _hits.Add(hit);
            _hitFrames.Add(Time.frameCount);
        }

        private void OnSliced(FruitSliced sliced)
        {
            _sliced.Add(sliced);
        }

        private void OnEnded(RunEnded ended)
        {
            _ended.Add(ended);
        }

        private void OnArmed(BombArmed armed)
        {
            _armed.Add(armed.SpawnId);
        }

        private void OnDisarmed(BombDisarmed disarmed)
        {
            _disarmed.Add(disarmed.SpawnId);
        }

        private void OnLaunched(FruitLaunched launched)
        {
            _launches.Add(new LaunchRecord(launched.FruitId, launched.BurstId, _g.Run.RunSeconds));
        }

        private readonly struct LaunchRecord
        {
            public LaunchRecord(string id, int burst, float runSeconds)
            {
                Id = id;
                Burst = burst;
                RunSeconds = runSeconds;
            }

            public string Id { get; }

            public int Burst { get; }

            public float RunSeconds { get; }
        }
    }
}
