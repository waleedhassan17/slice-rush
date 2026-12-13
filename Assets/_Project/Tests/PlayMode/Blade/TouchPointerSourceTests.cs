using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SliceRush.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace SliceRush.Tests.PlayMode
{
    /// <summary>Sends real touch events through the Input System.</summary>
    public sealed class TouchPointerSourceTests : InputTestFixture
    {
        private readonly List<PointerSample> _samples = new List<PointerSample>(64);
        private TouchPointerSource _source;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Touchscreen>();
            _samples.Clear();
            currentTime = 1.0;
            _source = new TouchPointerSource();
            _source.Enable();
        }

        public override void TearDown()
        {
            _source.Disable();
            base.TearDown();
        }

        [Test]
        public void EverySampleWithinAFrameIsKept()
        {
            QueueAt(1.001, () => BeginTouch(1, new Vector2(10f, 10f), queueEventOnly: true));
            QueueAt(1.005, () => MoveTouch(1, new Vector2(20f, 10f), queueEventOnly: true));
            QueueAt(1.009, () => MoveTouch(1, new Vector2(30f, 10f), queueEventOnly: true));
            QueueAt(1.013, () => MoveTouch(1, new Vector2(40f, 10f), queueEventOnly: true));
            ReadFrame();

            Assert.That(_samples.Select(sample => sample.ScreenPosition.x), Is.EqualTo(new[] { 10f, 20f, 30f, 40f }));
            Assert.That(_samples.Select(sample => sample.Time), Is.EqualTo(new[] { 1.001, 1.005, 1.009, 1.013 }).Within(1e-6));
            Assert.That(_samples[0].Phase, Is.EqualTo(PointerPhase.Down));
            Assert.That(_samples.Skip(1).Select(sample => sample.Phase), Is.All.EqualTo(PointerPhase.Move));
        }

        [Test]
        public void NothingIsReportedTwice()
        {
            QueueAt(1.001, () => BeginTouch(1, new Vector2(10f, 10f), queueEventOnly: true));
            ReadFrame();
            Assert.That(_samples.Count, Is.EqualTo(1));

            ReadFrame();
            Assert.That(_samples, Is.Empty);
            Assert.That(_source.IsDown(1), Is.True);

            QueueAt(1.020, () => MoveTouch(1, new Vector2(20f, 10f), queueEventOnly: true));
            ReadFrame();
            Assert.That(_samples.Count, Is.EqualTo(1));
        }

        [Test]
        public void SamplesThatShareATimestampAreAllKept()
        {
            QueueAt(1.001, () => BeginTouch(1, new Vector2(10f, 10f), queueEventOnly: true));
            QueueAt(1.005, () => MoveTouch(1, new Vector2(20f, 10f), queueEventOnly: true));
            ReadFrame();
            QueueAt(1.005, () => EndTouch(1, new Vector2(25f, 10f), queueEventOnly: true));
            ReadFrame();

            Assert.That(_samples.Count, Is.EqualTo(1));
            Assert.That(_samples[0].Phase, Is.EqualTo(PointerPhase.Up));
            Assert.That(_source.IsDown(1), Is.False);
        }

        [Test]
        public void LiftingAndTouchingAgainInOneFrameGivesTwoContacts()
        {
            QueueAt(1.001, () => BeginTouch(1, new Vector2(10f, 10f), queueEventOnly: true));
            QueueAt(1.005, () => MoveTouch(1, new Vector2(90f, 10f), queueEventOnly: true));
            QueueAt(1.009, () => EndTouch(1, new Vector2(90f, 10f), queueEventOnly: true));
            QueueAt(1.013, () => BeginTouch(2, new Vector2(300f, 10f), queueEventOnly: true));
            ReadFrame();

            Assert.That(_samples.Select(sample => sample.PointerId), Is.EqualTo(new[] { 1, 1, 1, 2 }));
            Assert.That(_samples[2].Phase, Is.EqualTo(PointerPhase.Up));
            Assert.That(_samples[3].Phase, Is.EqualTo(PointerPhase.Down));
        }

        [Test]
        public void TwoFingersAreReportedInTimeOrder()
        {
            QueueAt(1.001, () => BeginTouch(1, new Vector2(10f, 10f), queueEventOnly: true));
            QueueAt(1.002, () => BeginTouch(2, new Vector2(300f, 10f), queueEventOnly: true));
            QueueAt(1.003, () => MoveTouch(1, new Vector2(20f, 10f), queueEventOnly: true));
            QueueAt(1.004, () => MoveTouch(2, new Vector2(310f, 10f), queueEventOnly: true));
            ReadFrame();

            Assert.That(_samples.Select(sample => sample.PointerId), Is.EqualTo(new[] { 1, 2, 1, 2 }));
        }

        [Test]
        public void AFingerAlreadyDownWhenEnabledIsNotANewTouch()
        {
            QueueAt(1.001, () => BeginTouch(1, new Vector2(10f, 10f), queueEventOnly: true));
            ReadFrame();

            _source.Disable();
            _source.Enable();
            ReadFrame();

            Assert.That(_samples, Is.Empty);
        }

        [Test]
        public void ReadingSamplesDoesNotAllocate()
        {
            QueueAt(1.001, () => BeginTouch(1, new Vector2(10f, 10f), queueEventOnly: true));
            ReadFrame();
            QueueAt(1.005, () => MoveTouch(1, new Vector2(20f, 10f), queueEventOnly: true));
            QueueAt(1.009, () => MoveTouch(1, new Vector2(30f, 10f), queueEventOnly: true));
            InputSystem.Update();
            _samples.Clear();

            Assert.That(() => { _source.ReadSamples(_samples); }, Is.Not.AllocatingGCMemory());
            Assert.That(_samples.Count, Is.EqualTo(2));
        }

        private void QueueAt(double time, System.Action queueTouch)
        {
            currentTime = time;
            queueTouch();
        }

        private void ReadFrame()
        {
            InputSystem.Update();
            _samples.Clear();
            _source.ReadSamples(_samples);
        }
    }
}
