using System.Collections.Generic;
using NUnit.Framework;
using SliceRush.Gameplay;
using UnityEngine;

namespace SliceRush.Tests.EditMode
{
    public sealed class ChainTrackerTests
    {
        private ChainTracker _tracker;
        private List<ChainResult> _done;

        [SetUp]
        public void SetUp()
        {
            _tracker = new ChainTracker(0.25f, 3);
            _done = new List<ChainResult>();
            _tracker.Completed += _done.Add;
        }

        private int Cut(int swipe, double time, float x = 0f, float y = 0f)
        {
            return _tracker.RegisterSlice(swipe, time, new Vector2(x, y));
        }

        [Test]
        public void TheLengthCountsUpFromOne()
        {
            Assert.That(Cut(1, 0.0), Is.EqualTo(1));
            Assert.That(Cut(1, 0.1), Is.EqualTo(2));
            Assert.That(Cut(1, 0.2), Is.EqualTo(3));
            Assert.That(_tracker.Length, Is.EqualTo(3));
        }

        [Test]
        public void AGapOfTwentyFourHundredthsJoinsTheChain()
        {
            Cut(1, 0.00);
            Cut(1, 0.10);
            Cut(1, 0.20);

            Assert.That(Cut(1, 0.44), Is.EqualTo(4), "0.24 s after the last cut is inside the window.");
        }

        [Test]
        public void AGapOfTwentySixHundredthsSplitsTheChain()
        {
            Cut(1, 0.00);
            Cut(1, 0.10);
            Cut(1, 0.20);

            Assert.That(Cut(1, 0.46), Is.EqualTo(1), "0.26 s after the last cut starts a new chain.");
            Assert.That(_done, Has.Count.EqualTo(1));
            Assert.That(_done[0].Count, Is.EqualTo(3));
        }

        [Test]
        public void AGapOfExactlyTheWindowStillJoins()
        {
            Cut(1, 0.0);

            Assert.That(Cut(1, 0.25), Is.EqualTo(2));
        }

        [Test]
        public void ThreeCutsEachJustInsideTheWindowAreOneChain()
        {
            Cut(1, 0.00);
            Cut(1, 0.24);
            Cut(1, 0.48);
            _tracker.EndSwipe(1);

            Assert.That(_done, Has.Count.EqualTo(1));
            Assert.That(_done[0].Count, Is.EqualTo(3));
        }

        [Test]
        public void ThreeCutsEachJustOutsideTheWindowAreNoChain()
        {
            Cut(1, 0.00);
            Cut(1, 0.26);
            Cut(1, 0.52);
            _tracker.EndSwipe(1);
            _tracker.Tick(10d);

            Assert.That(_done, Is.Empty);
        }

        [Test]
        public void SeparateSwipesNeverMerge()
        {
            Cut(1, 0.00);
            Cut(1, 0.05);
            Assert.That(Cut(2, 0.06), Is.EqualTo(1), "A cut of another swipe starts its own chain, however close in time.");
            Cut(2, 0.07);
            Cut(2, 0.08);

            _tracker.EndSwipe(2);

            Assert.That(_done, Has.Count.EqualTo(1), "Only the second swipe made three; the first made two.");
            Assert.That(_done[0].SwipeId, Is.EqualTo(2));
            Assert.That(_done[0].Count, Is.EqualTo(3));
        }

        [Test]
        public void TwoSwipesWithThreeCutsEachMakeTwoChains()
        {
            for (int i = 0; i < 3; i++)
            {
                Cut(1, i * 0.05);
            }

            for (int i = 0; i < 3; i++)
            {
                Cut(2, 0.5 + (i * 0.05));
            }

            _tracker.EndSwipe(2);

            Assert.That(_done, Has.Count.EqualTo(2));
            Assert.That(_done[0].SwipeId, Is.EqualTo(1));
            Assert.That(_done[1].SwipeId, Is.EqualTo(2));
        }

