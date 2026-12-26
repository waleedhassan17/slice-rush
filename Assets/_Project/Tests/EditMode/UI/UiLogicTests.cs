using NUnit.Framework;
using SliceRush.Core;
using SliceRush.Gameplay;
using SliceRush.UI;
using UnityEngine;

namespace SliceRush.Tests.EditMode
{
    public sealed class PanelMapTests
    {
        [TestCase(GameState.Boot, UiPanel.None)]
        [TestCase(GameState.Menu, UiPanel.MainMenu)]
        [TestCase(GameState.Playing, UiPanel.Hud)]
        [TestCase(GameState.Paused, UiPanel.Pause)]
        [TestCase(GameState.GameOver, UiPanel.GameOver)]
        public void EveryStateHasItsOnePanel(GameState state, UiPanel expected)
        {
            Assert.That(PanelMap.ForState(state), Is.EqualTo(expected));
        }

        [Test]
        public void EveryGameStateIsCovered()
        {
            foreach (GameState state in System.Enum.GetValues(typeof(GameState)))
            {
                Assert.That(System.Enum.IsDefined(typeof(UiPanel), PanelMap.ForState(state)), Is.True, state.ToString());
            }
        }

        [TestCase(RunState.Idle, GameState.Menu)]
        [TestCase(RunState.Running, GameState.Playing)]
        [TestCase(RunState.Ending, GameState.Playing)]
        [TestCase(RunState.Paused, GameState.Paused)]
        [TestCase(RunState.Ended, GameState.GameOver)]
        public void ASceneWithNoGameManagerFollowsTheRun(RunState run, GameState expected)
        {
            Assert.That(PanelMap.StateForRun(run), Is.EqualTo(expected));
        }
    }

    public sealed class BackButtonRulesTests
    {
        [TestCase(GameState.Boot, BackAction.None)]
        [TestCase(GameState.Menu, BackAction.QuitApp)]
        [TestCase(GameState.Playing, BackAction.Pause)]
        [TestCase(GameState.Paused, BackAction.Resume)]
        [TestCase(GameState.GameOver, BackAction.ReturnToMenu)]
        public void BackDoesWhatTheStateNeeds(GameState state, BackAction expected)
        {
            Assert.That(BackButtonRules.Decide(state), Is.EqualTo(expected));
        }
    }

    public sealed class CountUpTests
    {
        [Test]
        public void ItCountsFromZeroToTheTargetOverTheDuration()
        {
            var count = new CountUp();
            count.Begin(100, 1f);
            Assert.That(count.Value, Is.Zero);
            Assert.That(count.IsDone, Is.False);

            count.Advance(0.5f);
            Assert.That(count.Value, Is.GreaterThan(50).And.LessThan(100), "Quick at first.");

            count.Advance(0.5f);
            Assert.That(count.Value, Is.EqualTo(100));
            Assert.That(count.IsDone, Is.True);
        }

        [Test]
        public void ItNeverGoesDownOrPastTheTarget()
        {
            var count = new CountUp();
            count.Begin(37, 0.8f);
            int last = 0;
            for (int i = 0; i < 100; i++)
            {
                count.Advance(1f / 60f);
                Assert.That(count.Value, Is.GreaterThanOrEqualTo(last));
                Assert.That(count.Value, Is.LessThanOrEqualTo(37));
                last = count.Value;
            }

            Assert.That(count.Value, Is.EqualTo(37));
        }

        [Test]
        public void ABigStepFinishesIt()
        {
            var count = new CountUp();
            count.Begin(250, 1f);

            Assert.That(count.Advance(10f), Is.True);

            Assert.That(count.Value, Is.EqualTo(250));
            Assert.That(count.IsDone, Is.True);
            Assert.That(count.Advance(1f), Is.False, "Nothing changes once it is done.");
        }

        [Test]
        public void ANoTimeOrZeroTargetIsDoneAtOnce()
        {
            var count = new CountUp();
            count.Begin(80, 0f);
            Assert.That(count.Value, Is.EqualTo(80));
            Assert.That(count.IsDone, Is.True);

            count.Begin(0, 2f);
            Assert.That(count.Value, Is.Zero);
            Assert.That(count.IsDone, Is.True);

            count.Begin(-5, 2f);
            Assert.That(count.Value, Is.Zero);
        }

