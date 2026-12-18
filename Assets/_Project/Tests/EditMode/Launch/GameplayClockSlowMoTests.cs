using NUnit.Framework;
using SliceRush.Gameplay;
using UnityEngine;

namespace SliceRush.Tests.EditMode
{
    public sealed class GameplayClockSlowMoTests
    {
        private GameObject _owner;
        private GameplayClock _clock;

        [SetUp]
        public void SetUp()
        {
            _owner = new GameObject("Clock");
            _clock = _owner.AddComponent<GameplayClock>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_owner);
        }

        [Test]
        public void WithoutSlowMotionTheEffectiveScaleIsTheScale()
        {
            _clock.Scale = 2f;

            Assert.That(_clock.EffectiveScale, Is.EqualTo(2f));
            Assert.That(_clock.IsSlowMoActive, Is.False);
        }

        [Test]
        public void SlowMotionMultipliesTheScaleAndTheDeltaTime()
        {
            _clock.Scale = 2f;

            Assert.That(_clock.SlowMo(0.25f, 1f, 0f, 0f), Is.True);

            Assert.That(_clock.SlowMoMultiplier, Is.EqualTo(0.25f).Within(1e-5f));
            Assert.That(_clock.EffectiveScale, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(_clock.DeltaTime, Is.EqualTo(Time.deltaTime * 0.5f).Within(1e-6f));
        }

        [Test]
        public void ASlowerRequestWinsAndAWeakerOneIsRefused()
        {
            _clock.SlowMo(0.5f, 1f, 0f, 0f);

            Assert.That(_clock.SlowMo(0.8f, 1f, 0f, 0f), Is.False);
            Assert.That(_clock.SlowMo(0.1f, 1f, 0f, 0f), Is.True);
            Assert.That(_clock.SlowMoMultiplier, Is.EqualTo(0.1f).Within(1e-5f));
        }

        [Test]
        public void ResetEffectsPutsEverythingBackToNormal()
        {
            _clock.Scale = 3f;
            _clock.SlowMo(0f, float.PositiveInfinity, 0f, 0f);
            _clock.RequestHitStop(0.1f);

            _clock.ResetEffects();

            Assert.That(_clock.Scale, Is.EqualTo(1f));
            Assert.That(_clock.EffectiveScale, Is.EqualTo(1f));
            Assert.That(_clock.IsSlowMoActive, Is.False);
            Assert.That(_clock.HitStopRemaining, Is.EqualTo(0f));
        }

        [Test]
        public void ClearSlowMoLeavesTheBaseScaleAlone()
        {
            _clock.Scale = 2f;
            _clock.SlowMo(0.1f, 5f, 0f, 0f);

            _clock.ClearSlowMo();

            Assert.That(_clock.Scale, Is.EqualTo(2f));
            Assert.That(_clock.EffectiveScale, Is.EqualTo(2f));
        }
    }
}