        [Test]
        public void ABombBreaksTheChainAndTheNextFruitStartsOver()
        {
            Cut(1, 0.00);
            Cut(1, 0.05);
            _tracker.RegisterBreak();

            Assert.That(Cut(1, 0.10), Is.EqualTo(1));
            Cut(1, 0.15);
            _tracker.EndSwipe(1);

            Assert.That(_done, Is.Empty, "Two and two make no chain: the bomb stood between them.");
        }

        [Test]
        public void ABombAfterThreeFruitStillLeavesThatChain()
        {
            Cut(1, 0.00);
            Cut(1, 0.05);
            Cut(1, 0.10);
            _tracker.RegisterBreak();

            Assert.That(_done, Has.Count.EqualTo(1));
            Assert.That(_done[0].Count, Is.EqualTo(3));
            Assert.That(_tracker.Length, Is.EqualTo(0));
        }

        [Test]
        public void AChainIsReportedOnlyOnce()
        {
            Cut(1, 0.00);
            Cut(1, 0.05);
            Cut(1, 0.10);

            _tracker.EndSwipe(1);
            _tracker.EndSwipe(1);
            _tracker.Tick(5d);
            _tracker.RegisterBreak();
            Cut(1, 6d);
            _tracker.Tick(10d);

            Assert.That(_done, Has.Count.EqualTo(1));
        }

        [Test]
        public void AChainShorterThanTheMinimumIsNeverReported()
        {
            Cut(1, 0.00);
            Cut(1, 0.05);
            _tracker.EndSwipe(1);
            _tracker.Tick(10d);

            Assert.That(_done, Is.Empty);
        }

        [Test]
        public void TheWindowPassingClosesTheChainOnATick()
        {
            Cut(1, 0.00);
            Cut(1, 0.10);
            Cut(1, 0.20);

            _tracker.Tick(0.44);
            Assert.That(_done, Is.Empty, "0.24 s after the last cut the chain is still open.");

            _tracker.Tick(0.46);
            Assert.That(_done, Has.Count.EqualTo(1));
            Assert.That(_tracker.Length, Is.EqualTo(0));
        }

        [Test]
        public void TheEndOfAnotherSwipeLeavesTheChainOpen()
        {
            Cut(1, 0.00);
            Cut(1, 0.05);
            Cut(1, 0.10);

            _tracker.EndSwipe(7);

            Assert.That(_done, Is.Empty);
            Assert.That(_tracker.Length, Is.EqualTo(3));
        }

        [Test]
        public void TheCentroidIsTheAverageOfTheCuts()
        {
            Cut(1, 0.00, 0f, 0f);
            Cut(1, 0.05, 2f, 4f);
            Cut(1, 0.10, 4f, 2f);
            _tracker.EndSwipe(1);

            Assert.That(_done[0].Centroid.x, Is.EqualTo(2f).Within(1e-5f));
            Assert.That(_done[0].Centroid.y, Is.EqualTo(2f).Within(1e-5f));
            Assert.That(_done[0].EndTime, Is.EqualTo(0.10).Within(1e-9));
        }

        [Test]
        public void ResetForgetsAnOpenChainWithoutReportingIt()
        {
            Cut(1, 0.00);
            Cut(1, 0.05);
            Cut(1, 0.10);

            _tracker.Reset();
            _tracker.EndSwipe(1);
            _tracker.Tick(10d);

            Assert.That(_done, Is.Empty);
            Assert.That(_tracker.Length, Is.EqualTo(0));
        }

        [Test]
        public void ALongChainIsOneChain()
        {
            for (int i = 0; i < 8; i++)
            {
                Cut(1, i * 0.1);
            }

            _tracker.EndSwipe(1);

            Assert.That(_done, Has.Count.EqualTo(1));
            Assert.That(_done[0].Count, Is.EqualTo(8));
        }

        [Test]
        public void AnotherWindowChangesWhatJoins()
        {
            _tracker.Configure(0.5f, 2);
            Cut(1, 0.0);
            Assert.That(Cut(1, 0.4), Is.EqualTo(2));

            _tracker.EndSwipe(1);

            Assert.That(_done, Has.Count.EqualTo(1), "With a minimum of two, two fruit make a chain.");
        }
    }
}
