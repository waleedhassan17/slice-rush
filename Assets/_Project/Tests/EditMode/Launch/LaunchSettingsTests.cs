using NUnit.Framework;
using SliceRush.Data;
using SliceRush.Gameplay;
using UnityEngine;

namespace SliceRush.Tests.EditMode
{
    /// <summary>Guards the default numbers a designer starts from.</summary>
    public sealed class LaunchSettingsTests
    {
        private const float CameraFieldOfView = 40f;
        private const float CameraDistance = 10f;

        // The biggest fruit the defaults can make: the prefab's base radius times the largest scale.
        private const float PrefabBaseRadius = 0.5f;

        private LaunchSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<LaunchSettings>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
        }

        [TestCase(4f, 3f)]
        [TestCase(16f, 9f)]
        [TestCase(19.5f, 9f)]
        [TestCase(20f, 9f)]
        [TestCase(21f, 9f)]
        public void TheDefaultsLaunchAFruitOnEveryCommonScreenShape(float width, float height)
        {
            Rect visible = CameraBoundsMath.VisibleRect(CameraFieldOfView, width / height, CameraDistance, Vector2.zero);
            var bounds = new LaunchBounds(visible.xMin, visible.xMax, visible.yMin, visible.yMax);
            float radius = PrefabBaseRadius * _settings.MaxScale;
            var random = new System.Random(1);

            for (int i = 0; i < 500; i++)
            {
                bool solved = LaunchSolver.TrySolve(random, bounds, _settings.Tuning, 0f, radius, out LaunchResult launch);
                Assert.That(solved, Is.True);
                Assert.That(launch.FlightTime, Is.InRange(1f, 4f), "An arc should last a readable length of time.");
            }
        }

        [Test]
        public void TheRangesAreOrdered()
        {
            Assert.That(_settings.Tuning.MaxApexFraction, Is.GreaterThanOrEqualTo(_settings.Tuning.MinApexFraction));
            Assert.That(_settings.MaxScale, Is.GreaterThanOrEqualTo(_settings.MinScale));
            Assert.That(_settings.MaxSpin, Is.GreaterThanOrEqualTo(_settings.MinSpin));
        }
    }
}