        [Test]
        public void FinishJumpsToTheTargetAndBeginStartsOver()
        {
            var count = new CountUp();
            count.Begin(60, 2f);
            count.Advance(0.1f);
            count.Finish();
            Assert.That(count.Value, Is.EqualTo(60));

            count.Begin(10, 1f);
            Assert.That(count.Value, Is.Zero);
            Assert.That(count.IsDone, Is.False);
        }

        [Test]
        public void ItIsTheSameAtAnyFrameRate()
        {
            var slow = new CountUp();
            var fast = new CountUp();
            slow.Begin(90, 1f);
            fast.Begin(90, 1f);
            for (int i = 0; i < 15; i++)
            {
                slow.Advance(1f / 30f);
            }

            for (int i = 0; i < 30; i++)
            {
                fast.Advance(1f / 60f);
            }

            Assert.That(slow.Value, Is.EqualTo(fast.Value).Within(1));
        }
    }

    public sealed class SafeAreaMathTests
    {
        [Test]
        public void AFullScreenSafeAreaIsTheWholeScreen()
        {
            SafeAreaMath.ToAnchors(new Rect(0, 0, 1920, 1080), 1920, 1080, out Vector2 min, out Vector2 max);

            Assert.That(min, Is.EqualTo(Vector2.zero));
            Assert.That(max, Is.EqualTo(Vector2.one));
        }

        [Test]
        public void ANotchTakesItsShareOffTheSide()
        {
            SafeAreaMath.ToAnchors(new Rect(96, 0, 1728, 1080), 1920, 1080, out Vector2 min, out Vector2 max);

            Assert.That(min.x, Is.EqualTo(0.05f).Within(1e-5f));
            Assert.That(max.x, Is.EqualTo(0.95f).Within(1e-5f));
            Assert.That(min.y, Is.Zero);
            Assert.That(max.y, Is.EqualTo(1f));
        }

        [Test]
        public void ASafeAreaOutsideTheScreenIsClamped()
        {
            SafeAreaMath.ToAnchors(new Rect(-50, -20, 2100, 1200), 1920, 1080, out Vector2 min, out Vector2 max);

            Assert.That(min, Is.EqualTo(Vector2.zero));
            Assert.That(max, Is.EqualTo(Vector2.one));
        }

        [Test]
        public void NoSizeGivesTheWholeScreen()
        {
            SafeAreaMath.ToAnchors(new Rect(0, 0, 0, 0), 1920, 1080, out Vector2 min, out Vector2 max);
            Assert.That(min, Is.EqualTo(Vector2.zero));
            Assert.That(max, Is.EqualTo(Vector2.one));

            SafeAreaMath.ToAnchors(new Rect(10, 10, 100, 100), 0, 0, out min, out max);
            Assert.That(min, Is.EqualTo(Vector2.zero));
            Assert.That(max, Is.EqualTo(Vector2.one));
        }
    }

    public sealed class FpsCounterTests
    {
        [Test]
        public void SteadySixtyFramesASecondReadsSixty()
        {
            var counter = new FpsCounter();
            for (int i = 0; i < 300; i++)
            {
                counter.Record(1f / 60f);
            }

            Assert.That(counter.Fps, Is.EqualTo(60f).Within(0.5f));
            Assert.That(counter.WorstFrameSeconds, Is.EqualTo(1f / 60f).Within(1e-5f));
            Assert.That(counter.OnePercentLowFps, Is.EqualTo(60f).Within(0.5f));
        }

        [Test]
        public void OnlyTheLastSecondCounts()
        {
            var counter = new FpsCounter(1f);
            for (int i = 0; i < 120; i++)
            {
                counter.Record(1f / 30f);
            }

            for (int i = 0; i < 120; i++)
            {
                counter.Record(1f / 120f);
            }

            Assert.That(counter.Fps, Is.EqualTo(120f).Within(2f));
            Assert.That(counter.FrameCount, Is.LessThanOrEqualTo(125));
        }

