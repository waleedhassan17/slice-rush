using System.Collections.Generic;
using NUnit.Framework;
using SliceRush.Core;
using SliceRush.Gameplay;

namespace SliceRush.Tests.EditMode
{
    public sealed class StreakMultiplierTests
    {
        private static readonly float[] Steps = { 1f, 1.5f, 2f, 2.5f };

        private StreakMultiplier _streak;
        private List<(int Old, int New, StreakChangeReason Reason)> _changes;

        [SetUp]
        public void SetUp()
        {
            _streak = new StreakMultiplier(15f, Steps, true);
            _changes = new List<(int, int, StreakChangeReason)>();
            _streak.Changed += (o, n, r) => _changes.Add((o, n, r));
        }

        [Test]
        public void ItStartsAtTheFirstStep()
        {
            Assert.That(_streak.Step, Is.EqualTo(0));
            Assert.That(_streak.Value, Is.EqualTo(1f));
            Assert.That(_streak.NextValue, Is.EqualTo(1.5f));
            Assert.That(_streak.Progress, Is.EqualTo(0f));
            Assert.That(_streak.IsMaxed, Is.False);
        }

        [Test]
        public void ItStepsUpEveryFifteenSecondsToTheCap()
        {
            _streak.Advance(14.75f);
            Assert.That(_streak.Value, Is.EqualTo(1f));

            _streak.Advance(0.25f);
            Assert.That(_streak.Value, Is.EqualTo(1.5f));

            _streak.Advance(15f);
            Assert.That(_streak.Value, Is.EqualTo(2f));

            _streak.Advance(15f);
            Assert.That(_streak.Value, Is.EqualTo(2.5f));
            Assert.That(_streak.IsMaxed, Is.True);

            _streak.Advance(1000f);
            Assert.That(_streak.Value, Is.EqualTo(2.5f), "The last step is the cap.");
            Assert.That(_streak.Progress, Is.EqualTo(1f));
        }

        [Test]
        public void FrameSizedStepsAddUpToAStep()
        {
            for (int i = 0; i < 59; i++)
            {
                _streak.Advance(0.25f);
            }

            Assert.That(_streak.Step, Is.EqualTo(0), "14.75 s is not enough.");

            _streak.Advance(0.25f);

            Assert.That(_streak.Step, Is.EqualTo(1));
        }

        [Test]
        public void OneLongAdvanceCanClimbSeveralSteps()
        {
            _streak.Advance(40f);

            Assert.That(_streak.Step, Is.EqualTo(2));
            Assert.That(_changes, Has.Count.EqualTo(2));
            Assert.That(_changes[0], Is.EqualTo((0, 1, StreakChangeReason.TimeUp)));
            Assert.That(_changes[1], Is.EqualTo((1, 2, StreakChangeReason.TimeUp)));
        }

        [Test]
        public void ProgressRisesTowardsTheNextStep()
        {
            _streak.Advance(7.5f);

            Assert.That(_streak.Progress, Is.EqualTo(0.5f).Within(1e-5f));
        }

        [Test]
        public void AMissDropsOneStepNotToTheBottom()
        {
            _streak.Advance(45f);
            Assert.That(_streak.Value, Is.EqualTo(2.5f));

            _streak.Penalise(StreakChangeReason.Miss);

            Assert.That(_streak.Value, Is.EqualTo(2f));
            Assert.That(_changes[^1], Is.EqualTo((3, 2, StreakChangeReason.Miss)));
        }

        [Test]
        public void ABombDropsOneStepToo()
        {
            _streak.Advance(30f);

            _streak.Penalise(StreakChangeReason.Bomb);

            Assert.That(_streak.Value, Is.EqualTo(1.5f));
            Assert.That(_changes[^1], Is.EqualTo((2, 1, StreakChangeReason.Bomb)));
        }

        [Test]
        public void AMissRestartsTheCountOfFifteenSeconds()
        {
            _streak.Advance(30f);
            _streak.Advance(14f);
            _streak.Penalise(StreakChangeReason.Miss);

            _streak.Advance(14.5f);
            Assert.That(_streak.Value, Is.EqualTo(1.5f), "The 14 s before the miss no longer count.");

            _streak.Advance(0.5f);
            Assert.That(_streak.Value, Is.EqualTo(2f));
        }

