using NUnit.Framework;
using SliceRush.Gameplay;

namespace SliceRush.Tests.EditMode
{
    public sealed class HitStopBudgetTests
    {
        private const float Frame = 1f / 60f;
        private const float Epsilon = 1e-6f;

        [Test]
        public void ThirtyMillisecondsTakeTwoFramesAtSixtyFramesPerSecond()
        {
            var budget = new HitStopBudget();
            budget.Request(0.03f);

            float first = budget.Consume(Frame);
            float second = budget.Consume(Frame);
            float third = budget.Consume(Frame);

            Assert.That(first, Is.EqualTo(Frame).Within(Epsilon), "The whole first frame is frozen.");
            Assert.That(second, Is.EqualTo(0.03f - Frame).Within(Epsilon), "Only the rest of the budget is frozen in the second.");
            Assert.That(third, Is.Zero);
            Assert.That(first + second, Is.EqualTo(0.03f).Within(Epsilon));
        }

        [TestCase(1f / 30f)]
        [TestCase(1f / 120f)]
        [TestCase(0.5f)]
        public void TheTotalFrozenIsTheRequestWhateverTheFrameLength(float frame)
        {
            var budget = new HitStopBudget();
            budget.Request(0.03f);

            float total = 0f;
            for (int i = 0; i < 200; i++)
            {
                total += budget.Consume(frame);
            }

            Assert.That(total, Is.EqualTo(0.03f).Within(Epsilon));
            Assert.That(budget.Remaining, Is.Zero);
        }

        [Test]
        public void RequestsDoNotAddUpButTheLongerWins()
        {
            var budget = new HitStopBudget();
            budget.Request(0.03f);
            budget.Request(0.03f);
            Assert.That(budget.Remaining, Is.EqualTo(0.03f).Within(Epsilon));

            budget.Request(0.05f);
            Assert.That(budget.Remaining, Is.EqualTo(0.05f).Within(Epsilon));

            budget.Request(0.01f);
            Assert.That(budget.Remaining, Is.EqualTo(0.05f).Within(Epsilon));
        }

        [Test]
        public void ARequestIsCappedSoAMistakeCannotFreezeTheGame()
        {
            var budget = new HitStopBudget();

            budget.Request(60f);

            Assert.That(budget.Remaining, Is.EqualTo(HitStopBudget.MaxSeconds));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        public void NothingHappensForANonsenseRequest(float seconds)
        {
            var budget = new HitStopBudget();

            budget.Request(seconds);

            Assert.That(budget.Remaining, Is.Zero);
            Assert.That(budget.Consume(Frame), Is.Zero);
        }

        [Test]
        public void AFrameOfNoLengthFreezesNothingAndKeepsTheBudget()
        {
            var budget = new HitStopBudget();
            budget.Request(0.03f);

            Assert.That(budget.Consume(0f), Is.Zero);
            Assert.That(budget.Consume(-1f), Is.Zero);
            Assert.That(budget.Remaining, Is.EqualTo(0.03f).Within(Epsilon));
        }

        [Test]
        public void ClearForgetsWhatIsLeft()
        {
            var budget = new HitStopBudget();
            budget.Request(0.03f);

            budget.Clear();

            Assert.That(budget.Remaining, Is.Zero);
        }
    }
}
