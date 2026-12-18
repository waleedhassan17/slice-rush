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
    /// <summary>
    /// Checks what "Slice Rush/Setup/Day 6" made for the bomb: a closed spiky mesh, a core and a skin that read without
    /// colour, its data, its prefab, and that the fruit catalog stays fruit only.
    /// </summary>
    public sealed class BombAssetsTests
    {
        // The least contrast that still reads: a pale glow on a dark body. Accessibility checks ask 3 for shapes.
        private const float MinimumContrast = 3f;

        [Test]
        public void TheBombMeshIsClosedAndHasPositiveVolume()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(AssetPaths.BombMesh);
            Assert.That(mesh, Is.Not.Null, "There is no bomb mesh. Run Slice Rush/Setup/Day 6.");

            Assert.That(MeshChecks.CountOpenEdges(mesh), Is.Zero, "The mesh has holes.");
            Assert.That(MeshChecks.SignedVolume(mesh), Is.GreaterThan(0f), "The mesh faces inward.");
        }

        [Test]
        public void TheBuilderMakesTheSameClosedMeshEveryTime()
        {
            Mesh first = BombMeshBuilder.Build();
            Mesh second = BombMeshBuilder.Build();
            try
            {
                Assert.That(MeshChecks.CountOpenEdges(first), Is.Zero);
                Assert.That(first.vertexCount, Is.EqualTo(second.vertexCount));
                Assert.That(first.triangles, Is.EqualTo(second.triangles));
                Assert.That(first.vertices, Is.EqualTo(second.vertices));
            }
            finally
            {
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
            }
        }

        [Test]
        public void TheBombIsSpikyNotRound()
        {
            Vector3[] spikes = BombMeshBuilder.SpikeDirections();
            Assert.That(spikes.Length, Is.GreaterThanOrEqualTo(10), "A seed pod with plenty of spikes.");

            // The silhouette goes out past the round body at each spike and back again between them.
            float highest = float.MinValue;
            float lowest = float.MaxValue;
            for (int i = 0; i < spikes.Length; i++)
            {
                float height = BombMeshBuilder.SpikeHeight(spikes, spikes[i]);
                highest = Mathf.Max(highest, height);
            }

            for (int i = 0; i < 200; i++)
            {
                float theta = i * 0.37f;
                float phi = 0.3f + ((i % 7) * 0.4f);
                lowest = Mathf.Min(lowest, BombMeshBuilder.Surface(spikes, theta, phi).magnitude);
            }

            Assert.That(highest, Is.GreaterThan(0.1f), "The spikes stand clear of the body.");
            Assert.That(lowest, Is.LessThan(0.4f), "Between the spikes the body is bare.");
        }

        [Test]
        public void TheGlowingCoreStandsOutFromTheBodyWithoutColour()
        {
            float glow = BombTextureGenerator.Luminance(BombTextureGenerator.Glow);
            float valley = BombTextureGenerator.Luminance(BombTextureGenerator.Valley);
            float tip = BombTextureGenerator.Luminance(BombTextureGenerator.Tip);

            Assert.That(BombTextureGenerator.ContrastRatio(glow, valley), Is.GreaterThanOrEqualTo(MinimumContrast), "Glow against the dark body.");
            Assert.That(BombTextureGenerator.ContrastRatio(tip, valley), Is.GreaterThanOrEqualTo(MinimumContrast), "Pale spike tips against the dark body.");

            // On a greyscale screen the same colours have to be as far apart.
            float greyGlow = BombTextureGenerator.Grey(BombTextureGenerator.Glow);
            float greyValley = BombTextureGenerator.Grey(BombTextureGenerator.Valley);
            Assert.That(greyGlow - greyValley, Is.GreaterThan(0.5f), "In greyscale the glow is still far brighter.");
        }

        [Test]
        public void TheSkinGoesFromDarkAtTheBaseOfASpikeToPaleAtItsTip()
        {
            Color32[] skin = BombTextureGenerator.Skin();
            int width = BombTextureGenerator.SkinSize.x;
            int height = BombTextureGenerator.SkinSize.y;
            float bottom = MeanGrey(skin, width, (int)(height * 0.15f));
            float top = MeanGrey(skin, width, height - 1);

            Assert.That(top - bottom, Is.GreaterThan(0.5f), "The tips are pale and the valleys dark, in greyscale too.");
        }

        [Test]
        public void TheBombDataIsABombAndIsValid()
        {
            var data = AssetDatabase.LoadAssetAtPath<FruitData>(AssetPaths.BombData);
            Assert.That(data, Is.Not.Null, "There is no bomb data. Run Slice Rush/Setup/Day 6.");

            var problems = new List<string>();
            data.CollectProblems(problems, "bomb");

            Assert.That(problems, Is.Empty, string.Join("\n", problems));
            Assert.That(data.Id, Is.EqualTo(Bomb.BombId));
            Assert.That(data.Behaviour, Is.EqualTo(FruitBehaviour.Bomb));
        }

        [Test]
        public void TheBombPrefabHasItsCoreAndItsFuse()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetPaths.BombPrefab);
            Assert.That(prefab, Is.Not.Null);
            var bomb = prefab.GetComponent<Bomb>();

            Assert.That(bomb, Is.Not.Null, "The prefab has a Bomb on its root.");
            Assert.That(bomb.Core, Is.Not.Null, "The glowing core.");
            Assert.That(bomb.Fuse, Is.Not.Null, "The fuse sparks.");
            Assert.That(bomb.Core.transform.IsChildOf(prefab.transform), Is.True);
        }

        [Test]
        public void TheFruitCatalogStaysFruitOnly()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<FruitCatalog>(AssetPaths.FruitCatalog);
            Assert.That(catalog, Is.Not.Null);

            Assert.That(catalog.Count, Is.EqualTo(8));
            Assert.That(catalog.Fruits.Any(f => f.Behaviour == FruitBehaviour.Bomb), Is.False, "No bomb among the fruit.");
            Assert.That(catalog.Find(Bomb.BombId), Is.Null);
        }

        [Test]
        public void TheCatalogRefusesABomb()
        {
            var bombData = AssetDatabase.LoadAssetAtPath<FruitData>(AssetPaths.BombData);
            var catalog = ScriptableObject.CreateInstance<FruitCatalog>();
            try
            {
                var field = typeof(FruitCatalog).GetField("_fruits", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                field.SetValue(catalog, new List<FruitData> { bombData });
                var problems = new List<string>();

                Assert.That(catalog.Validate(problems), Is.False);
                Assert.That(problems.Any(p => p.Contains("bomb") || p.Contains("Bomb")), Is.True, string.Join("\n", problems));
            }
            finally
            {
                Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void ThePoolConfigListsTheDaySixPools()
        {
            var config = AssetDatabase.LoadAssetAtPath<PoolConfig>(AssetPaths.PoolConfig);
            Assert.That(config, Is.Not.Null);

            foreach (string path in new[] { AssetPaths.BombPrefab, "Assets/_Project/Prefabs/MissPuddle.prefab", "Assets/_Project/Prefabs/ExplosionBurst.prefab" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.That(prefab, Is.Not.Null, path);
                Assert.That(config.TryGetEntry(prefab, out PoolEntry entry), Is.True, $"{path} is not in the pool config.");
                Assert.That(entry.Max, Is.GreaterThanOrEqualTo(entry.Prewarm));
            }
        }

        private static float MeanGrey(Color32[] pixels, int width, int row)
        {
            float total = 0f;
            for (int x = 0; x < width; x++)
            {
                total += BombTextureGenerator.Grey(pixels[(row * width) + x]);
            }

            return total / width;
        }
    }
}
