using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SliceRush.Core;
using SliceRush.Gameplay;
using UnityEngine;
using UnityEngine.TestTools;

namespace SliceRush.Tests.PlayMode
{
    /// <summary>
    /// Scoring depth in the real Game scene, with real swipes: Slice Chains, Clean Cuts, PERFECT EDGE, the streak's
    /// multiplier, the popups and the glint that show them, and that a bomb closes a chain.
    /// </summary>
    public sealed class ScoringTests
    {
        // Five apples a little more than a diameter apart, and the swipe that goes through them from one side to the other.
        private const float Spacing = 1.6f;
        private const float Reach = 4.5f;
        private const float SwipeSeconds = 0.3f;

        // The most allocations a popup may cost, TextMeshPro's included. About twice what was measured on the day it was written (6.1).
        private const float PopupAllocationBudget = 12f;

        // How far above the apples' centres the swipe goes when it must not be a Clean Cut: well inside an apple (0.5), well past 15%.
        private const float OffCentre = 0.3f;

        private GameSceneDriver _g;
        private readonly List<ChainCompleted> _chains = new List<ChainCompleted>();
        private readonly List<ChainExtended> _extended = new List<ChainExtended>();
        private readonly List<SliceScored> _scored = new List<SliceScored>();
        private readonly List<StreakChanged> _streaks = new List<StreakChanged>();
        private readonly List<int> _chainFrames = new List<int>();
        private readonly List<int> _bombFrames = new List<int>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _g = new GameSceneDriver();
            yield return _g.Load();
            _chains.Clear();
            _extended.Clear();
            _scored.Clear();
            _streaks.Clear();
            _chainFrames.Clear();
            _bombFrames.Clear();
            EventBus.Subscribe<ChainCompleted>(OnChain);
            EventBus.Subscribe<ChainExtended>(OnExtended);
            EventBus.Subscribe<SliceScored>(OnScored);
            EventBus.Subscribe<StreakChanged>(OnStreak);
            EventBus.Subscribe<BombHit>(OnBomb);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<ChainCompleted>(OnChain);
            EventBus.Unsubscribe<ChainExtended>(OnExtended);
            EventBus.Unsubscribe<SliceScored>(OnScored);
            EventBus.Unsubscribe<StreakChanged>(OnStreak);
            EventBus.Unsubscribe<BombHit>(OnBomb);
            _g.Dispose();
        }

        private void OnChain(ChainCompleted chain)
        {
            _chains.Add(chain);
            _chainFrames.Add(Time.frameCount);
        }

        private void OnExtended(ChainExtended extended)
        {
            _extended.Add(extended);
        }

        private void OnScored(SliceScored scored)
        {
            _scored.Add(scored);
        }

        private void OnStreak(StreakChanged changed)
        {
            _streaks.Add(changed);
        }

        private void OnBomb(BombHit hit)
        {
            _bombFrames.Add(Time.frameCount);
        }

