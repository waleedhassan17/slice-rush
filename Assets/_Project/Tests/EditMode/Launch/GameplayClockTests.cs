using NUnit.Framework;
using SliceRush.Gameplay;
using UnityEngine;

namespace SliceRush.Tests.EditMode
{
    public sealed class GameplayClockTests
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
        public void TheScaleStartsAtNormalSpeed()
        {
            Assert.That(_clock.Scale, Is.EqualTo(1f));
        }

        [TestCase(0.5f, 0.5f)]
        [TestCase(4f, 4f)]
        [TestCase(0f, 0f)]
        [TestCase(-3f, 0f)]
        [TestCase(1000f, GameplayClock.MaxScale)]
        public void TheScaleIsKeptInRange(float requested, float expected)
        {
            _clock.Scale = requested;
            Assert.That(_clock.Scale, Is.EqualTo(expected));
        }

        [Test]
        public void ChangingTheGameplayScaleLeavesUnityTimeAlone()
        {
            float before = Time.timeScale;

            _clock.Scale = 0.25f;

            Assert.That(Time.timeScale, Is.EqualTo(before));
        }

        [Test]
        public void TheDeltaTimeIsUnitysDeltaTimeTimesTheScale()
        {
            _clock.Scale = 4f;
            Assert.That(_clock.DeltaTime, Is.EqualTo(Time.deltaTime * 4f));
        }
    }
}
