using System;
using NUnit.Framework;
using SliceRush.Core;

namespace SliceRush.Tests.EditMode
{
    public sealed class WeightedRandomTests
    {
        private const int Draws = 100000;

        // The chance of each, within 1.5 percentage points.
        private const double Tolerance = 0.015;

        [Test]
        public void ADrawOfOneHundredThousandMatchesTheWeights()
        {
            string[] names = { "a", "b", "c", "d", "e" };
            float[] weights = { 1f, 1f, 0.5f, 2f, 0.25f };
            var picker = new WeightedRandom<string>(names, weights);
            var random = new Random(12345);
            var counts = new int[names.Length];

            for (int i = 0; i < Draws; i++)
            {
                counts[picker.PickIndex(random)]++;
            }

            double total = 4.75d;
            for (int i = 0; i < names.Length; i++)
            {
                double expected = weights[i] / total;
                double actual = counts[i] / (double)Draws;
                Assert.That(actual, Is.EqualTo(expected).Within(Tolerance), $"'{names[i]}' was drawn {actual:P2}, expected {expected:P2}.");

                // And closer than that: within five standard deviations of the chance.
                double sigma = Math.Sqrt(expected * (1d - expected) / Draws);
                Assert.That(actual, Is.EqualTo(expected).Within(5d * sigma), $"'{names[i]}' is further from {expected:P2} than chance explains.");
            }
        }

        [Test]
        public void TheRealCatalogWeightsGiveTheWatermelonHalfTheChance()
        {
            // Seven fruit at 1 and a watermelon at 0.5.
            var items = new[] { 0, 1, 2, 3, 4, 5, 6, 7 };
            var weights = new[] { 1f, 1f, 1f, 1f, 0.5f, 1f, 1f, 1f };
            var picker = new WeightedRandom<int>(items, weights);
            var random = new Random(99);
            var counts = new int[8];

            for (int i = 0; i < Draws; i++)
            {
                counts[picker.Pick(random)]++;
            }

            Assert.That(counts[4] / (double)Draws, Is.EqualTo(0.5d / 7.5d).Within(Tolerance));
            Assert.That(counts[0] / (double)Draws, Is.EqualTo(1d / 7.5d).Within(Tolerance));
            Assert.That(counts[4] * 2d, Is.EqualTo(counts[0]).Within(Draws * 0.02d), "The watermelon should come up half as often as any one other fruit.");
            Assert.That(counts[4] * 2d, Is.EqualTo(counts[1]).Within(Draws * 0.02d));
        }

        [Test]
        public void AWeightOfZeroIsNeverDrawn()
        {
            var picker = new WeightedRandom<int>(new[] { 0, 1, 2, 3, 4 }, new[] { 0f, 1f, 0f, 3f, 0f });
            var random = new Random(7);
            var counts = new int[5];

            for (int i = 0; i < Draws; i++)
            {
                counts[picker.Pick(random)]++;
            }

            Assert.That(counts[0], Is.Zero);
            Assert.That(counts[2], Is.Zero);
            Assert.That(counts[4], Is.Zero);
            Assert.That(counts[1] + counts[3], Is.EqualTo(Draws));
            Assert.That(counts[3] / (double)Draws, Is.EqualTo(0.75d).Within(Tolerance));
        }

        [Test]
        public void TheSameSeedGivesTheSameSequenceAndAnotherSeedDoesNot()
        {
            var picker = new WeightedRandom<int>(new[] { 0, 1, 2, 3 }, new[] { 1f, 2f, 3f, 4f });
            var first = new Random(42);
            var second = new Random(42);
            var other = new Random(43);
            int differences = 0;

            for (int i = 0; i < 1000; i++)
            {
                int a = picker.Pick(first);
                int b = picker.Pick(second);
                int c = picker.Pick(other);
                Assert.That(b, Is.EqualTo(a), $"Draw {i} differs for the same seed.");
                if (c != a)
                {
                    differences++;
                }
            }

            Assert.That(differences, Is.GreaterThan(100), "A different seed should give a different sequence.");
        }

