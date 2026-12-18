using NUnit.Framework;
using SliceRush.Gameplay;

namespace SliceRush.Tests.EditMode
{
    public sealed class SlowMoStateTests
    {
        private SlowMoState _state;

        [SetUp]
        public void SetUp()
        {
            _state = new SlowMoState();
        }

        [Test]
        public void NothingRunsAtFirstAndTimeIsNormal()
        {
            Assert.That(_state.IsActive, Is.False);
            Assert.That(_state.Multiplier, Is.EqualTo(1f));
            Assert.That(_state.Remaining, Is.EqualTo(0f));
        }

        [Test]
        public void ARequestWithNoEasesJumpsToTheScaleAndBackAtTheEnd()
        {
            Assert.That(_state.Request(0.4f, 1f, 0f, 0f), Is.True);
            Assert.That(_state.Multiplier, Is.EqualTo(0.4f).Within(1e-5f));

            _state.Advance(0.99f);
            Assert.That(_state.Multiplier, Is.EqualTo(0.4f).Within(1e-5f));

            _state.Advance(0.02f);
            Assert.That(_state.IsActive, Is.False);
            Assert.That(_state.Multiplier, Is.EqualTo(1f));
        }

        [Test]
        public void ItEasesDownThenHoldsThenEasesBackAndEndsExactlyAtTheDuration()
        {
            _state.Request(0.2f, 2f, 0.5f, 0.5f);
            Assert.That(_state.Multiplier, Is.EqualTo(1f).Within(1e-5f));

            _state.Advance(0.25f);
            Assert.That(_state.Multiplier, Is.EqualTo(0.6f).Within(1e-4f), "halfway down the ease-in");

            _state.Advance(0.25f);
            Assert.That(_state.Multiplier, Is.EqualTo(0.2f).Within(1e-5f), "ease-in done");

            _state.Advance(0.9f);
            Assert.That(_state.Multiplier, Is.EqualTo(0.2f).Within(1e-5f), "held");

            _state.Advance(0.35f);
            Assert.That(_state.Multiplier, Is.EqualTo(0.6f).Within(1e-4f), "halfway back up the ease-out");

            _state.Advance(0.35f);
            Assert.That(_state.IsActive, Is.False, "2 s after the call");
            Assert.That(_state.Multiplier, Is.EqualTo(1f));
        }

        [Test]
        public void TheEasingIsSmoothNotAJump()
        {
            _state.Request(0f, 1f, 0.5f, 0f);
            float last = _state.Multiplier;
            for (int i = 0; i < 30; i++)
            {
                _state.Advance(1f / 60f);
                Assert.That(_state.Multiplier, Is.LessThanOrEqualTo(last + 1e-6f), "never goes back up while easing in");
                Assert.That(last - _state.Multiplier, Is.LessThan(0.1f), "no big step");
                last = _state.Multiplier;
            }

            Assert.That(_state.Multiplier, Is.EqualTo(0f).Within(1e-5f));
        }

        [Test]
        public void ASlowerRequestReplacesTheRunningOneAndEasesFromWhereTheSpeedIsNow()
        {
            _state.Request(0.6f, 2f, 0f, 0f);
            _state.Advance(0.5f);

            bool applied = _state.Request(0.2f, 1f, 0.5f, 0f);

            Assert.That(applied, Is.True);
            Assert.That(_state.TargetScale, Is.EqualTo(0.2f));
            Assert.That(_state.Multiplier, Is.EqualTo(0.6f).Within(1e-5f), "starts from the current speed, not from 1");
            Assert.That(_state.Remaining, Is.EqualTo(1f).Within(1e-5f), "the new duration, not 1.5 + 2");

            _state.Advance(0.5f);
            Assert.That(_state.Multiplier, Is.EqualTo(0.2f).Within(1e-5f));
        }

        [Test]
        public void ASlowerRequestDuringTheEaseOutReplacesBecauseTheSpeedIsAlreadyBackUp()
        {
            _state.Request(0.1f, 1f, 0f, 1f);
            _state.Advance(0.5f);
            float now = _state.Multiplier;
            Assert.That(now, Is.GreaterThan(0.1f));

            bool applied = _state.Request(now - 0.1f, 1f, 0f, 0f);

            Assert.That(applied, Is.True);
            Assert.That(_state.Multiplier, Is.EqualTo(now - 0.1f).Within(1e-5f));
        }

        [Test]
        public void AWeakerRequestIsIgnoredAndChangesNothing()
        {
            _state.Request(0.2f, 1f, 0f, 0f);
            _state.Advance(0.25f);

            bool applied = _state.Request(0.7f, 10f, 0.1f, 0.1f);

            Assert.That(applied, Is.False);
            Assert.That(_state.TargetScale, Is.EqualTo(0.2f));
            Assert.That(_state.Remaining, Is.EqualTo(0.75f).Within(1e-5f), "a long weak request does not extend the strong one");
        }