        [Test]
        public void AMissAtTheFirstStepOnlyRestartsTheCount()
        {
            _streak.Advance(14f);
            _streak.Penalise(StreakChangeReason.Miss);
            _streak.Advance(14f);

            Assert.That(_streak.Step, Is.EqualTo(0));
            Assert.That(_changes, Is.Empty, "Nothing dropped, so nothing is announced.");
        }

        [Test]
        public void SeveralMissesWalkItDownOneStepEach()
        {
            _streak.Advance(45f);

            _streak.Penalise(StreakChangeReason.Miss);
            _streak.Penalise(StreakChangeReason.Miss);
            _streak.Penalise(StreakChangeReason.Miss);
            _streak.Penalise(StreakChangeReason.Miss);

            Assert.That(_streak.Step, Is.EqualTo(0));
        }

        [Test]
        public void ASwitchedOffStreakNeverMoves()
        {
            var off = new StreakMultiplier(15f, Steps, false);
            var changes = 0;
            off.Changed += (o, n, r) => changes++;

            off.Advance(100f);
            off.Penalise(StreakChangeReason.Miss);

            Assert.That(off.Value, Is.EqualTo(1f));
            Assert.That(off.Step, Is.EqualTo(0));
            Assert.That(off.Progress, Is.EqualTo(0f));
            Assert.That(changes, Is.EqualTo(0));
        }

        [Test]
        public void ItCanBeSwitchedOnAndOffForAMode()
        {
            _streak.Advance(30f);

            _streak.SetEnabled(false);
            Assert.That(_streak.Value, Is.EqualTo(1f));

            _streak.SetEnabled(true);
            Assert.That(_streak.Step, Is.EqualTo(0), "Switching starts it again from the bottom.");
        }

        [Test]
        public void ResetGoesBackToTheFirstStepAndSaysSo()
        {
            _streak.Advance(30f);
            _changes.Clear();

            _streak.Reset();

            Assert.That(_streak.Step, Is.EqualTo(0));
            Assert.That(_streak.Progress, Is.EqualTo(0f));
            Assert.That(_changes, Is.EqualTo(new[] { (2, 0, StreakChangeReason.Reset) }));
        }

        [Test]
        public void ZeroOrNegativeTimeDoesNothing()
        {
            _streak.Advance(0f);
            _streak.Advance(-5f);
            _streak.Advance(float.NaN);

            Assert.That(_streak.Progress, Is.EqualTo(0f));
        }

        [Test]
        public void TheStepsAreEditableNumbers()
        {
            var custom = new StreakMultiplier(5f, new[] { 1f, 3f }, true);

            custom.Advance(5f);

            Assert.That(custom.Value, Is.EqualTo(3f));
            Assert.That(custom.IsMaxed, Is.True);
        }

        [TestCase(GameMode.Survival, true)]
        [TestCase(GameMode.Rush, true)]
        [TestCase(GameMode.Calm, false)]
        public void TheShippedTuningSwitchesTheStreakPerMode(GameMode mode, bool expected)
        {
            Assert.That(ScoringTuning.Default.StreakEnabledFor(mode), Is.EqualTo(expected));
        }

        [Test]
        public void TheRuleScalesAndRoundsHalfAwayFromZero()
        {
            var rule = new StreakMultiplierRule(_streak);
            _streak.Advance(15f);
            var context = new ScoreContext("apple", 1, 1, 0d) { Points = 1 };

            rule.Apply(ref context);

            Assert.That(context.Points, Is.EqualTo(2), "1 x 1.5 = 1.5, which rounds up.");
            Assert.That(context.Multiplier, Is.EqualTo(1.5f));
        }

        [Test]
        public void TheRuleLeavesPointsAloneAtTheFirstStep()
        {
            var rule = new StreakMultiplierRule(_streak);
            var context = new ScoreContext("apple", 1, 1, 0d) { Points = 7 };

            rule.Apply(ref context);

            Assert.That(context.Points, Is.EqualTo(7));
            Assert.That(context.Multiplier, Is.EqualTo(1f));
        }
    }
}
