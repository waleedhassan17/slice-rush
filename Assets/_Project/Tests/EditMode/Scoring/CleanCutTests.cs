using NUnit.Framework;
using SliceRush.Gameplay;

namespace SliceRush.Tests.EditMode
{
    public sealed class CleanCutTests
    {
        private CleanCutTracker _tracker;

        [SetUp]
        public void SetUp()
        {
            _tracker = new CleanCutTracker(0.15f, 3);
        }

        [TestCase(0f, true)]
        [TestCase(0.05f, true)]
        [TestCase(0.149f, true)]
        [TestCase(0.15f, true)]
        [TestCase(0.151f, false)]
        [TestCase(0.5f, false)]
        [TestCase(1f, false)]
        [TestCase(-1f, false)]
        public void TheCentreDistanceThresholdIsAFractionOfTheRadius(float offset, bool clean)
        {
            Assert.That(_tracker.IsClean(offset, 1f), Is.EqualTo(clean));
        }

        [Test]
        public void TheThresholdScalesWithTheRadius()
        {
            Assert.That(_tracker.IsClean(0.07f, 0.5f), Is.True, "15% of 0.5 is 0.075.");
            Assert.That(_tracker.IsClean(0.08f, 0.5f), Is.False);
            Assert.That(_tracker.IsClean(0.2f, 2f), Is.True, "15% of 2 is 0.3.");
        }

        [Test]
        public void ARadiusOfZeroIsNeverClean()
        {
            Assert.That(_tracker.IsClean(0f, 0f), Is.False);
        }

        [Test]
        public void PerfectEdgeComesOnExactlyTheThirdCleanCutInARow()
        {
            Assert.That(_tracker.Register(0f, 1f), Is.EqualTo(CleanCutOutcome.Clean));
            Assert.That(_tracker.Register(0f, 1f), Is.EqualTo(CleanCutOutcome.Clean));
            Assert.That(_tracker.Run, Is.EqualTo(2));
            Assert.That(_tracker.Register(0f, 1f), Is.EqualTo(CleanCutOutcome.PerfectEdge));
        }

        [Test]
        public void TheRunStartsAgainAfterAPerfectEdge()
        {
            for (int i = 0; i < 3; i++)
            {
                _tracker.Register(0f, 1f);
            }

            Assert.That(_tracker.Run, Is.EqualTo(0));
            Assert.That(_tracker.Register(0f, 1f), Is.EqualTo(CleanCutOutcome.Clean), "The fourth in a row is the first of the next run.");
            Assert.That(_tracker.Register(0f, 1f), Is.EqualTo(CleanCutOutcome.Clean));
            Assert.That(_tracker.Register(0f, 1f), Is.EqualTo(CleanCutOutcome.PerfectEdge), "Six in a row make two.");
        }

        [Test]
        public void ACutThatIsNotCleanEndsTheRun()
        {
            _tracker.Register(0f, 1f);
            _tracker.Register(0f, 1f);

            Assert.That(_tracker.Register(0.5f, 1f), Is.EqualTo(CleanCutOutcome.None));
            Assert.That(_tracker.Run, Is.EqualTo(0));
            Assert.That(_tracker.Register(0f, 1f), Is.EqualTo(CleanCutOutcome.Clean), "It starts again from one.");
        }

        [Test]
        public void ACutWithAnUnknownDistanceEndsTheRunToo()
        {
            _tracker.Register(0f, 1f);
            _tracker.Register(0f, 1f);

            Assert.That(_tracker.Register(-1f, 1f), Is.EqualTo(CleanCutOutcome.None));
            Assert.That(_tracker.Run, Is.EqualTo(0));
        }

        [Test]
        public void ABombEndsTheRun()
        {
            _tracker.Register(0f, 1f);
            _tracker.Register(0f, 1f);

            _tracker.Break();

            Assert.That(_tracker.Register(0f, 1f), Is.EqualTo(CleanCutOutcome.Clean));
        }

        [Test]
        public void ResetEndsTheRun()
        {
            _tracker.Register(0f, 1f);
            _tracker.Register(0f, 1f);

            _tracker.Reset();

            Assert.That(_tracker.Run, Is.EqualTo(0));
        }

        [Test]
        public void ARunOfTwoNeedsTwoCleanCutsForAPerfectEdge()
        {
            _tracker.Configure(0.15f, 2);

            _tracker.Register(0f, 1f);

            Assert.That(_tracker.Register(0f, 1f), Is.EqualTo(CleanCutOutcome.PerfectEdge));
        }

        [Test]
        public void TheRuleAddsCleanPointsAndTheFlag()
        {
            var rule = new CleanCutRule(_tracker, 3, 15);
            var context = new ScoreContext("apple", 1, 1, 0d, 1, 0.05f, 1f) { Points = 1 };

            rule.Apply(ref context);

            Assert.That(context.Points, Is.EqualTo(4));
            Assert.That(context.Flags, Is.EqualTo(ScoreFlags.CleanCut));
        }

        [Test]
        public void TheRuleAddsThePerfectEdgeOnTopOfTheCleanCutOnTheThird()
        {
            var rule = new CleanCutRule(_tracker, 3, 15);
            ScoreContext context = default;
            for (int i = 0; i < 3; i++)
            {
                context = new ScoreContext("apple", 1, 1, 0d, 1, 0f, 1f) { Points = 1 };
                rule.Apply(ref context);
            }

            Assert.That(context.Points, Is.EqualTo(1 + 3 + 15));
            Assert.That(context.Flags, Is.EqualTo(ScoreFlags.CleanCut | ScoreFlags.PerfectEdge));
        }

        [Test]
        public void TheRuleLeavesAnUncleanCutAlone()
        {
            var rule = new CleanCutRule(_tracker, 3, 15);
            var context = new ScoreContext("apple", 1, 1, 0d, 1, 0.9f, 1f) { Points = 1 };

            rule.Apply(ref context);

            Assert.That(context.Points, Is.EqualTo(1));
            Assert.That(context.Flags, Is.EqualTo(ScoreFlags.None));
        }

        [Test]
        public void TheRuleIsFiledUnderCleanCuts()
        {
            var rule = new CleanCutRule(_tracker, 3, 15);

            Assert.That(rule.Category, Is.EqualTo(ScoreCategory.CleanCut));
            Assert.That(rule.Order, Is.EqualTo(CleanCutRule.RuleOrder));
        }
    }
}
