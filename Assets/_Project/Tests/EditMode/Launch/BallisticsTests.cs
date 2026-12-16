using NUnit.Framework;
using SliceRush.Gameplay;

namespace SliceRush.Tests.EditMode
{
    public sealed class BallisticsTests
    {
        private const float Gravity = 14f;
        private const float Tolerance = 1e-3f;

        [Test]
        public void OneBigStepEndsWhereAThousandSmallOnesDo()
        {
            const float StartY = -4f;
            const float StartVelocity = 12f;
            const float Duration = 1.7f;

            float y = StartY;
            float velocity = StartVelocity;
            const int Steps = 1000;
            const float Step = Duration / Steps;
            for (int i = 0; i < Steps; i++)
            {
                y += Ballistics.Displacement(velocity, -Gravity, Step);
                velocity = Ballistics.VelocityYAt(velocity, Gravity, Step);
            }

            Assert.That(y, Is.EqualTo(Ballistics.HeightAt(StartY, StartVelocity, Gravity, Duration)).Within(Tolerance));
            Assert.That(velocity, Is.EqualTo(Ballistics.VelocityYAt(StartVelocity, Gravity, Duration)).Within(Tolerance));
        }

        [Test]
        public void TheApexIsWhereTheVelocityReachesZero()
        {
            const float Speed = 11f;
            float time = Ballistics.TimeToApex(Speed, Gravity);

            Assert.That(Ballistics.VelocityYAt(Speed, Gravity, time), Is.Zero.Within(Tolerance));
            Assert.That(Ballistics.HeightAt(0f, Speed, Gravity, time), Is.EqualTo(Ballistics.RiseHeight(Speed, Gravity)).Within(Tolerance));
        }

        [Test]
        public void FallingBackToTheStartHeightTakesTwiceTheTimeToTheApex()
        {
            const float Speed = 11f;
            Assert.That(
                Ballistics.TimeToFallTo(-4f, Speed, Gravity, -4f),
                Is.EqualTo(2f * Ballistics.TimeToApex(Speed, Gravity)).Within(Tolerance));
        }

        [Test]
        public void TimeToFallToIsWhenTheBodyIsThereAndGoingDown()
        {
            const float StartY = -4f;
            const float Speed = 11f;
            const float Target = -2f;

            float time = Ballistics.TimeToFallTo(StartY, Speed, Gravity, Target);

            Assert.That(Ballistics.HeightAt(StartY, Speed, Gravity, time), Is.EqualTo(Target).Within(Tolerance));
            Assert.That(Ballistics.VelocityYAt(Speed, Gravity, time), Is.LessThan(0f));
        }

        [Test]
        public void ATargetAboveTheApexIsNeverReached()
        {
            Assert.That(Ballistics.TimeToFallTo(0f, 5f, Gravity, 100f), Is.Zero);
        }
    }
}
