using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SliceRush.Data;
using SliceRush.EditorTools;
using SliceRush.Gameplay;
using UnityEditor;
using UnityEngine;

namespace SliceRush.Tests.EditMode
{
    /// <summary>Checks the fruit that "Slice Rush/Setup/Day 5" put in the project: the catalog asset and what it points at.</summary>
    public sealed class FruitAssetsTests
    {
        private const float Epsilon = 1e-3f;

        private static readonly string[] EightFruit =
            { "apple", "orange", "lemon", "lime", "watermelon", "kiwi", "plum", "peach" };

        private FruitCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            _catalog = AssetDatabase.LoadAssetAtPath<FruitCatalog>(AssetPaths.FruitCatalog);
            Assert.That(_catalog, Is.Not.Null, "There is no fruit catalog. Run Slice Rush/Setup/Day 5.");
        }

        [Test]
        public void TheCatalogHasTheEightFruit()
        {
            Assert.That(_catalog.Fruits.Select(f => f.Id), Is.EquivalentTo(EightFruit));
        }

        [Test]
        public void TheCatalogPassesItsOwnValidation()
        {
            var problems = new List<string>();

            Assert.That(_catalog.Validate(problems), Is.True, string.Join("\n", problems));
        }

        [Test]
        public void CommonFruitAreWeightedOneAndTheWatermelonHalf()
        {
            foreach (FruitData fruit in _catalog.Fruits)
            {
                float expected = fruit.Id == "watermelon" ? 0.5f : 1f;
                Assert.That(fruit.SpawnWeight, Is.EqualTo(expected), $"The weight of {fruit.Id}.");
            }
        }

        [Test]
        public void TheCatalogAsksForTheWatermelonHalfAsOftenAsAnyOtherFruit()
        {
            var picker = _catalog.CreatePicker();
            float other = 0f;
            float melon = 0f;
            for (int i = 0; i < picker.Count; i++)
            {
                if (_catalog.Fruits[i].Id == "watermelon")
                {
                    melon = (float)picker.ProbabilityOf(i);
                }
                else
                {
                    other = (float)picker.ProbabilityOf(i);
                }
            }

            Assert.That(melon, Is.EqualTo(other / 2f).Within(1e-6f));
        }

        [Test]
        public void EveryWholeMeshIsClosed()
        {
            foreach (FruitData fruit in _catalog.Fruits)
            {
                Assert.That(MeshChecks.CountOpenEdges(fruit.WholeMesh), Is.Zero, $"The whole {fruit.Id} has a hole in it.");
                Assert.That(MeshChecks.SignedVolume(fruit.WholeMesh), Is.GreaterThan(0f), $"The whole {fruit.Id} is inside out.");
            }
        }

        [Test]
        public void EveryHalfIsClosedAndFacesOutwards()
        {
            foreach (FruitData fruit in _catalog.Fruits)
            {
                foreach (Mesh half in new[] { fruit.LeftHalfMesh, fruit.RightHalfMesh })
                {
                    Assert.That(MeshChecks.CountOpenEdges(half), Is.Zero, $"{half.name} has a hole in it.");
                    Assert.That(MeshChecks.SignedVolume(half), Is.GreaterThan(0f), $"{half.name} is inside out.");
                }
            }
        }

        [Test]
        public void TheTwoHalvesTogetherAreAsBigAsTheWhole()
        {
            foreach (FruitData fruit in _catalog.Fruits)
            {
                Bounds together = fruit.LeftHalfMesh.bounds;
                together.Encapsulate(fruit.RightHalfMesh.bounds);
                Bounds whole = fruit.WholeMesh.bounds;

                Assert.That(Vector3.Distance(together.min, whole.min), Is.LessThan(Epsilon), $"{fruit.Id}: the halves start in the wrong place.");
                Assert.That(Vector3.Distance(together.max, whole.max), Is.LessThan(Epsilon), $"{fruit.Id}: the halves end in the wrong place.");
            }
        }

        [Test]
        public void EachHalfEndsWithAFleshFaceThatLiesOnTheCut()
        {
            foreach (FruitData fruit in _catalog.Fruits)
            {
                CheckFleshFace(fruit, fruit.LeftHalfMesh, -1f);
                CheckFleshFace(fruit, fruit.RightHalfMesh, 1f);
            }
        }

        [Test]
        public void EachHalfLeavesTheBodyOnItsOwnSideOfTheCut()
        {
            foreach (FruitData fruit in _catalog.Fruits)
            {
                Assert.That(fruit.LeftHalfMesh.bounds.min.y, Is.GreaterThanOrEqualTo(-Epsilon), $"{fruit.Id}: the left half dips below the cut.");
                Assert.That(fruit.RightHalfMesh.bounds.max.y, Is.LessThanOrEqualTo(Epsilon), $"{fruit.Id}: the right half rises above the cut.");
            }
        }