        [Test]
        public void EachPickUsesExactlyOneNumberFromTheGenerator()
        {
            var picker = new WeightedRandom<int>(new[] { 0, 1, 2 }, new[] { 1f, 1f, 1f });
            var used = new Random(5);
            var reference = new Random(5);

            for (int i = 0; i < 10; i++)
            {
                picker.Pick(used);
                reference.NextDouble();
            }

            Assert.That(used.NextDouble(), Is.EqualTo(reference.NextDouble()));
        }

        [Test]
        public void TheEdgesOfTheRollStayInsideTheList()
        {
            var picker = new WeightedRandom<int>(new[] { 0, 1, 2, 3 }, new[] { 0f, 1f, 1f, 0f });

            Assert.That(picker.Pick(new FixedRandom(0d)), Is.EqualTo(1), "The lowest roll must skip an item with weight zero at the start.");
            Assert.That(picker.Pick(new FixedRandom(0.4999999d)), Is.EqualTo(1));
            Assert.That(picker.Pick(new FixedRandom(0.5d)), Is.EqualTo(2));
            Assert.That(picker.Pick(new FixedRandom(1d - Math.Pow(2d, -53))), Is.EqualTo(2), "The highest roll must skip an item with weight zero at the end.");
            Assert.That(picker.Pick(new FixedRandom(1d)), Is.EqualTo(2), "A roll that rounds up to the total must still land on a real item.");
        }

        [Test]
        public void ASingleItemIsAlwaysPicked()
        {
            var picker = new WeightedRandom<string>(new[] { "only" }, new[] { 0.001f });
            var random = new Random(1);

            for (int i = 0; i < 100; i++)
            {
                Assert.That(picker.Pick(random), Is.EqualTo("only"));
            }
        }

        [Test]
        public void ChancesAddUpToOne()
        {
            var picker = new WeightedRandom<int>(new[] { 0, 1, 2 }, new[] { 1f, 0f, 3f });

            Assert.That(picker.ProbabilityOf(0), Is.EqualTo(0.25d).Within(1e-12));
            Assert.That(picker.ProbabilityOf(1), Is.Zero);
            Assert.That(picker.ProbabilityOf(2), Is.EqualTo(0.75d).Within(1e-12));
            Assert.That(picker.TotalWeight, Is.EqualTo(4d));
            Assert.That(picker.Count, Is.EqualTo(3));
            Assert.That(picker[2], Is.EqualTo(2));
        }

        [Test]
        public void TheListsAreCopied()
        {
            var items = new[] { 1, 2 };
            var weights = new[] { 1f, 0f };
            var picker = new WeightedRandom<int>(items, weights);
            weights[1] = 100f;
            items[0] = 99;

            Assert.That(picker.Pick(new Random(3)), Is.EqualTo(1));
            Assert.That(picker.ProbabilityOf(1), Is.Zero);
        }

        [Test]
        public void BadInputIsRefused()
        {
            Assert.Throws<ArgumentException>(() => new WeightedRandom<int>(Array.Empty<int>(), Array.Empty<float>()), "No items.");
            Assert.Throws<ArgumentException>(() => new WeightedRandom<int>(new[] { 1, 2 }, new[] { 1f }), "Different lengths.");
            Assert.Throws<ArgumentException>(() => new WeightedRandom<int>(new[] { 1, 2 }, new[] { 1f, -0.1f }), "A negative weight.");
            Assert.Throws<ArgumentException>(() => new WeightedRandom<int>(new[] { 1, 2 }, new[] { 1f, float.NaN }), "Not a number.");
            Assert.Throws<ArgumentException>(() => new WeightedRandom<int>(new[] { 1, 2 }, new[] { 1f, float.PositiveInfinity }), "Infinity.");
            Assert.Throws<ArgumentException>(() => new WeightedRandom<int>(new[] { 1, 2 }, new[] { 0f, 0f }), "All zero.");
            Assert.Throws<ArgumentNullException>(() => new WeightedRandom<int>(null, new[] { 1f }));
            Assert.Throws<ArgumentNullException>(() => new WeightedRandom<int>(new[] { 1 }, null));
            Assert.Throws<ArgumentNullException>(() => new WeightedRandom<int>(new[] { 1 }, new[] { 1f }).Pick(null));
        }

        // A generator that always gives the same number, so the edges can be tried.
        private sealed class FixedRandom : Random
        {
            private readonly double _value;

            public FixedRandom(double value)
            {
                _value = value;
            }

            public override double NextDouble() => _value;
        }
    }
}