        [Test]
        public void OneBadFrameShowsInTheWorstFrameAndTheOnePercentLow()
        {
            var counter = new FpsCounter(2f);
            for (int i = 0; i < 119; i++)
            {
                counter.Record(1f / 60f);
            }

            counter.Record(0.1f);

            Assert.That(counter.WorstFrameSeconds, Is.EqualTo(0.1f).Within(1e-5f));
            Assert.That(counter.Fps, Is.GreaterThan(50f).And.LessThan(60f));
            Assert.That(counter.OnePercentLowFps, Is.EqualTo(2f / (0.1f + (1f / 60f))).Within(0.1f), "The slowest hundredth of about 115 frames is 2 frames: one at 100 ms and one at 16.7 ms.");
        }

        [Test]
        public void NoFramesReadsZeroAndBadFramesAreIgnored()
        {
            var counter = new FpsCounter();
            Assert.That(counter.Fps, Is.Zero);
            Assert.That(counter.WorstFrameSeconds, Is.Zero);
            Assert.That(counter.OnePercentLowFps, Is.Zero);

            counter.Record(0f);
            counter.Record(-1f);
            counter.Record(float.NaN);
            counter.Record(float.PositiveInfinity);

            Assert.That(counter.FrameCount, Is.Zero);
        }

        [Test]
        public void ItKeepsWorkingWhenTheBufferWraps()
        {
            var counter = new FpsCounter(100f);
            for (int i = 0; i < 2000; i++)
            {
                counter.Record(1f / 240f);
            }

            Assert.That(counter.FrameCount, Is.LessThanOrEqualTo(512));
            Assert.That(counter.Fps, Is.EqualTo(240f).Within(1f));
        }

        [Test]
        public void ClearForgetsEverything()
        {
            var counter = new FpsCounter();
            counter.Record(0.02f);
            counter.Clear();

            Assert.That(counter.FrameCount, Is.Zero);
            Assert.That(counter.Fps, Is.Zero);
        }
    }

    public sealed class ThreeFingerTapDetectorTests
    {
        private static void ThreeDown(ThreeFingerTapDetector d, double t0 = 1d)
        {
            d.TouchDown(1, new Vector2(100, 100), t0);
            d.TouchDown(2, new Vector2(200, 100), t0 + 0.02);
            d.TouchDown(3, new Vector2(300, 100), t0 + 0.04);
        }

        [Test]
        public void ThreeFingersDownAndUpQuicklyIsATap()
        {
            var d = new ThreeFingerTapDetector();
            ThreeDown(d);

            Assert.That(d.TouchUp(1, 1.10), Is.False);
            Assert.That(d.TouchUp(2, 1.12), Is.False);
            Assert.That(d.TouchUp(3, 1.15), Is.True);
        }

        [Test]
        public void TwoFingersIsNotATap()
        {
            var d = new ThreeFingerTapDetector();
            d.TouchDown(1, Vector2.zero, 1d);
            d.TouchDown(2, Vector2.one, 1.02);

            Assert.That(d.TouchUp(1, 1.1), Is.False);
            Assert.That(d.TouchUp(2, 1.12), Is.False);
        }

        [Test]
        public void AFourthFingerCancelsIt()
        {
            var d = new ThreeFingerTapDetector();
            ThreeDown(d);
            d.TouchDown(4, new Vector2(400, 100), 1.06);

            Assert.That(d.TouchUp(1, 1.1), Is.False);
            Assert.That(d.TouchUp(2, 1.1), Is.False);
            Assert.That(d.TouchUp(3, 1.1), Is.False);
            Assert.That(d.TouchUp(4, 1.1), Is.False);
        }

        [Test]
        public void AHoldIsNotATap()
        {
            var d = new ThreeFingerTapDetector();
            ThreeDown(d);

            d.TouchUp(1, 1.5);
            d.TouchUp(2, 1.5);

            Assert.That(d.TouchUp(3, 1.5), Is.False);
        }

        [Test]
        public void ASwipeIsNotATap()
        {
            var d = new ThreeFingerTapDetector();
            ThreeDown(d);
            d.TouchMove(2, new Vector2(400, 100));

            d.TouchUp(1, 1.1);
            d.TouchUp(2, 1.1);

            Assert.That(d.TouchUp(3, 1.1), Is.False);
        }

        [Test]
        public void ASmallWobbleIsStillATap()
        {
            var d = new ThreeFingerTapDetector();
            ThreeDown(d);
            d.TouchMove(1, new Vector2(110, 105));

            d.TouchUp(1, 1.1);
            d.TouchUp(2, 1.1);

            Assert.That(d.TouchUp(3, 1.1), Is.True);
        }

