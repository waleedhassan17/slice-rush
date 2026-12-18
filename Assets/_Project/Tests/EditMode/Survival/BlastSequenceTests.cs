using System.Collections.Generic;
using NUnit.Framework;
using SliceRush.Gameplay;

namespace SliceRush.Tests.EditMode
{
    public sealed class BlastSequenceTests
    {
        private BlastSequence _sequence;
        private List<BlastPhase> _entered;

        [SetUp]
        public void SetUp()
        {
            _sequence = new BlastSequence(freezeSeconds: 0.25f, recoverSeconds: 0.4f, fadeSeconds: 0.8f);
            _entered = new List<BlastPhase>();
            _sequence.PhaseEntered += p => _entered.Add(p);
        }

        private void Run(float seconds, float step = 1f / 60f)
        {
            float left = seconds;
            while (left > 1e-6f)
            {
                float dt = System.Math.Min(step, left);
                _sequence.Advance(dt);
                left -= dt;
            }
        }

        [Test]
        public void ItIsIdleUntilBegun()
        {
            Assert.That(_sequence.Phase, Is.EqualTo(BlastPhase.Idle));
            Assert.That(_sequence.IsBusy, Is.False);
            Assert.That(_sequence.IsDone, Is.False);
        }

        [Test]
        public void ASurvivableBlastFreezesThenRecoversThenIsDone()
        {
            Assert.That(_sequence.Begin(BlastKind.Survivable), Is.True);
            Assert.That(_sequence.Phase, Is.EqualTo(BlastPhase.Freeze));

            Run(0.24f);
            Assert.That(_sequence.Phase, Is.EqualTo(BlastPhase.Freeze));

            Run(0.02f);
            Assert.That(_sequence.Phase, Is.EqualTo(BlastPhase.Recover));

            Run(0.38f);
            Assert.That(_sequence.Phase, Is.EqualTo(BlastPhase.Recover));

            Run(0.03f);
            Assert.That(_sequence.Phase, Is.EqualTo(BlastPhase.Done));
            Assert.That(_entered, Is.EqualTo(new[] { BlastPhase.Freeze, BlastPhase.Recover, BlastPhase.Done }));
        }

        [Test]
        public void AFatalBlastFreezesThenFadesThenIsDone()
        {
            _sequence.Begin(BlastKind.Fatal);

            Run(0.26f);
            Assert.That(_sequence.Phase, Is.EqualTo(BlastPhase.Fade));

            Run(0.78f);
            Assert.That(_sequence.Phase, Is.EqualTo(BlastPhase.Fade));

            Run(0.03f);
            Assert.That(_sequence.IsDone, Is.True);
            Assert.That(_entered, Is.EqualTo(new[] { BlastPhase.Freeze, BlastPhase.Fade, BlastPhase.Done }));
        }

        [Test]
        public void AGameOverFromMissesIsJustTheFade()
        {
            _sequence.Begin(BlastKind.GameOver);
            Assert.That(_sequence.Phase, Is.EqualTo(BlastPhase.Fade));

            Run(0.79f);
            Assert.That(_sequence.IsBusy, Is.True);
            Run(0.02f);

            Assert.That(_sequence.IsDone, Is.True);
            Assert.That(_entered, Is.EqualTo(new[] { BlastPhase.Fade, BlastPhase.Done }));
        }

        [Test]
        public void TheLengthsAddUpToWhatEachKindSays()
        {
            Assert.That(_sequence.LengthOf(BlastKind.Survivable), Is.EqualTo(0.65f).Within(1e-6f));
            Assert.That(_sequence.LengthOf(BlastKind.Fatal), Is.EqualTo(1.05f).Within(1e-6f));
            Assert.That(_sequence.LengthOf(BlastKind.GameOver), Is.EqualTo(0.8f).Within(1e-6f));
        }

        [Test]
        public void ItCannotBeInterruptedOrRestartedWhileItPlays()
        {
            _sequence.Begin(BlastKind.Fatal);
            Run(0.1f);

            Assert.That(_sequence.Begin(BlastKind.Survivable), Is.False);
            Assert.That(_sequence.Begin(BlastKind.GameOver), Is.False);

            Assert.That(_sequence.Kind, Is.EqualTo(BlastKind.Fatal));
            Assert.That(_sequence.Phase, Is.EqualTo(BlastPhase.Freeze));
            Assert.That(_sequence.TotalElapsed, Is.EqualTo(0.1f).Within(1e-4f), "the timeline carried on");
            Assert.That(_entered, Is.EqualTo(new[] { BlastPhase.Freeze }));
        }

        [Test]
        public void ItCannotBeBegunAgainAfterItIsDoneUntilCancelled()
        {
            _sequence.Begin(BlastKind.GameOver);
            Run(1f);
            Assert.That(_sequence.IsDone, Is.True);

            Assert.That(_sequence.Begin(BlastKind.Survivable), Is.False);

            _sequence.Cancel();
            Assert.That(_sequence.Phase, Is.EqualTo(BlastPhase.Idle));
            Assert.That(_sequence.Begin(BlastKind.Survivable), Is.True);
        }

        [Test]
        public void CancelStopsItAtOnceWithoutRaisingAnything()
        {
            _sequence.Begin(BlastKind.Survivable);
            Run(0.1f);
            _entered.Clear();

            _sequence.Cancel();
            Run(5f);

            Assert.That(_sequence.Phase, Is.EqualTo(BlastPhase.Idle));
            Assert.That(_sequence.IsBusy, Is.False);
            Assert.That(_entered, Is.Empty);
        }

        [Test]
        public void OneHugeStepRunsThroughEveryPhaseAndRaisesEachOnce()
        {
            _sequence.Begin(BlastKind.Fatal);

            _sequence.Advance(100f);

            Assert.That(_sequence.IsDone, Is.True);
            Assert.That(_entered, Is.EqualTo(new[] { BlastPhase.Freeze, BlastPhase.Fade, BlastPhase.Done }));
            Assert.That(_sequence.TotalElapsed, Is.EqualTo(1.05f).Within(1e-4f), "time after the end is not counted");
        }

        [Test]
        public void ItDoesNotMoveOnZeroNegativeOrNotANumberTime()
        {
            _sequence.Begin(BlastKind.Survivable);

            _sequence.Advance(0f);
            _sequence.Advance(-5f);
            _sequence.Advance(float.NaN);

            Assert.That(_sequence.TotalElapsed, Is.EqualTo(0f));
            Assert.That(_sequence.Phase, Is.EqualTo(BlastPhase.Freeze));
        }

        [Test]
        public void APhaseOfZeroLengthIsPassedStraightThrough()
        {
            var quick = new BlastSequence(0f, 0.4f, 0.8f);
            var seen = new List<BlastPhase>();
            quick.PhaseEntered += p => seen.Add(p);

            quick.Begin(BlastKind.Survivable);

            Assert.That(quick.Phase, Is.EqualTo(BlastPhase.Recover));
            Assert.That(seen, Is.EqualTo(new[] { BlastPhase.Freeze, BlastPhase.Recover }));
        }

        [Test]
        public void TheProgressRunsFromZeroToOneInsideEachPhase()
        {
            _sequence.Begin(BlastKind.GameOver);
            Assert.That(_sequence.PhaseProgress, Is.EqualTo(0f));

            Run(0.4f);
            Assert.That(_sequence.PhaseProgress, Is.EqualTo(0.5f).Within(0.01f));

            Run(0.5f);
            Assert.That(_sequence.PhaseProgress, Is.EqualTo(1f));
        }
    }
}
