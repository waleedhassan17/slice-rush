using NUnit.Framework;
using SliceRush.Gameplay;

namespace SliceRush.Tests.EditMode
{
    public sealed class FruitSizeTests
    {
        [TestCase(0.41f, FruitSize.Small)]
        [TestCase(0.45f, FruitSize.Small)]
        [TestCase(0.451f, FruitSize.Medium)]
        [TestCase(0.50f, FruitSize.Medium)]
        [TestCase(0.599f, FruitSize.Medium)]
        [TestCase(0.60f, FruitSize.Large)]
        [TestCase(0.75f, FruitSize.Large)]
        public void TheRadiusDecidesTheSize(float radius, FruitSize expected)
        {
            Assert.That(FreshnessConfig.Default.Classify(radius), Is.EqualTo(expected));
        }

        [TestCase(FruitSize.Small, 12f)]
        [TestCase(FruitSize.Medium, 18f)]
        [TestCase(FruitSize.Large, 25f)]
        public void EachSizeHasItsCost(FruitSize size, float expected)
        {
            Assert.That(FreshnessConfig.Default.DrainFor(size), Is.EqualTo(expected));
        }

        [Test]
        public void ABiggerFruitNeverCostsLess()
        {
            FreshnessConfig config = FreshnessConfig.Default;

            Assert.That(config.DrainFor(FruitSize.Medium), Is.GreaterThan(config.DrainFor(FruitSize.Small)));
            Assert.That(config.DrainFor(FruitSize.Large), Is.GreaterThan(config.DrainFor(FruitSize.Medium)));
        }
    }
}
