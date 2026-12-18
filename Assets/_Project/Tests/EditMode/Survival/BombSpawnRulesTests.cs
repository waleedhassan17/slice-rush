using NUnit.Framework;
using SliceRush.Gameplay;

namespace SliceRush.Tests.EditMode
{
    public sealed class BombSpawnRulesTests
    {
        private BombSpawnRules _rules;

        [SetUp]
        public void SetUp()
        {
            _rules = new BombSpawnRules(0.08f, 5f, 30f);
        }

        [TestCase(0f)]
        [TestCase(2.5f)]
        [TestCase(4.99f)]
        public void NeverABombInTheFirstFiveSecondsWhateverTheRoll(float runSeconds)
        {
            Assert.That(_rules.ShouldLaunch(runSeconds, 0, 0.0), Is.False);
            Assert.That(_rules.MayLaunch(runSeconds, 0), Is.False);
        }

        [Test]
        public void ARollUnderTheChanceMakesABombOnceTheGateIsOpen()
        {
            Assert.That(_rules.ShouldLaunch(5f, 0, 0.0), Is.True);
            Assert.That(_rules.ShouldLaunch(5f, 0, 0.0799), Is.True);
            Assert.That(_rules.ShouldLaunch(5f, 0, 0.08), Is.False, "the chance is a strict upper bound");
            Assert.That(_rules.ShouldLaunch(5f, 0, 0.9), Is.False);
        }

        [TestCase(5f)]
        [TestCase(20f)]
        [TestCase(29.99f)]
        public void NeverASecondBombInOneBurstInTheFirstThirtySeconds(float runSeconds)
        {
            Assert.That(_rules.ShouldLaunch(runSeconds, 1, 0.0), Is.False);
            Assert.That(_rules.ShouldLaunch(runSeconds, 2, 0.0), Is.False);
            Assert.That(_rules.ShouldLaunch(runSeconds, 0, 0.0), Is.True, "the first one is fine");
        }

        [Test]
        public void AfterThirtySecondsABurstMayHoldMoreThanOneBomb()
        {
            Assert.That(_rules.ShouldLaunch(30f, 1, 0.0), Is.True);
            Assert.That(_rules.ShouldLaunch(300f, 2, 0.0), Is.True);
        }

        [Test]
        public void AboutEightPercentOfRollsAreBombsOnceTheGatesAreOpen()
        {
            var random = new System.Random(12345);
            int bombs = 0;
            const int rolls = 100000;
            for (int i = 0; i < rolls; i++)
            {
                if (_rules.ShouldLaunch(60f, 0, random.NextDouble()))
                {
                    bombs++;
                }
            }

            Assert.That(bombs / (double)rolls, Is.EqualTo(0.08).Within(0.005));
        }

        [Test]
        public void AChanceOfZeroNeverMakesABomb()
        {
            var never = new BombSpawnRules(0f, 0f, 0f);

            Assert.That(never.ShouldLaunch(100f, 0, 0.0), Is.False);
        }
    }
}
