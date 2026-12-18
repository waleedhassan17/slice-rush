using System.Collections.Generic;
using NUnit.Framework;
using SliceRush.Gameplay;

namespace SliceRush.Tests.EditMode
{
    public sealed class FreshnessSystemTests
    {
        private FreshnessSystem _system;
        private List<(float oldValue, float newValue, FreshnessReason reason)> _changes;
        private int _emptied;

        [SetUp]
        public void SetUp()
        {
            _system = new FreshnessSystem(FreshnessConfig.Default);
            _changes = new List<(float, float, FreshnessReason)>();
            _emptied = 0;
            _system.Changed += (o, n, r) => _changes.Add((o, n, r));
            _system.Emptied += () => _emptied++;
        }

        [Test]
        public void ItStartsFullAndNotLow()
        {
            Assert.That(_system.Value, Is.EqualTo(100f));
            Assert.That(_system.Fraction, Is.EqualTo(1f));
            Assert.That(_system.IsEmpty, Is.False);
            Assert.That(_system.IsLow, Is.False);
        }

        [TestCase(FruitSize.Small, 88f)]
        [TestCase(FruitSize.Medium, 82f)]
        [TestCase(FruitSize.Large, 75f)]
        public void AMissedFruitDrainsBySize(FruitSize size, float expected)
        {
            Assert.That(_system.DrainMiss(size), Is.True);

            Assert.That(_system.Value, Is.EqualTo(expected));
            Assert.That(_changes, Has.Count.EqualTo(1));
            Assert.That(_changes[0].reason, Is.EqualTo(FreshnessReason.Miss));
            Assert.That(_changes[0].oldValue, Is.EqualTo(100f));
            Assert.That(_changes[0].newValue, Is.EqualTo(expected));
        }

        [Test]
        public void ABombTakesFortyFive()
        {
            _system.ApplyBomb();

            Assert.That(_system.Value, Is.EqualTo(55f));
            Assert.That(_changes[0].reason, Is.EqualTo(FreshnessReason.Bomb));
        }

        [Test]
        public void OneOrTwoCutsInASwipeRefillNothing()
        {
            _system.DrainMiss(FruitSize.Large);
            _changes.Clear();

            _system.RegisterSlice(1, 0.0);
            _system.RegisterSlice(1, 0.1);

            Assert.That(_system.Value, Is.EqualTo(75f));
            Assert.That(_changes, Is.Empty);
        }

        [Test]
        public void TheThirdCutOfASwipeGivesBackThreeTimesFourAtOnce()
        {
            _system.DrainMiss(FruitSize.Large);
            _system.DrainMiss(FruitSize.Large);
            Assert.That(_system.Value, Is.EqualTo(50f));
            _changes.Clear();

            _system.RegisterSlice(7, 1.0);
            _system.RegisterSlice(7, 1.1);
            _system.RegisterSlice(7, 1.2);

            Assert.That(_system.Value, Is.EqualTo(62f), "3 fruit x 4");
            Assert.That(_changes, Has.Count.EqualTo(1));
            Assert.That(_changes[0].reason, Is.EqualTo(FreshnessReason.Chain));
        }

        [Test]
        public void EveryFruitAfterTheThirdGivesBackFourMore()
        {
            _system.DrainMiss(FruitSize.Large);
            _system.DrainMiss(FruitSize.Large);
            _system.DrainMiss(FruitSize.Large);
            Assert.That(_system.Value, Is.EqualTo(25f));

            for (int i = 0; i < 5; i++)
            {
                _system.RegisterSlice(3, i * 0.1);
            }

            Assert.That(_system.Value, Is.EqualTo(25f + 12f + 4f + 4f));
        }

        [Test]
        public void CutsOfDifferentSwipesNeverMakeAChain()
        {
            _system.DrainMiss(FruitSize.Large);
            _changes.Clear();

            _system.RegisterSlice(1, 0.0);
            _system.RegisterSlice(2, 0.1);
            _system.RegisterSlice(3, 0.2);
            _system.RegisterSlice(4, 0.3);

            Assert.That(_system.Value, Is.EqualTo(75f));
            Assert.That(_changes, Is.Empty);
        }

        [Test]
        public void ACutAfterTheWindowStartsANewChain()
        {
            _system.DrainMiss(FruitSize.Large);
            _changes.Clear();

            _system.RegisterSlice(1, 0.0);
            _system.RegisterSlice(1, 0.5);
            _system.RegisterSlice(1, 1.2);
            Assert.That(_system.Value, Is.EqualTo(75f), "the gap between the second and third is 0.7 s, over the 0.6 s window");
            Assert.That(_system.ChainLength, Is.EqualTo(1));

            _system.RegisterSlice(1, 1.3);
            _system.RegisterSlice(1, 1.4);
            Assert.That(_system.Value, Is.EqualTo(87f), "three cuts in a fresh window");
        }

        [Test]
        public void TheWindowIsBetweenNeighboursNotFromTheFirstCut()
        {
            _system.DrainMiss(FruitSize.Large);

            _system.RegisterSlice(1, 0.0);
            _system.RegisterSlice(1, 0.5);
            _system.RegisterSlice(1, 1.0);
            _system.RegisterSlice(1, 1.5);

            Assert.That(_system.Value, Is.EqualTo(75f + 12f + 4f), "each gap is 0.5 s, so the chain holds although it spans 1.5 s");
        }

        [Test]
        public void ABombBreaksTheChainAndIsNotPartOfIt()
        {
            _system.RegisterSlice(1, 0.0);
            _system.RegisterSlice(1, 0.1);
            _system.ApplyBomb();
            Assert.That(_system.Value, Is.EqualTo(55f));

            _system.RegisterSlice(1, 0.2);

            Assert.That(_system.Value, Is.EqualTo(55f), "the third cut is the first of a new chain");
        }

