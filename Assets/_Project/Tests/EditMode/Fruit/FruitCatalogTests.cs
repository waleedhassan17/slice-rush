using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SliceRush.Data;
using UnityEngine;

namespace SliceRush.Tests.EditMode
{
    public sealed class FruitCatalogTests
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
        public void ACatalogOfGoodFruitPasses()
        {
            FruitCatalog catalog = _kit.Catalog(_kit.Fruit("apple"), _kit.Fruit("pear", 0.5f));
            var problems = new List<string>();

            Assert.That(catalog.Validate(problems), Is.True, string.Join("\n", problems));
            Assert.That(problems, Is.Empty);
        }

        [Test]
        public void AMissingWholeMeshIsFound()
        {
            FruitCatalog catalog = _kit.Catalog(
                _kit.Fruit("apple"),
                _kit.Fruit("broken", 1f, s => s.FindProperty("_wholeMesh").objectReferenceValue = null));

            Assert.That(Problems(catalog), Has.Exactly(1).Matches<string>(p => p.Contains("broken") && p.Contains("whole mesh")));
        }

        [Test]
        public void AMissingHalfMeshIsFound([Values("_leftHalfMesh", "_rightHalfMesh")] string field)
        {
            FruitCatalog catalog = _kit.Catalog(_kit.Fruit("broken", 1f, s => s.FindProperty(field).objectReferenceValue = null));

            Assert.That(Problems(catalog), Has.Exactly(1).Matches<string>(p => p.Contains("half mesh")));
        }

        [Test]
        public void AMissingMaterialIsFound([Values("_skinMaterial", "_fleshMaterial")] string field)
        {
            FruitCatalog catalog = _kit.Catalog(_kit.Fruit("broken", 1f, s => s.FindProperty(field).objectReferenceValue = null));

            Assert.That(Problems(catalog), Has.Exactly(1).Matches<string>(p => p.Contains("material")));
        }

        [Test]
        public void ADuplicateIdIsFound()
        {
            FruitCatalog catalog = _kit.Catalog(_kit.Fruit("apple"), _kit.Fruit("lime"), _kit.Fruit("apple"));

            List<string> problems = Problems(catalog);

            Assert.That(problems, Has.Exactly(1).Matches<string>(p => p.Contains("'apple'") && p.Contains("0") && p.Contains("2")));
        }

        [Test]
        public void AWeightThatIsNotAboveZeroIsFound([Values(0f, -1f, float.NaN)] float weight)
        {
            FruitCatalog catalog = _kit.Catalog(_kit.Fruit("apple"), _kit.Fruit("odd", weight));

            Assert.That(Problems(catalog), Has.Exactly(1).Matches<string>(p => p.Contains("odd") && p.Contains("weight")));
        }

        [Test]
        public void OtherBadNumbersAreFound()
        {
            FruitCatalog catalog = _kit.Catalog(
                _kit.Fruit("radius", 1f, s => s.FindProperty("_radius").floatValue = 0f),
                _kit.Fruit("scale", 1f, s => s.FindProperty("_scaleRange").vector2Value = new Vector2(1.2f, 0.8f)),
                _kit.Fruit("spin", 1f, s => s.FindProperty("_spinRange").vector2Value = new Vector2(-5f, 10f)),
                _kit.Fruit("speed", 1f, s => s.FindProperty("_launchSpeedMultiplier").floatValue = 0f));

            List<string> problems = Problems(catalog);

            Assert.That(problems, Has.Exactly(1).Matches<string>(p => p.Contains("radius")));
            Assert.That(problems, Has.Exactly(1).Matches<string>(p => p.Contains("scale range")));
            Assert.That(problems, Has.Exactly(1).Matches<string>(p => p.Contains("spin range")));
            Assert.That(problems, Has.Exactly(1).Matches<string>(p => p.Contains("speed multiplier")));
        }

        [Test]
        public void AnEmptyCatalogAnEmptyEntryAndAnEmptyIdAreFound()
        {
            Assert.That(Problems(_kit.Catalog()), Has.Exactly(1).Matches<string>(p => p.Contains("no fruit")));
            Assert.That(Problems(_kit.Catalog(_kit.Fruit("apple"), null)), Has.Exactly(1).Matches<string>(p => p.Contains("Entry 1")));
            Assert.That(
                Problems(_kit.Catalog(_kit.Fruit("x", 1f, s => s.FindProperty("_id").stringValue = "  "))),
                Has.Exactly(1).Matches<string>(p => p.Contains("id is empty")));
        }

        [Test]
        public void SeveralProblemsAreAllReported()
        {
            FruitCatalog catalog = _kit.Catalog(
                _kit.Fruit("a", 0f, s => s.FindProperty("_wholeMesh").objectReferenceValue = null),
                _kit.Fruit("a", 1f, s => s.FindProperty("_fleshMaterial").objectReferenceValue = null));

            Assert.That(Problems(catalog).Count, Is.EqualTo(4), "A missing mesh, a zero weight, a missing material and a repeated id.");
        }

        [Test]
        public void TheCatalogFindsFruitByIdAndMakesAPickerFromTheWeights()
        {
            FruitData apple = _kit.Fruit("apple");
            FruitData melon = _kit.Fruit("watermelon", 0.5f);
            FruitCatalog catalog = _kit.Catalog(apple, melon);

            Assert.That(catalog.Find("watermelon"), Is.SameAs(melon));
            Assert.That(catalog.Find("nothing"), Is.Null);
            Assert.That(catalog.Count, Is.EqualTo(2));
            Assert.That(catalog.Fruits[0], Is.SameAs(apple));

            var picker = catalog.CreatePicker();
            Assert.That(picker.ProbabilityOf(0), Is.EqualTo(2d / 3d).Within(1e-9));
            Assert.That(picker.ProbabilityOf(1), Is.EqualTo(1d / 3d).Within(1e-9));
        }

        private static List<string> Problems(FruitCatalog catalog)
        {
            var problems = new List<string>();
            Assert.That(catalog.Validate(problems), Is.False, "The catalog should have been refused.");
            Assert.That(problems.Count, Is.GreaterThan(0));
            return problems.ToList();
        }
    }
}