        [Test]
        public void FingersThatLandFarApartInTimeAreNotATap()
        {
            var d = new ThreeFingerTapDetector();
            d.TouchDown(1, Vector2.zero, 1d);
            d.TouchDown(2, Vector2.one, 1.1);
            d.TouchDown(3, Vector2.one * 2f, 1.5);

            d.TouchUp(1, 1.55);
            d.TouchUp(2, 1.55);

            Assert.That(d.TouchUp(3, 1.55), Is.False);
        }

        [Test]
        public void ATapCanBeFollowedByAnother()
        {
            var d = new ThreeFingerTapDetector();
            ThreeDown(d, 1d);
            d.TouchUp(1, 1.1);
            d.TouchUp(2, 1.1);
            Assert.That(d.TouchUp(3, 1.1), Is.True);

            ThreeDown(d, 5d);
            d.TouchUp(1, 5.1);
            d.TouchUp(2, 5.1);
            Assert.That(d.TouchUp(3, 5.1), Is.True);
        }

        [Test]
        public void AFailedTapDoesNotSpoilTheNextOne()
        {
            var d = new ThreeFingerTapDetector();
            d.TouchDown(1, Vector2.zero, 1d);
            d.TouchUp(1, 1.1);

            ThreeDown(d, 3d);
            d.TouchUp(1, 3.1);
            d.TouchUp(2, 3.1);

            Assert.That(d.TouchUp(3, 3.1), Is.True);
        }

        [Test]
        public void ResetForgetsTheFingers()
        {
            var d = new ThreeFingerTapDetector();
            ThreeDown(d);
            d.Reset();

            Assert.That(d.TouchUp(1, 1.1), Is.False);
        }
    }
}

namespace SliceRush.Tests.EditMode
{
    /// <summary>The digits written into a text without making a string.</summary>
    public sealed class DigitBufferTests
    {
        [TestCase(0, "0")]
        [TestCase(7, "7")]
        [TestCase(10, "10")]
        [TestCase(99, "99")]
        [TestCase(100, "100")]
        [TestCase(1234567, "1234567")]
        [TestCase(int.MaxValue, "2147483647")]
        [TestCase(-5, "0")]
        public void NumbersAreWrittenInDecimal(int value, string expected)
        {
            var buffer = new char[SliceRush.UI.DigitBuffer.Capacity];
            int length = SliceRush.UI.DigitBuffer.Write(value, buffer);
            Assert.That(new string(buffer, 0, length), Is.EqualTo(expected));
        }

        [Test]
        public void ABufferThatIsTooSmallIsRefused()
        {
            Assert.Throws<System.ArgumentException>(() => SliceRush.UI.DigitBuffer.Write(1, new char[3]));
            Assert.Throws<System.ArgumentNullException>(() => SliceRush.UI.DigitBuffer.Write(1, null));
        }
    }

    /// <summary>How the wilting leaf leans.</summary>
    public sealed class LeafDroopTests
    {
        [Test]
        public void AFullLeafStandsUpAndAnEmptyOneLeansTheMost()
        {
            Assert.That(SliceRush.UI.LeafMeter.DroopFor(1f, 35f), Is.Zero);
            Assert.That(SliceRush.UI.LeafMeter.DroopFor(0f, 35f), Is.EqualTo(35f));
            Assert.That(SliceRush.UI.LeafMeter.DroopFor(0.5f, 35f), Is.EqualTo(17.5f).Within(1e-4f));
        }

        [Test]
        public void TheLeanGrowsAsFreshnessDrains()
        {
            float previous = -1f;
            for (float fraction = 1f; fraction >= 0f; fraction -= 0.1f)
            {
                float droop = SliceRush.UI.LeafMeter.DroopFor(fraction, 35f);
                Assert.That(droop, Is.GreaterThan(previous - 1e-4f));
                previous = droop;
            }
        }

        [Test]
        public void ValuesOutsideTheRangeAreClamped()
        {
            Assert.That(SliceRush.UI.LeafMeter.DroopFor(2f, 35f), Is.Zero);
            Assert.That(SliceRush.UI.LeafMeter.DroopFor(-1f, 35f), Is.EqualTo(35f));
        }
    }
}