        [Test]
        public void TheFaceOfTheCutIsAGoodSizeForTheCircleTheGameCutsBy()
        {
            foreach (FruitData fruit in _catalog.Fruits)
            {
                // The game cuts by a circle of this radius, so the fruit across its middle should be about that wide: a
                // lemon is narrower than it is long, but none should be a sliver and none should be wider than its circle.
                float widest = 0f;
                foreach (Vector3 vertex in fruit.WholeMesh.vertices)
                {
                    if (Mathf.Abs(vertex.y) < 0.03f)
                    {
                        widest = Mathf.Max(widest, new Vector2(vertex.x, vertex.z).magnitude);
                    }
                }

                Assert.That(widest, Is.InRange(fruit.Radius * 0.55f, fruit.Radius * 1.05f), $"{fruit.Id}: its width at the cut is {widest}, and its radius is {fruit.Radius}.");
            }
        }

        [Test]
        public void EveryFruitHasPicturesOnItsSkinAndItsFlesh()
        {
            foreach (FruitData fruit in _catalog.Fruits)
            {
                Assert.That(fruit.SkinMaterial.GetTexture("_BaseMap"), Is.Not.Null, $"{fruit.Id} has a plain skin.");
                Assert.That(fruit.FleshMaterial.GetTexture("_BaseMap"), Is.Not.Null, $"{fruit.Id} has a plain flesh.");
                Assert.That(fruit.SkinMaterial, Is.Not.SameAs(fruit.FleshMaterial));
            }
        }

        [Test]
        public void EveryFruitHasItsOwnJuiceAndAStain()
        {
            Assert.That(_catalog.Fruits.Select(f => f.JuiceColor).Distinct().Count(), Is.GreaterThanOrEqualTo(6), "The juice colours should differ between fruit.");
            foreach (FruitData fruit in _catalog.Fruits)
            {
                Assert.That(fruit.SplatterSprite, Is.Not.Null, $"{fruit.Id} leaves no stain.");
                Assert.That(fruit.JuiceColor.a, Is.EqualTo(1f).Within(1e-6f), $"{fruit.Id}: the juice colour should be solid.");
                Assert.That(fruit.JuiceAmount, Is.GreaterThan(0f));
            }

            Assert.That(_catalog.Fruits.Select(f => f.SplatterSprite).Distinct().Count(), Is.EqualTo(4), "All four stains should be in use.");
        }

        [Test]
        public void ThereIsOneFruitPrefabAndOneHalfPrefab()
        {
            int fruit = 0;
            int half = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project" }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                fruit += prefab.TryGetComponent(out Fruit _) ? 1 : 0;
                half += prefab.TryGetComponent(out FruitHalf _) ? 1 : 0;
            }

            Assert.That(fruit, Is.EqualTo(1), "There should be one Fruit prefab for every kind of fruit.");
            Assert.That(half, Is.EqualTo(1), "There should be one FruitHalf prefab for every kind of fruit.");
        }

        [Test]
        public void TheFruitPrefabIsReadyToBeSetUpFromData()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetPaths.FruitPrefab);
            var serialized = new SerializedObject(prefab.GetComponent<Fruit>());

            Assert.That(serialized.FindProperty("_filter").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("_renderer").objectReferenceValue, Is.Not.Null);
            Assert.That(prefab.transform.Find("Marker"), Is.Null, "The Day 3 marker block should be gone.");
        }

        private static void CheckFleshFace(FruitData fruit, Mesh half, float expectedNormalY)
        {
            // The cut face is the last submesh, after the skin.
            Assert.That(half.subMeshCount, Is.EqualTo(fruit.WholeMesh.subMeshCount + 1), $"{half.name} should have one more submesh than the whole.");
            int[] triangles = half.GetTriangles(half.subMeshCount - 1);
            Vector3[] vertices = half.vertices;
            Vector3[] normals = half.normals;
            Assert.That(triangles.Length, Is.GreaterThan(0), $"{half.name} has no flesh face.");
            foreach (int index in triangles)
            {
                Assert.That(vertices[index].y, Is.EqualTo(0f).Within(Epsilon), $"{half.name}: the flesh face is off the cut.");
                Assert.That(normals[index].y, Is.EqualTo(expectedNormalY).Within(Epsilon), $"{half.name}: the flesh face looks the wrong way.");
            }
        }
    }
}
