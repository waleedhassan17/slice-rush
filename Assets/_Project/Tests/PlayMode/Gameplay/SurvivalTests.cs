using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using SliceRush.Core;
using SliceRush.Data;
using SliceRush.Gameplay;
using SliceRush.Services;
using SliceRush.UI;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace SliceRush.Tests.PlayMode
{
    /// <summary>
    /// The Freshness meter and what a miss looks like, in the real Game scene: what each fruit costs, what a chain gives
    /// back, what the meter does when it runs low, the bruise puddle that rises where a fruit fell, and what happens when
    /// the meter reaches nothing.
    /// </summary>
    public sealed class SurvivalTests
    {
        private GameSceneDriver _g;
        private NullAudioService _audio;
        private readonly List<FreshnessChanged> _changes = new List<FreshnessChanged>();
        private readonly List<FreshnessEmpty> _empties = new List<FreshnessEmpty>();
        private readonly List<RunEnded> _ended = new List<RunEnded>();
        private bool _freezeWasOn;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _g = new GameSceneDriver();
            yield return _g.Load();
            _audio = new NullAudioService();
            ServiceLocator.Register<IAudioService>(_audio);
            _changes.Clear();
            _empties.Clear();
            _ended.Clear();
            _freezeWasOn = _g.Rules.FreezeOnGameOver;
            EventBus.Subscribe<FreshnessChanged>(OnChanged);
            EventBus.Subscribe<FreshnessEmpty>(OnEmpty);
            EventBus.Subscribe<RunEnded>(OnEnded);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<FreshnessChanged>(OnChanged);
            EventBus.Unsubscribe<FreshnessEmpty>(OnEmpty);
            EventBus.Unsubscribe<RunEnded>(OnEnded);
            ServiceLocator.Unregister<IAudioService>(_audio);
            SetFreezeOnGameOver(_freezeWasOn);
            _g.Dispose();
        }

        [UnityTest]
        public IEnumerator EachMissedFruitCostsFreshnessBySize()
        {
            _g.StartQuietRun();
            var expected = new (string id, float cost)[]
            {
                ("lime", 12f), ("kiwi", 12f), ("plum", 12f),
                ("apple", 18f), ("orange", 18f), ("lemon", 18f), ("peach", 18f),
                ("watermelon", 25f),
            };

            foreach ((string id, float cost) in expected)
            {
                _g.Freshness.ResetFreshness();
                Fruit fruit = _g.LaunchToMiss(0f, id);
                while (fruit.State == FruitState.Flying)
                {
                    yield return _g.Frame();
                }

                Assert.That(_g.Freshness.Value, Is.EqualTo(100f - cost), $"A missed {id} costs {cost}.");
            }

            Assert.That(_g.Run.FruitsMissed, Is.EqualTo(expected.Length));
        }

        [UnityTest]
        public IEnumerator AMissPublishesTheChangeAndEmptyIsPublishedExactlyOnce()
        {
            _g.StartQuietRun();
            _changes.Clear();

            for (int i = 0; i < 4; i++)
            {
                _g.LaunchToMiss(-2f + i, "watermelon");
                yield return _g.Seconds(0.5f);
            }

            Assert.That(_g.Freshness.Value, Is.Zero, "Four large fruit is 100.");
            Assert.That(_changes, Has.Count.EqualTo(4));
            Assert.That(_changes[0].OldValue, Is.EqualTo(100f));
            Assert.That(_changes[0].NewValue, Is.EqualTo(75f));
            Assert.That(_changes[0].Reason, Is.EqualTo(FreshnessReason.Miss));
            Assert.That(_empties, Has.Count.EqualTo(1), "FreshnessEmpty comes once.");

            // More misses after it is empty change nothing.
            _g.LaunchToMiss(3f, "watermelon");
            yield return _g.Seconds(1.5f);
            Assert.That(_changes, Has.Count.EqualTo(4));
            Assert.That(_empties, Has.Count.EqualTo(1));
            Assert.That(_g.Freshness.Value, Is.Zero);
        }

        [UnityTest]
        public IEnumerator EmptyFreshnessPlaysTheGameOverAndEndsTheRunWithCauseFreshnessEmpty()
        {
            _g.StartQuietRun();
            for (int i = 0; i < 4; i++)
            {
                _g.LaunchToMiss(-2f + i, "watermelon");
                yield return _g.Seconds(0.4f);
            }

            Assert.That(_g.Run.State, Is.EqualTo(RunState.Ending), "The ending is playing.");
            Assert.That(_g.Spawner.IsSpawning, Is.False);
            Assert.That(_g.Blast.Phase, Is.EqualTo(BlastPhase.Fade));
            Assert.That(_g.Stun.IsStunned, Is.True, "The blade can't cut while the game is ending.");
            Assert.That(_g.Sepia.Alpha, Is.GreaterThan(0f), "The sepia is coming in.");
            Assert.That(_ended, Is.Empty);

            yield return _g.Seconds(1f);

            Assert.That(_g.Run.State, Is.EqualTo(RunState.Ended));
            Assert.That(_ended, Has.Count.EqualTo(1));
            Assert.That(_ended[0].Result.Cause, Is.EqualTo(RunEndCause.FreshnessEmpty));
            Assert.That(_ended[0].Result.FruitsMissed, Is.EqualTo(4));
            Assert.That(_ended[0].Result.BombsHit, Is.Zero);
            Assert.That(_g.Sepia.Alpha, Is.EqualTo(_g.Rules.SepiaMaxAlpha).Within(1e-3f));
            Assert.That(_g.Clock.EffectiveScale, Is.Zero, "Frozen under the sepia, as the rules ask.");
        }

        [UnityTest]
        public IEnumerator WhenTheRulesLetFlyingFruitFinishTheirArcTheyDo()
        {
            SetFreezeOnGameOver(false);
            _g.StartQuietRun();
            Fruit flyer = _g.LaunchFruit(new Vector2(4f, 0f), new Vector2(0f, 2f), 1f, "apple");
            _g.Freshness.Meter.DrainMiss(FruitSize.Large);
            _g.Freshness.Meter.DrainMiss(FruitSize.Large);
            _g.Freshness.Meter.DrainMiss(FruitSize.Large);
            _g.Freshness.Meter.DrainMiss(FruitSize.Large);
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Ending));

            Vector3 before = flyer.transform.position;
            yield return _g.Seconds(0.3f);
            Assert.That(flyer.transform.position, Is.Not.EqualTo(before), "Flying objects keep flying while it ends.");

            yield return _g.Seconds(1f);
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Ended));
            Assert.That(_g.Clock.EffectiveScale, Is.EqualTo(1f), "The clock is back to normal.");
            Assert.That(_g.Spawner.IsSpawning, Is.False, "Nothing new is launched.");
        }

        [UnityTest]
        public IEnumerator HalvesNeverCostFreshness()
        {
            _g.StartQuietRun();

            // Under gravity, so the halves fall off the bottom of the screen.
            _g.LaunchFruit(new Vector2(0f, 1f), Vector2.zero, 12f, "apple");
            _g.SwipeThrough(new Vector2(0f, 0.9f), Vector2.right, 1.5f, 0.1);
            yield return _g.PlayScript();
            Assert.That(_g.Detector.Halves.ActiveCount, Is.EqualTo(2), "The fruit made two halves.");

            // The halves fall off the bottom of the screen.
            int frames = 0;
            while (_g.Detector.Halves.ActiveCount > 0)
            {
                yield return _g.Frame();
                Assert.That(++frames, Is.LessThan(600), "The halves never left.");
            }

            Assert.That(_g.Freshness.Value, Is.EqualTo(100f), "A half that falls away costs nothing.");
            Assert.That(_g.Run.FruitsMissed, Is.Zero);
            Assert.That(_g.Puddles.ActiveCount, Is.Zero, "A half leaves no puddle.");
            Assert.That(_changes, Is.Empty);
        }

        [UnityTest]
        public IEnumerator ASwipeThroughThreeFruitGivesBackTwelveAndSmallerCutsGiveNothing()
        {
            _g.StartQuietRun();
            _g.Freshness.Meter.DrainMiss(FruitSize.Large);
            _g.Freshness.Meter.DrainMiss(FruitSize.Large);
            Assert.That(_g.Freshness.Value, Is.EqualTo(50f));
            _changes.Clear();

            // Two fruit in one swipe: not a chain.
            _g.LaunchStationary(new Vector2(-1.5f, 1f));
            _g.LaunchStationary(new Vector2(1.5f, 1f));
            _g.SwipeThrough(new Vector2(0f, 1f), Vector2.right, 3.5f, 0.15);
            yield return _g.PlayScript();
            Assert.That(_g.Run.FruitsSliced, Is.EqualTo(2));
            Assert.That(_g.Freshness.Value, Is.EqualTo(50f), "Two in a swipe isn't a chain.");

            // Three fruit, three swipes, one each: not a chain either.
            for (int i = 0; i < 3; i++)
            {
                var at = new Vector2(-2f + (2f * i), 1f);
                _g.LaunchStationary(at);
                _g.SwipeThrough(at, Vector2.right, 1.2f, 0.1);
                yield return _g.PlayScript();
            }

            Assert.That(_g.Run.FruitsSliced, Is.EqualTo(5));
            Assert.That(_g.Freshness.Value, Is.EqualTo(50f), "Fruit in separate swipes never chain.");
            Assert.That(_changes, Is.Empty);

            // Three in one swipe: a chain, and the third gives back all three's worth: 3 x 4.
            _g.LaunchStationary(new Vector2(-2.5f, 1f));
            _g.LaunchStationary(new Vector2(0f, 1f));
            _g.LaunchStationary(new Vector2(2.5f, 1f));
            _g.SwipeThrough(new Vector2(0f, 1f), Vector2.right, 4.5f, 0.2);
            yield return _g.PlayScript();

            Assert.That(_g.Run.FruitsSliced, Is.EqualTo(8));
            Assert.That(_g.Freshness.Value, Is.EqualTo(62f), "50 and a chain of three: 3 x 4.");
            Assert.That(_changes[_changes.Count - 1].Reason, Is.EqualTo(FreshnessReason.Chain));

            // And a fourth in the same swipe adds 4 more.
            for (int i = 0; i < 4; i++)
            {
                _g.LaunchStationary(new Vector2(-3f + (2f * i), 1f));
            }

            _g.SwipeThrough(new Vector2(0f, 1f), Vector2.right, 4.5f, 0.2);
            yield return _g.PlayScript();
            Assert.That(_g.Freshness.Value, Is.EqualTo(78f), "A chain of four: 62 + 3 x 4 + 4.");
        }

        [UnityTest]
        public IEnumerator FreshnessIsNeverMoreThanAHundred()
        {
            _g.StartQuietRun();
            _g.Freshness.Meter.DrainMiss(FruitSize.Small);

            for (int i = 0; i < 4; i++)
            {
                _g.LaunchStationary(new Vector2(-3f + (2f * i), 1f));
            }

            _g.SwipeThrough(new Vector2(0f, 1f), Vector2.right, 4.5f, 0.2);
            yield return _g.PlayScript();

            Assert.That(_g.Freshness.Value, Is.EqualTo(100f));
            Assert.That(_g.Freshness.DisplayedNumber, Is.EqualTo(100));
            Assert.That(_g.Freshness.FillFraction, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator TheMeterShowsFreshnessAsANumberAndAFilledBar()
        {
            _g.StartQuietRun();
            Assert.That(_g.Freshness.DisplayedNumber, Is.EqualTo(100));
            Assert.That(_g.Freshness.FillFraction, Is.EqualTo(1f));

            _g.Freshness.Meter.DrainMiss(FruitSize.Large);
            _g.Freshness.Meter.DrainMiss(FruitSize.Medium);
            yield return _g.Frame();

            Assert.That(_g.Freshness.Value, Is.EqualTo(57f));
            Assert.That(_g.Freshness.DisplayedNumber, Is.EqualTo(57));
            Assert.That(_g.Freshness.FillFraction, Is.EqualTo(0.57f).Within(1e-4f));
        }

        [UnityTest]
        public IEnumerator BelowTwentyFiveTheMeterPulsesAndTheMusicDarkens()
        {
            _g.StartQuietRun();

            // Exactly 25 is not below 25.
            _g.Freshness.Meter.DrainMiss(FruitSize.Large);
            _g.Freshness.Meter.DrainMiss(FruitSize.Large);
            _g.Freshness.Meter.DrainMiss(FruitSize.Large);
            Assert.That(_g.Freshness.Value, Is.EqualTo(25f));
            yield return _g.Seconds(1f);
            Assert.That(_g.Freshness.IsLow, Is.False);
            Assert.That(_g.Freshness.BarScale, Is.EqualTo(1f));
            Assert.That(_g.Freshness.MusicDarkness, Is.Zero);
            Assert.That(_audio.MusicDarkness, Is.Zero);

            _g.Freshness.Meter.DrainMiss(FruitSize.Small);
            Assert.That(_g.Freshness.IsLow, Is.True, "13 is below 25.");

            float smallest = float.MaxValue;
            float biggest = float.MinValue;
            for (int i = 0; i < 90; i++)
            {
                yield return _g.Frame();
                smallest = Mathf.Min(smallest, _g.Freshness.BarScale);
                biggest = Mathf.Max(biggest, _g.Freshness.BarScale);
            }

            Assert.That(biggest - smallest, Is.GreaterThan(0.03f), "The meter swells and shrinks.");
            Assert.That(smallest, Is.GreaterThanOrEqualTo(1f));
            Assert.That(_g.Freshness.MusicDarkness, Is.EqualTo(1f), "The music is fully darkened.");
            Assert.That(_audio.MusicDarkness, Is.EqualTo(1f), "And the audio service was told.");

            // A chain brings it back over the line: the pulse stops and the music brightens again.
            for (int i = 0; i < 3; i++)
            {
                _g.LaunchStationary(new Vector2(-2.5f + (2.5f * i), 1f));
            }

            _g.SwipeThrough(new Vector2(0f, 1f), Vector2.right, 4.5f, 0.2);
            yield return _g.PlayScript();
            yield return _g.Seconds(1f);

            Assert.That(_g.Freshness.Value, Is.EqualTo(25f), "13 and a chain of three: 12.");
            Assert.That(_g.Freshness.IsLow, Is.False);
            Assert.That(_g.Freshness.BarScale, Is.EqualTo(1f));
            Assert.That(_g.Freshness.MusicDarkness, Is.Zero);
            Assert.That(_audio.MusicDarkness, Is.Zero);
        }

        [UnityTest]
        public IEnumerator AMissLeavesABruisePuddleThatRisesAndFadesOverASecond()
        {
            _g.StartQuietRun();
            Rect visible = _g.Bounds.Visible;
            _g.LaunchToMiss(2f, "apple");
            while (_g.Puddles.ActiveCount == 0)
            {
                yield return _g.Frame();
            }

            Assert.That(_audio.LastSfxKey, Is.EqualTo("sfx_squelch"), "The fruit lands with a squelch.");
            Assert.That(_audio.SfxRequestCount, Is.EqualTo(1));
            MissPuddle puddle = _g.Puddles.Pool.Active[0];
            Assert.That(puddle.BottomY, Is.EqualTo(visible.yMin).Within(1e-3f), "It rises from the bottom edge.");
            Assert.That(puddle.CenterX, Is.EqualTo(2f).Within(0.3f), "Where the fruit fell.");
            Assert.That(puddle.Rise, Is.LessThan(0.5f), "It has just begun to rise.");
            Color bruise = _g.Rules.PuddleColor;
            Assert.That(puddle.CurrentColor.r, Is.EqualTo(bruise.r).Within(0.01f));
            Assert.That(puddle.CurrentColor.g, Is.EqualTo(bruise.g).Within(0.01f));
            Assert.That(puddle.CurrentColor.b, Is.EqualTo(bruise.b).Within(0.01f));

            float lastAlpha = puddle.CurrentColor.a;
            yield return _g.Seconds(0.1f);
            Assert.That(puddle.Rise, Is.GreaterThan(0.3f), "It is rising.");
            yield return _g.Seconds(0.3f);
            Assert.That(puddle.Rise, Is.EqualTo(1f).Within(1e-3f), "It has finished rising.");
            Assert.That(puddle.CurrentColor.a, Is.LessThan(lastAlpha), "And fading.");
            float height = puddle.transform.localScale.y;
            Assert.That(height, Is.GreaterThan(0.1f));

            yield return _g.Seconds(0.4f);
            Assert.That(_g.Puddles.ActiveCount, Is.EqualTo(1), "Still there at 0.8 s.");
            Assert.That(puddle.CurrentColor.a, Is.LessThan(0.3f).And.GreaterThan(0f), "Nearly gone.");

            yield return _g.Seconds(0.4f);
            Assert.That(_g.Puddles.ActiveCount, Is.Zero, "Gone after the second.");
            Assert.That(_g.Puddles.Pool.FreeCount, Is.EqualTo(_g.Puddles.Pool.TotalCount), "And back in its pool.");
        }

        [UnityTest]
        public IEnumerator NoMoreThanEightPuddlesAtOnceAndTheOldestGoesFirst()
        {
            _g.StartQuietRun();
            int cap = _g.Puddles.Cap;
            Assert.That(cap, Is.EqualTo(8));

            int made = 0;
            int highest = 0;
            for (int i = 0; i < 12; i++)
            {
                _g.Freshness.ResetFreshness();
                _g.LaunchToMiss(-5f + i, "lime");
                for (int f = 0; f < 4; f++)
                {
                    yield return _g.Frame();
                    highest = Mathf.Max(highest, _g.Puddles.ActiveCount);
                }

                made++;
            }

            Assert.That(made, Is.EqualTo(12));
            Assert.That(highest, Is.EqualTo(8), "Twelve misses in a second never make more than eight puddles.");
            Assert.That(_g.Puddles.Pool.GrowCount, Is.Zero, "The pool is big enough.");
        }

        [UnityTest]
        public IEnumerator NothingCountsOutsideARun()
        {
            // No run is going: Idle.
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Idle));
            Fruit idle = _g.LaunchToMiss(0f, "watermelon");
            while (idle.State == FruitState.Flying)
            {
                yield return _g.Frame();
            }

            Assert.That(_g.Freshness.Value, Is.EqualTo(100f), "A fruit missed with no run going costs nothing.");
            Assert.That(_g.Puddles.ActiveCount, Is.Zero);
            Assert.That(_g.Run.FruitsMissed, Is.Zero);

            // And once a run is over.
            _g.StartQuietRun();
            _g.Run.EndRun(RunEndCause.Quit);
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Ended));
            _g.Freshness.Meter.DrainMiss(FruitSize.Small);
            float afterEnd = _g.Freshness.Value;
            Fruit late = _g.LaunchToMiss(0f, "watermelon");
            while (late.State == FruitState.Flying)
            {
                yield return _g.Frame();
            }

            Assert.That(_g.Freshness.Value, Is.EqualTo(afterEnd), "A fruit missed after the run ended costs nothing.");
            Assert.That(_g.Puddles.ActiveCount, Is.Zero);
            Assert.That(_g.Run.FruitsMissed, Is.Zero);
        }

        [UnityTest]
        public IEnumerator MissesPuddlesAndTheLowMeterAllocateNothing()
        {
            _g.StartQuietRun();
            var meter = new AllocationMeter();

            // TextMeshPro makes a little garbage each time the number's text changes (a Known issue in PROGRESS.md).
            // That is once per miss, not per frame, and it is not the code under test, so the label is hidden here.
            TMP_Text number = _g.Leaf.GetComponentInChildren<TMP_Text>(true);
            Assert.That(number, Is.Not.Null, "The HUD has its number.");
            GameObject label = number.gameObject;
            label.SetActive(false);

            // Warm up: the first miss makes the event channels and the first low frame sets the music.
            for (int i = 0; i < 3; i++)
            {
                _g.Freshness.ResetFreshness();
                _g.LaunchToMiss(i, "lime");
                yield return _g.Seconds(0.3f);
            }

            var probes = new GameObject("Probes");
            AllocationProbeStart first = probes.AddComponent<AllocationProbeStart>();
            AllocationProbeEnd last = probes.AddComponent<AllocationProbeEnd>();
            first.Meter = meter;
            last.Meter = meter;

            for (int cycle = 0; cycle < 8; cycle++)
            {
                // To 32, so the next small miss is low.
                _g.Freshness.ResetFreshness();
                _g.Freshness.Meter.DrainMiss(FruitSize.Large);
                _g.Freshness.Meter.DrainMiss(FruitSize.Large);
                _g.Freshness.Meter.DrainMiss(FruitSize.Medium);
                _g.LaunchToMiss(-3f + cycle, "lime");
                for (int f = 0; f < 30; f++)
                {
                    yield return _g.Frame();
                }
            }

            first.Meter = null;
            last.Meter = null;
            Object.Destroy(probes);

            Assert.That(meter.Measurements, Is.GreaterThan(400));
            Assert.That(meter.Allocations, Is.Zero, "Misses, puddles, the pulse and the music allocate nothing.");
            label.SetActive(true);
        }

        private void SetFreezeOnGameOver(bool value)
        {
            FieldInfo field = typeof(SurvivalRules).GetField("_freezeOnGameOver", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, "SurvivalRules lost its freeze setting.");
            field.SetValue(_g.Rules, value);
        }

        private void OnChanged(FreshnessChanged changed)
        {
            _changes.Add(changed);
        }

        private void OnEmpty(FreshnessEmpty empty)
        {
            _empties.Add(empty);
        }

        private void OnEnded(RunEnded ended)
        {
            _ended.Add(ended);
        }
    }
}