        [Test]
        public void ARequestAtTheSameSpeedExtendsToTheLongerTimeLeftAndNeverAddsUp()
        {
            _state.Request(0.3f, 1f, 0f, 0f);
            _state.Advance(0.5f);
            Assert.That(_state.Remaining, Is.EqualTo(0.5f).Within(1e-5f));

            Assert.That(_state.Request(0.3f, 0.8f, 0f, 0f), Is.True);
            Assert.That(_state.Remaining, Is.EqualTo(0.8f).Within(1e-5f), "0.8, not 1.3");

            Assert.That(_state.Request(0.3f, 0.2f, 0f, 0f), Is.False, "a shorter one adds nothing");
            Assert.That(_state.Remaining, Is.EqualTo(0.8f).Within(1e-5f));
        }

        [Test]
        public void ManyRequestsInARowStillEndAtTheLongestSingleDuration()
        {
            for (int i = 0; i < 20; i++)
            {
                _state.Request(0.5f, 1f, 0f, 0f);
                _state.Advance(0.04f);
            }

            // 20 requests of 1 s each, 0.04 s apart: the last one started at 0.76 s, so it ends at 1.76 s. Not 20 s.
            Assert.That(_state.Remaining, Is.EqualTo(1f - 0.04f).Within(1e-4f));
        }

        [Test]
        public void ARequestThatIsNotSlowMotionIsRefused()
        {
            Assert.That(_state.Request(1f, 1f, 0f, 0f), Is.False, "scale 1");
            Assert.That(_state.Request(2f, 1f, 0f, 0f), Is.False, "faster than normal");
            Assert.That(_state.Request(0.5f, 0f, 0f, 0f), Is.False, "no time");
            Assert.That(_state.Request(0.5f, -1f, 0f, 0f), Is.False, "negative time");
            Assert.That(_state.Request(float.NaN, 1f, 0f, 0f), Is.False);
            Assert.That(_state.IsActive, Is.False);
        }

        [Test]
        public void AScaleBelowZeroIsAFreeze()
        {
            _state.Request(-3f, 1f, 0f, 0f);
            Assert.That(_state.Multiplier, Is.EqualTo(0f));
        }

        [Test]
        public void EasesLongerThanTheEffectAreShrunkToFit()
        {
            _state.Request(0f, 1f, 2f, 2f);

            _state.Advance(0.5f);
            Assert.That(_state.Multiplier, Is.EqualTo(0f).Within(1e-5f), "ease-in took half the time, so it is done");

            _state.Advance(0.49f);
            Assert.That(_state.IsActive, Is.True);
            _state.Advance(0.02f);
            Assert.That(_state.IsActive, Is.False, "still ends at 1 s");
        }

        [Test]
        public void ARequestCanHoldForeverUntilCleared()
        {
            _state.Request(0f, float.PositiveInfinity, 0f, 0f);

            _state.Advance(100000f);

            Assert.That(_state.IsActive, Is.True);
            Assert.That(_state.Multiplier, Is.EqualTo(0f));
            _state.Clear();
            Assert.That(_state.Multiplier, Is.EqualTo(1f));
        }

        [Test]
        public void AFreezeThenEaseBackIsOneRequest()
        {
            // The bomb blast: still for 0.25 s, then eases back to normal over 0.4 s, 0.65 s in all.
            _state.Request(0f, 0.65f, 0f, 0.4f);

            _state.Advance(0.24f);
            Assert.That(_state.Multiplier, Is.EqualTo(0f).Within(1e-5f));

            _state.Advance(0.2f);
            Assert.That(_state.Multiplier, Is.GreaterThan(0f).And.LessThan(1f));

            _state.Advance(0.21f);
            Assert.That(_state.IsActive, Is.False);
        }

        [Test]
        public void ClearReturnsToNormalAtOnce()
        {
            _state.Request(0.1f, 5f, 0f, 0f);
            _state.Clear();

            Assert.That(_state.IsActive, Is.False);
            Assert.That(_state.Multiplier, Is.EqualTo(1f));
            Assert.That(_state.Remaining, Is.EqualTo(0f));
        }

        [Test]
        public void ZeroOrNegativeTimeDoesNotMoveIt()
        {
            _state.Request(0.5f, 1f, 0f, 0f);

            _state.Advance(0f);
            _state.Advance(-1f);
            _state.Advance(float.NaN);

            Assert.That(_state.Remaining, Is.EqualTo(1f));
        }

        [Test]
        public void AClearedStateCanStartAgain()
        {
            _state.Request(0.5f, 1f, 0f, 0f);
            _state.Advance(2f);

            Assert.That(_state.Request(0.25f, 1f, 0f, 0f), Is.True);
            Assert.That(_state.Multiplier, Is.EqualTo(0.25f).Within(1e-5f));
        }
    }
}
