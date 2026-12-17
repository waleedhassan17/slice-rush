using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SliceRush.Data;
using SliceRush.EditorTools;
using UnityEngine;

namespace SliceRush.Tests.EditMode
{
    public sealed class FruitDataTests
    {
        private FruitTestKit _kit;

        [SetUp]
        public void SetUp()
        {
            _kit = new FruitTestKit();
        }

        [TearDown]
        public void TearDown()
        {
            _kit.Dispose();
        }

        [Test]
        public void ANewFruitHasSensibleDefaults()
        {
            var data = ScriptableObject.CreateInstance<FruitData>();
            try
            {
                Assert.That(data.Behaviour, Is.EqualTo(FruitBehaviour.Normal));
                Assert.That(data.SpawnWeight, Is.EqualTo(1f));
                Assert.That(data.LaunchSpeedMultiplier, Is.EqualTo(1f));
                Assert.That(data.JuiceAmount, Is.EqualTo(1f));
                Assert.That(data.Radius, Is.GreaterThan(0f));
                Assert.That(data.BasePoints, Is.GreaterThan(0));
                Assert.That(data.ScaleRange.x, Is.LessThanOrEqualTo(data.ScaleRange.y));
                Assert.That(data.SpinRange.x, Is.LessThanOrEqualTo(data.SpinRange.y));
            }
            finally
            {
                Object.DestroyImmediate(data);
            }
        }

        [Test]
        public void ANewFruitIsNotValidUntilItHasMeshesAndMaterials()
        {
            var data = ScriptableObject.CreateInstance<FruitData>();
            try
            {
                var problems = new List<string>();

                data.CollectProblems(problems, "new");

                Assert.That(problems, Is.Not.Empty);
                Assert.That(problems.Any(p => p.Contains("id")), Is.False, "A new fruit starts with an id, so the id is not what is missing.");
                Assert.That(problems.Any(p => p.Contains("mesh")), "A missing mesh is a problem.");
                Assert.That(problems.Any(p => p.Contains("material")), "A missing material is a problem.");
            }
            finally
            {
                Object.DestroyImmediate(data);
            }
        }

        [Test]
        public void TheCatalogInspectorListsEveryProblem()
        {
            FruitCatalog catalog = _kit.Catalog(
                _kit.Fruit("apple"),
                _kit.Fruit("apple"),
                _kit.Fruit("pear", 0f));

            string text = FruitCatalogEditor.Describe(catalog, out bool valid);

            Assert.That(valid, Is.False);
            Assert.That(text, Does.StartWith("2 problems:"));
            Assert.That(text, Does.Contain("apple"));
            Assert.That(text, Does.Contain("pear"));
        }

        [Test]
        public void TheCatalogInspectorShowsTheChanceOfEachFruitWhenAllIsWell()
        {
            FruitCatalog catalog = _kit.Catalog(_kit.Fruit("apple"), _kit.Fruit("melon", 0.5f));

            string text = FruitCatalogEditor.Describe(catalog, out bool valid);

            Assert.That(valid, Is.True, text);
            Assert.That(text, Does.Contain("apple: 66.7%"));
            Assert.That(text, Does.Contain("melon: 33.3%"));
        }
    }
}