        private void LineUp(int count, float y)
        {
            float first = -Spacing * (count - 1) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                _g.LaunchStationary(new Vector2(first + (i * Spacing), y));
            }
        }

        private IEnumerator SwipeAcross(float y)
        {
            _g.Swipe(new Vector2(-Reach, y), new Vector2(Reach, y), SwipeSeconds);
            yield return _g.PlayScript();
        }

        // ---- Slice Chain ----

        [UnityTest]
        public IEnumerator ASwipeThroughFiveApplesIsOneChainOfFiveWorthThirteen()
        {
            _g.StartQuietRun();
            LineUp(5, 1f);
            yield return SwipeAcross(1f + OffCentre);
            yield return _g.Seconds(0.5f);

            Assert.That(_g.Run.FruitsSliced, Is.EqualTo(5));
            Assert.That(_chains, Has.Count.EqualTo(1), "A chain is reported once.");
            Assert.That(_chains[0].Count, Is.EqualTo(5));
            Assert.That(_chains[0].Bonus, Is.EqualTo(8), "3 + 2 + 3 as it grew: the table says 5 fruit is +8.");
            Assert.That(_chains[0].Centroid.x, Is.EqualTo(0f).Within(0.3f));
            Assert.That(_chains[0].Centroid.y, Is.EqualTo(1f + OffCentre).Within(0.3f));

            Assert.That(_g.Score.Total, Is.EqualTo(13), "5 base points and a chain of 5: +8. No Clean Cut, no multiplier.");
            ScoreBreakdown parts = _g.Score.Breakdown;
            Assert.That((parts.Fruit, parts.Chains, parts.CleanCuts, parts.MultiplierBonus), Is.EqualTo((5, 8, 0, 0)));
            Assert.That(parts.Sum, Is.EqualTo(_g.Score.Total), "The parts add up to the score.");

            Assert.That(_extended.ConvertAll(e => e.Length), Is.EqualTo(new[] { 3, 4, 5 }), "The audio and haptic hooks fire from the third cut.");
            Assert.That(_scored.ConvertAll(s => s.ChainLength), Is.EqualTo(new[] { 1, 2, 3, 4, 5 }));
        }

        [UnityTest]
        public IEnumerator ASwipeThroughTheCentresPaysCleanCutsAndOnePerfectEdgeToo()
        {
            _g.StartQuietRun();
            LineUp(5, 1f);
            yield return SwipeAcross(1f);
            yield return _g.Seconds(0.5f);

            Assert.That(_chains, Has.Count.EqualTo(1));
            Assert.That(_chains[0].Count, Is.EqualTo(5));
            Assert.That(_scored.ConvertAll(s => s.IsCleanCut), Is.EqualTo(new[] { true, true, true, true, true }));
            Assert.That(
                _scored.ConvertAll(s => s.IsPerfectEdge), Is.EqualTo(new[] { false, false, true, false, false }),
                "PERFECT EDGE on exactly the third clean cut in a row.");

            // 5 base, 5 clean cuts x 3, one PERFECT EDGE 15, and the chain of 5 for 8.
            Assert.That(_g.Score.Total, Is.EqualTo(43));
            ScoreBreakdown parts = _g.Score.Breakdown;
            Assert.That((parts.Fruit, parts.Chains, parts.CleanCuts, parts.MultiplierBonus), Is.EqualTo((5, 8, 30, 0)));
        }

        [UnityTest]
        public IEnumerator TwoSwipesAreTwoChainsEvenWhenTheyFollowEachOtherClosely()
        {
            _g.StartQuietRun();
            LineUp(3, 1f);
            yield return SwipeAcross(1f + OffCentre);
            LineUp(3, 1f);
            yield return SwipeAcross(1f + OffCentre);
            yield return _g.Seconds(0.5f);

            Assert.That(_chains.ConvertAll(c => c.Count), Is.EqualTo(new[] { 3, 3 }), "Separate swipes never merge.");
            Assert.That(_chains[0].SwipeId, Is.Not.EqualTo(_chains[1].SwipeId));
            Assert.That(_g.Score.Total, Is.EqualTo(12), "Two chains of three: 6 base and 2 x 3.");
        }

        [UnityTest]
        public IEnumerator TwoApplesAreNotAChain()
        {
            _g.StartQuietRun();
            LineUp(2, 1f);
            yield return SwipeAcross(1f + OffCentre);
            yield return _g.Seconds(0.5f);

            Assert.That(_chains, Is.Empty, "Three or more make a chain.");
            Assert.That(_extended, Is.Empty);
            Assert.That(_g.Score.Total, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator APauseLongerThanTheWindowInTheMiddleOfASwipeSplitsTheChain()
        {
            _g.StartQuietRun();
            LineUp(4, 1f);

            // One touch: fast through the first two, a pause of 0.4 s with the finger down, fast through the other two.
            // The gap between the second cut and the third is over the 0.25 s window, so it is 2 and 2, not 4.
            float y = 1f + OffCentre;
            _g.SwipePath(
                new Vector2(-Reach, y),
                (new Vector2(0f, y), 0.1),
                (new Vector2(0f, y), 0.4),
                (new Vector2(Reach, y), 0.1));
            yield return _g.PlayScript();
            yield return _g.Seconds(0.5f);

            Assert.That(_g.Run.FruitsSliced, Is.EqualTo(4));
            Assert.That(_chains, Is.Empty, "Two and two: no run of three ever forms.");
            Assert.That(_extended, Is.Empty);
            Assert.That(_g.Score.Total, Is.EqualTo(4));
        }

        [UnityTest]
        public IEnumerator ABombClosesTheChainTheMomentItIsCut()
        {
            _g.StartQuietRun();
            _g.LaunchStationary(new Vector2(-3.2f, 1f));
            _g.LaunchStationary(new Vector2(-1.6f, 1f));
            _g.LaunchStationary(new Vector2(0f, 1f));
            _g.LaunchBomb(new Vector2(1.6f, 1f));
            yield return SwipeAcross(1f + OffCentre);
            yield return _g.Seconds(0.5f);

            Assert.That(_g.Run.BombsHit, Is.EqualTo(1));
            Assert.That(_chains, Has.Count.EqualTo(1), "The chain of three was closed, not thrown away.");
            Assert.That(_chains[0].Count, Is.EqualTo(3));
            Assert.That(_chainFrames[0], Is.EqualTo(_bombFrames[0]), "It closed in the frame of the bomb, not when the swipe ended.");
            Assert.That(_g.Score.Total, Is.EqualTo(6), "3 base and the chain's +3; the bomb adds nothing.");
        }

        // ---- Clean Cut ----

        [UnityTest]
        public IEnumerator ACutThroughTheCentreIsCleanAndACutNearTheEdgeIsNot()
        {
            _g.StartQuietRun();
            _g.LaunchStationary(new Vector2(-2f, 1f));
            _g.LaunchStationary(new Vector2(2f, 1f));

            // Through the middle of the first. Then 0.3 above the middle of the second: 60% of the radius, far from clean.
            _g.Swipe(new Vector2(-3.2f, 1f), new Vector2(-0.8f, 1f), 0.15);
            _g.Swipe(new Vector2(0.8f, 1f + OffCentre), new Vector2(3.2f, 1f + OffCentre), 0.15);
            yield return _g.PlayScript();

            Assert.That(_scored, Has.Count.EqualTo(2));
            Assert.That(_scored[0].IsCleanCut, Is.True);
            Assert.That(_scored[0].Points, Is.EqualTo(4), "1 base and 3 for the Clean Cut.");
            Assert.That(_scored[1].IsCleanCut, Is.False);
            Assert.That(_scored[1].Points, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ACutJustInsideFifteenPercentOfTheRadiusIsCleanAndJustOutsideIsNot()
        {
            _g.StartQuietRun();
            _g.LaunchStationary(new Vector2(-2f, 1f));
            _g.LaunchStationary(new Vector2(2f, 1f));

            // The apple's radius is 0.5: 15% is 0.075. 0.06 is inside and 0.1 is outside.
            _g.Swipe(new Vector2(-3.2f, 1f + 0.06f), new Vector2(-0.8f, 1f + 0.06f), 0.15);
            _g.Swipe(new Vector2(0.8f, 1f + 0.1f), new Vector2(3.2f, 1f + 0.1f), 0.15);
            yield return _g.PlayScript();

            Assert.That(_scored, Has.Count.EqualTo(2));
            Assert.That(_scored[0].IsCleanCut, Is.True, "0.06 from the centre is 12% of the radius.");
            Assert.That(_scored[1].IsCleanCut, Is.False, "0.1 from the centre is 20% of the radius.");
        }

        [UnityTest]
        public IEnumerator ACleanCutGetsAGlintThatFadesAndGoesBackToItsPool()
        {
            _g.ShowEffects();
            _g.StartQuietRun();
            _g.LaunchStationary(new Vector2(0f, 1f));
            _g.Swipe(new Vector2(-1.2f, 1f), new Vector2(1.2f, 1f), 0.15);
            yield return _g.PlayScript();

            Assert.That(_g.Shine.ShownCount, Is.EqualTo(1), "A glint for the Clean Cut.");
            Assert.That(_g.Shine.Pool.Active, Has.Count.EqualTo(1));
            CleanCutShine shine = _g.Shine.Pool.Active[0];
            Assert.That(shine.Alpha, Is.GreaterThan(0f));
            Assert.That(Vector2.Distance(shine.Position, new Vector2(0f, 1f)), Is.LessThan(1.5f), "It is where the cut was.");

            yield return _g.Seconds(0.8f);
            Assert.That(_g.Shine.Pool.Active, Is.Empty, "It faded and went back.");
            Assert.That(_g.Shine.Pool.FreeCount, Is.EqualTo(_g.Shine.Pool.TotalCount));
        }

        [UnityTest]
        public IEnumerator AnOffCentreCutHasNoGlint()
        {
            _g.ShowEffects();
            _g.StartQuietRun();
            _g.LaunchStationary(new Vector2(0f, 1f));
            _g.Swipe(new Vector2(-1.2f, 1f + OffCentre), new Vector2(1.2f, 1f + OffCentre), 0.15);
            yield return _g.PlayScript();

            Assert.That(_g.Run.FruitsSliced, Is.EqualTo(1));
            Assert.That(_g.Shine.ShownCount, Is.Zero);
        }

        // ---- Popups ----

        [UnityTest]
        public IEnumerator TheChainOfFiveCleanCutsShowsItsPopupsAndNoTwoOfThemOverlapAtAnyMoment()
        {
            _g.ShowEffects();
            _g.StartQuietRun();
            LineUp(5, 1f);
            _g.Swipe(new Vector2(-Reach, 1f), new Vector2(Reach, 1f), SwipeSeconds);

            int worstOverlaps = 0;
            string worst = string.Empty;
            float widestRatio = 0f;
            var seen = new HashSet<string>();
            var reported = new HashSet<(Popup, Popup)>();
            for (int frame = 0; frame < 200; frame++)
            {
                yield return _g.Frame();
                IReadOnlyList<Popup> active = _g.Popups.Active;
                for (int i = 0; i < active.Count; i++)
                {
                    seen.Add(active[i].Text);
                    Bounds a = active[i].TextRenderer.bounds;
                    if (a.size.x > 0f && active[i].CurrentScale > 0.99f && active[i].CurrentScale < 1.01f)
                    {
                        widestRatio = Mathf.Max(widestRatio, a.size.x / active[i].EstimatedSize.x);
                    }

                    for (int j = i + 1; j < active.Count; j++)
                    {
                        Bounds b = active[j].TextRenderer.bounds;
                        if (a.size.x > 0f && b.size.x > 0f && OverlapArea(a, b) > 1e-4f)
                        {
                            worstOverlaps++;
                            worst = $"frame {frame}: '{active[i].Text}' and '{active[j].Text}'";
                            if (reported.Add((active[i], active[j])) && reported.Count <= 8)
                            {
                                Debug.Log(
                                    $"[Popups] overlap at frame {frame}: '{active[i].Text}' age {active[i].Age:0.00} scale {active[i].CurrentScale:0.00} "
                                    + $"centre {a.center} size {a.size} start {active[i].StartPosition} rise {active[i].CurrentRise:0.00} estimate {active[i].EstimatedSize} / "
                                    + $"'{active[j].Text}' age {active[j].Age:0.00} scale {active[j].CurrentScale:0.00} centre {b.center} size {b.size} "
                                    + $"start {active[j].StartPosition} rise {active[j].CurrentRise:0.00} estimate {active[j].EstimatedSize}");
                            }
                        }
                    }
                }
            }

            Debug.Log($"[Popups] real width / estimated width at rest, worst {widestRatio:0.00}; overlaps seen {worstOverlaps}");
            Assert.That(seen, Does.Contain("CLEAN CUT"));
            Assert.That(seen, Does.Contain("PERFECT EDGE"));
            Assert.That(seen, Does.Contain("SLICE CHAIN x5 +8"));
            Assert.That(seen, Does.Contain("+4"), "The points of a Clean Cut: 1 and 3.");
            Assert.That(worstOverlaps, Is.Zero, $"Popups overlapped, for example {worst}.");
            Assert.That(widestRatio, Is.LessThanOrEqualTo(1f), "The layout's size estimate is at least as wide as the real text.");
        }

        [UnityTest]
        public IEnumerator PopupsGoBackToTheirPoolAndTheirCountNeverGrows()
        {
            _g.ShowEffects();
            _g.StartQuietRun();
            int total = _g.Popups.Pool.TotalCount;

            for (int round = 0; round < 3; round++)
            {
                LineUp(5, 1f);
                yield return SwipeAcross(1f);
                yield return _g.Seconds(0.2f);
                Debug.Log($"[Popups] round {round}: shown {_g.Popups.ShownCount}, up {_g.Popups.Active.Count} of {_g.Popups.Pool.Max}");
                Assert.That(_g.Popups.Active.Count, Is.LessThanOrEqualTo(_g.Popups.Pool.Max));
                yield return _g.Seconds(1.6f);
                Assert.That(_g.Popups.Active, Is.Empty, $"Round {round}: popups are still up after their lifetime.");
            }

            Assert.That(_g.Popups.ShownCount, Is.GreaterThanOrEqualTo(30), "Each round shows points, glints' words, a PERFECT EDGE and the chain.");
            Assert.That(_g.Popups.Pool.TotalCount, Is.EqualTo(total), "The pool did not grow.");
            Assert.That(_g.Popups.Pool.FreeCount, Is.EqualTo(total));
        }

        // Five apples through their centres, or a swipe that cuts nothing; then the play area is given time to clear itself.
        private IEnumerator ChainRound(bool cut)
        {
            LineUp(5, 1f);
            yield return SwipeAcross(cut ? 1f : -2f);
            _g.Spawner.ClearAll();
            yield return _g.Seconds(1.6f);
        }

        [UnityTest]
        public IEnumerator PopupsAreTheOnlyPartOfScoringThatMakesGarbageAndItIsRecorded()
        {
            // TextMeshPro makes a little garbage whenever a text is set (the known Day 7 issue), and every popup sets one. The
            // scoring itself, the glints and the layout are zero-allocation (the Day 7 test checks that with the popups off); this
            // measures what the words cost, so the number is written down and a jump in it is noticed.
            _g.ShowEffects();
            _g.StartQuietRun();
            for (int i = 0; i < 3; i++)
            {
                yield return ChainRound(true);
            }

            var baseline = new AllocationMeter();
            var cutting = new AllocationMeter();
            var probes = new GameObject("Probes");
            AllocationProbeStart first = probes.AddComponent<AllocationProbeStart>();
            AllocationProbeEnd last = probes.AddComponent<AllocationProbeEnd>();
            int shownBefore = _g.Popups.ShownCount;
            int glintsBefore = _g.Shine.ShownCount;
            int growBefore = _g.Popups.Pool.GrowCount + _g.Shine.Pool.GrowCount;

            foreach (bool cut in new[] { false, true })
            {
                AllocationMeter meter = cut ? cutting : baseline;
                first.Meter = meter;
                last.Meter = meter;
                for (int round = 0; round < 3; round++)
                {
                    yield return ChainRound(cut);
                }
            }

            first.Meter = null;
            last.Meter = null;
            Object.Destroy(probes);

            int popups = _g.Popups.ShownCount - shownBefore;
            long extra = cutting.Allocations - baseline.Allocations;
            Debug.Log(
                $"[Popups] garbage: {popups} popups and {_g.Shine.ShownCount - glintsBefore} glints cost {extra} allocations over the test's own: "
                + $"{extra / (float)System.Math.Max(1, popups):0.0} for each popup.");
            Assert.That(popups, Is.GreaterThanOrEqualTo(36), "Three rounds of twelve.");
            Assert.That(_g.Popups.Pool.GrowCount + _g.Shine.Pool.GrowCount, Is.EqualTo(growBefore), "No pool made another object.");
            Assert.That(extra / (float)popups, Is.LessThan(PopupAllocationBudget), "A popup costs more garbage than it did.");
        }

        [UnityTest]
        public IEnumerator PopupsOnlyAppearWhileARunIsGoing()
        {
            _g.ShowEffects();
            _g.LaunchStationary(new Vector2(0f, 1f));
            _g.Swipe(new Vector2(-1.2f, 1f), new Vector2(1.2f, 1f), 0.15);
            yield return _g.PlayScript();

            Assert.That(_g.Popups.ShownCount, Is.Zero, "Nothing is scored outside a run, so nothing is shown.");
        }

        [UnityTest]
        public IEnumerator TheStreakPopupAppearsWhenAStepIsReached()
        {
            _g.ShowEffects();
            _g.StartQuietRun();
            _g.Score.Streak.Advance(15f);
            yield return _g.Frame();

            Assert.That(_streaks, Has.Count.EqualTo(1));
            Assert.That(_streaks[0].IsUp, Is.True);
            Assert.That(_streaks[0].Multiplier, Is.EqualTo(1.5f));
            yield return _g.Frame();
            Assert.That(_g.Popups.Active, Has.Count.EqualTo(1));
            Assert.That(_g.Popups.Active[0].Text, Is.EqualTo("STREAK x1.5"));
        }

        // ---- The No-Drop Streak ----

        [UnityTest]
        public IEnumerator TheStreakStepsUpByItselfAfterFifteenSecondsWithoutAMiss()
        {
            _g.StartQuietRun();
            Assert.That(_g.Score.Streak.Step, Is.Zero);
            Assert.That(_g.Score.Streak.Enabled, Is.True, "Survival has a streak.");

            yield return _g.Seconds(7.5f);
            Assert.That(_g.Score.Streak.Progress, Is.EqualTo(0.5f).Within(0.03f), "Halfway to the next step.");
            Assert.That(_g.Score.Streak.Step, Is.Zero);

            yield return _g.Seconds(7.6f);
            Assert.That(_g.Score.Streak.Step, Is.EqualTo(1));
            Assert.That(_g.Score.Streak.Value, Is.EqualTo(1.5f));
            Assert.That(_streaks, Has.Count.EqualTo(1));
            Assert.That(_streaks[0].Reason, Is.EqualTo(StreakChangeReason.TimeUp));
        }

        [UnityTest]
        public IEnumerator TheMultiplierScalesWhatTheNextCutIsWorth()
        {
            _g.StartQuietRun();
            _g.Score.Streak.Advance(30f);
            Assert.That(_g.Score.Streak.Value, Is.EqualTo(2f));

            _g.LaunchStationary(new Vector2(0f, 1f));
            _g.Swipe(new Vector2(-1.2f, 1f + OffCentre), new Vector2(1.2f, 1f + OffCentre), 0.15);
            yield return _g.PlayScript();

            Assert.That(_g.Score.Total, Is.EqualTo(2), "One apple at x2.");
            Assert.That(_g.Score.Breakdown.Fruit, Is.EqualTo(1));
            Assert.That(_g.Score.Breakdown.MultiplierBonus, Is.EqualTo(1), "The extra point is the multiplier's.");
            Assert.That(_scored[0].Multiplier, Is.EqualTo(2f));
        }

        [UnityTest]
        public IEnumerator AMissDropsOneStepAndABombDropsAnother()
        {
            _g.StartQuietRun();
            _g.Score.Streak.Advance(45f);
            Assert.That(_g.Score.Streak.Step, Is.EqualTo(3), "The top step, x2.5.");
            Assert.That(_g.Score.Streak.IsMaxed, Is.True);
            _streaks.Clear();

            Fruit fruit = _g.LaunchToMiss(0f, "lime");
            while (fruit.State == FruitState.Flying)
            {
                yield return _g.Frame();
            }

            Assert.That(_g.Score.Streak.Step, Is.EqualTo(2), "A miss drops one step, not to x1.");
            Assert.That(_g.Score.Streak.Value, Is.EqualTo(2f));
            Assert.That(_streaks[0].Reason, Is.EqualTo(StreakChangeReason.Miss));

            _g.LaunchBomb(new Vector2(0f, 1f));
            _g.Swipe(new Vector2(-1.5f, 1f), new Vector2(1.5f, 1f), 0.1);
            yield return _g.PlayScript();

            Assert.That(_g.Score.Streak.Step, Is.EqualTo(1), "A bomb drops one more.");
            Assert.That(_streaks[1].Reason, Is.EqualTo(StreakChangeReason.Bomb));
            Assert.That(_g.Score.Streak.Progress, Is.Zero.Within(0.05f), "The 15 seconds start again.");
        }

        [UnityTest]
        public IEnumerator ANewRunStartsAtTheFirstStep()
        {
            _g.StartQuietRun();
            _g.Score.Streak.Advance(30f);
            Assert.That(_g.Score.Streak.Step, Is.EqualTo(2));

            _g.StartQuietRun();
            yield return _g.Frame();
            Assert.That(_g.Score.Streak.Step, Is.Zero);
            Assert.That(_g.Score.Total, Is.Zero);
            Assert.That(_g.Score.Breakdown.Sum, Is.Zero);
            Assert.That(_g.Score.Chains.Length, Is.Zero);
            Assert.That(_g.Score.CleanCuts.Run, Is.Zero);
        }

        private static float OverlapArea(Bounds a, Bounds b)
        {
            float width = Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x);
            float height = Mathf.Min(a.max.y, b.max.y) - Mathf.Max(a.min.y, b.min.y);
            return width > 0f && height > 0f ? width * height : 0f;
        }
    }
}