        [Test]
        public void ARefillNeverPassesTheMaximum()
        {
            _system.DrainMiss(FruitSize.Small);

            _system.RegisterSlice(1, 0.0);
            _system.RegisterSlice(1, 0.1);
            _system.RegisterSlice(1, 0.2);

            Assert.That(_system.Value, Is.EqualTo(100f));
            _changes.Clear();

            _system.RegisterSlice(1, 0.3);
            Assert.That(_system.Value, Is.EqualTo(100f));
            Assert.That(_changes, Is.Empty, "no event when nothing changes");
        }

        [Test]
        public void TheValueNeverGoesBelowZero()
        {
            for (int i = 0; i < 10; i++)
            {
                _system.DrainMiss(FruitSize.Large);
            }

            Assert.That(_system.Value, Is.EqualTo(0f));
        }

        [Test]
        public void ItIsLowBelowTwentyFiveButNotAtTwentyFive()
        {
            _system.DrainMiss(FruitSize.Large);
            _system.DrainMiss(FruitSize.Large);
            _system.DrainMiss(FruitSize.Large);
            Assert.That(_system.Value, Is.EqualTo(25f));
            Assert.That(_system.IsLow, Is.False);

            _system.DrainMiss(FruitSize.Small);

            Assert.That(_system.Value, Is.EqualTo(13f));
            Assert.That(_system.IsLow, Is.True);
        }

        [Test]
        public void EmptiedFiresExactlyOnceWhenItReachesZero()
        {
            _system.ApplyBomb();
            _system.ApplyBomb();
            Assert.That(_emptied, Is.EqualTo(0));
            Assert.That(_system.Value, Is.EqualTo(10f));

            _system.DrainMiss(FruitSize.Medium);

            Assert.That(_system.Value, Is.EqualTo(0f));
            Assert.That(_system.IsEmpty, Is.True);
            Assert.That(_emptied, Is.EqualTo(1));
        }

        [Test]
        public void TheChangeThatEmptiesItIsReportedBeforeEmptiedFires()
        {
            var order = new List<string>();
            _system.Changed += (o, n, r) => order.Add("changed " + n);
            _system.Emptied += () => order.Add("emptied");

            for (int i = 0; i < 4; i++)
            {
                _system.DrainMiss(FruitSize.Large);
            }

            Assert.That(order[order.Count - 2], Is.EqualTo("changed 0"));
            Assert.That(order[order.Count - 1], Is.EqualTo("emptied"));
        }

        [Test]
        public void AfterItIsEmptyNothingChangesAndNothingFires()
        {
            for (int i = 0; i < 4; i++)
            {
                _system.DrainMiss(FruitSize.Large);
            }

            int changes = _changes.Count;
            Assert.That(_emptied, Is.EqualTo(1));

            Assert.That(_system.DrainMiss(FruitSize.Large), Is.False);
            Assert.That(_system.ApplyBomb(), Is.False);
            Assert.That(_system.RegisterSlice(1, 0.0), Is.False);
            Assert.That(_system.RegisterSlice(1, 0.1), Is.False);
            Assert.That(_system.RegisterSlice(1, 0.2), Is.False);

            Assert.That(_system.Value, Is.EqualTo(0f), "a chain does not bring it back");
            Assert.That(_changes, Has.Count.EqualTo(changes));
            Assert.That(_emptied, Is.EqualTo(1), "still exactly once");
        }

        [Test]
        public void ResetRefillsAndArmsItForTheNextRun()
        {
            for (int i = 0; i < 4; i++)
            {
                _system.DrainMiss(FruitSize.Large);
            }

            _changes.Clear();
            _system.Reset();

            Assert.That(_system.Value, Is.EqualTo(100f));
            Assert.That(_system.IsEmpty, Is.False);
            Assert.That(_system.ChainLength, Is.EqualTo(0));
            Assert.That(_changes, Has.Count.EqualTo(1));
            Assert.That(_changes[0].reason, Is.EqualTo(FreshnessReason.Reset));

            for (int i = 0; i < 4; i++)
            {
                _system.DrainMiss(FruitSize.Large);
            }

            Assert.That(_emptied, Is.EqualTo(2), "once per run");
        }

        [Test]
        public void ResetAtFullFiresNothing()
        {
            _system.Reset();

            Assert.That(_changes, Is.Empty);
        }

        [Test]
        public void AResetForgetsTheChain()
        {
            _system.RegisterSlice(1, 0.0);
            _system.RegisterSlice(1, 0.1);

            _system.Reset();
            _system.DrainMiss(FruitSize.Large);
            _system.RegisterSlice(1, 0.2);

            Assert.That(_system.Value, Is.EqualTo(75f), "the first cut after a reset is the first of a chain");
        }

        [Test]
        public void ADifferentConfigChangesEveryNumber()
        {
            var config = new FreshnessConfig(
                max: 200f, drainSmall: 1f, drainMedium: 2f, drainLarge: 3f,
                smallMaxRadius: 0.3f, largeMinRadius: 0.9f,
                chainMinimum: 2, chainRefill: 10f, chainWindow: 1f,
                bombDamage: 150f, lowThreshold: 50f);
            var system = new FreshnessSystem(config);

            system.DrainMiss(FruitSize.Large);
            Assert.That(system.Value, Is.EqualTo(197f));

            system.RegisterSlice(1, 0.0);
            system.RegisterSlice(1, 0.9);
            Assert.That(system.Value, Is.EqualTo(200f), "a chain of 2 refills 2 x 10, but the meter caps at 200");

            system.ApplyBomb();
            Assert.That(system.Value, Is.EqualTo(50f));
            Assert.That(system.IsLow, Is.False);
        }
    }
}
