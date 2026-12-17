using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;
using SliceRush.Data;
using SliceRush.EditorTools;
using UnityEditor;
using UnityEngine;

namespace SliceRush.Tests.EditMode
{
    /// <summary>
    /// Runs the fruit factory into a folder of its own, with the project's assets left alone, and checks what it makes.
    /// That includes a model it has to import, which the project has none of.
    /// </summary>
    public sealed class FruitFactoryTests
    {
        private const string TempRoot = "Assets/_Project/Tests/Temp";
        private const float Epsilon = 1e-3f;

        private FruitFactoryPaths _paths;

        [SetUp]
        public void SetUp()
        {
            DeleteTempFolder();
            _paths = new FruitFactoryPaths(TempRoot + "/Art", TempRoot + "/Data");
            Directory.CreateDirectory(_paths.Source);
            AssetDatabase.Refresh();
        }

        [TearDown]
        public void TearDown()
        {
            DeleteTempFolder();
        }

        [Test]
        public void MakesEveryAssetOfAFruit()
        {
            FruitSpec apple = FruitSpecs.All().First(s => s.Id == "apple");

            FruitData data = FruitFactory.BuildProcedural(apple, _paths, new Sprite[0]);

            foreach (string path in new[]
            {
                $"{_paths.Meshes}/apple.asset", $"{_paths.Meshes}/apple_Left.asset", $"{_paths.Meshes}/apple_Right.asset",
                $"{_paths.Textures}/apple_Skin.png", $"{_paths.Textures}/apple_Flesh.png",
                $"{_paths.Materials}/apple_Skin.mat", $"{_paths.Materials}/apple_Flesh.mat",
                _paths.DataFile("apple"),
            })
            {
                Assert.That(File.Exists(path), Is.True, $"{path} was not made.");
            }

            var problems = new List<string>();
            data.CollectProblems(problems, "apple");
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
            Assert.That(data.Id, Is.EqualTo("apple"));
            Assert.That(data.Radius, Is.EqualTo(apple.Radius));
            Assert.That(data.SpawnWeight, Is.EqualTo(1f));
        }

        [Test]
        public void EveryOneOfTheEightCanBeMadeAndCutIntoClosedHalves()
        {
            foreach (FruitSpec spec in FruitSpecs.All())
            {
                FruitData data = FruitFactory.BuildProcedural(spec, _paths, new Sprite[0]);

                Assert.That(MeshChecks.CountOpenEdges(data.WholeMesh), Is.Zero, $"The whole {spec.Id} is not closed.");
                Assert.That(MeshChecks.CountOpenEdges(data.LeftHalfMesh), Is.Zero, $"The left half of the {spec.Id} is not closed.");
                Assert.That(MeshChecks.CountOpenEdges(data.RightHalfMesh), Is.Zero, $"The right half of the {spec.Id} is not closed.");
            }
        }

        [Test]
        public void ARunAfterTheFirstChangesNothing()
        {
            FruitSpec[] specs = FruitSpecs.All();
            foreach (FruitSpec spec in specs)
            {
                FruitFactory.BuildProcedural(spec, _paths, new Sprite[0]);
            }

            string before = HashOfEverythingIn(TempRoot);
            foreach (FruitSpec spec in specs)
            {
                FruitFactory.BuildProcedural(spec, _paths, new Sprite[0]);
            }

            Assert.That(HashOfEverythingIn(TempRoot), Is.EqualTo(before), "A second run changed or added files.");
        }

        [Test]
        public void ADataAssetChangedByHandIsKept()
        {
            FruitSpec apple = FruitSpecs.All().First(s => s.Id == "apple");
            FruitData data = FruitFactory.BuildProcedural(apple, _paths, new Sprite[0]);
            var serialized = new SerializedObject(data);
            serialized.FindProperty("_basePoints").intValue = 7;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();

            FruitData again = FruitFactory.BuildProcedural(apple, _paths, new Sprite[0]);

            Assert.That(again, Is.SameAs(data));
            Assert.That(again.BasePoints, Is.EqualTo(7));
        }

        [Test]
        public void TheSameFruitIsMadeEachTimeWhateverTheOrder()
        {
            FruitSpec[] specs = FruitSpecs.All();
            FruitSpec last = specs[specs.Length - 1];
            Mesh first = FruitMeshBuilder.Build(last);
            Mesh second = FruitMeshBuilder.Build(last);

            CollectionAssert.AreEqual(first.vertices, second.vertices);
            CollectionAssert.AreEqual(first.triangles, second.triangles);
            CollectionAssert.AreEqual(FruitTextureGenerator.Flesh(last), FruitTextureGenerator.Flesh(last));
            CollectionAssert.AreEqual(FruitTextureGenerator.Skin(last), FruitTextureGenerator.Skin(last));
            Object.DestroyImmediate(first);
            Object.DestroyImmediate(second);
        }

        [Test]
        public void NoModelsMeansNothingIsImported()
        {
            Assert.That(FruitFactory.ImportModels(_paths, new Sprite[0]), Is.Empty);
        }

        [Test]
        public void RunMakesTheEightWhenThereAreNoModels()
        {
            IReadOnlyList<FruitData> made = FruitFactory.Run(_paths, new Sprite[0]);

            Assert.That(made.Select(f => f.Id), Is.EqualTo(FruitSpecs.All().Select(s => s.Id)));
        }

        [Test]
        public void AModelInTheSourceFolderIsImportedInsteadOfMakingTheEight()
        {
            // A sphere 6 units wide, off to one side, with a name that needs tidying into an id.
            WriteObjSphere($"{_paths.Source}/Mango Test.obj", radius: 3f, centre: new Vector3(1f, 2f, -1f));
            AssetDatabase.ImportAsset($"{_paths.Source}/Mango Test.obj", ImportAssetOptions.ForceSynchronousImport);

            IReadOnlyList<FruitData> made = FruitFactory.Run(_paths, new Sprite[0]);

            Assert.That(made.Count, Is.EqualTo(1), "A model in the folder means only models are imported.");
            FruitData mango = made[0];
            Assert.That(mango.Id, Is.EqualTo("mango_test"));

            // Scaled to the standard size and moved to the middle.
            float widest = mango.WholeMesh.vertices.Max(v => new Vector2(v.x, v.y).magnitude);
            Assert.That(widest, Is.EqualTo(FruitFactory.DefaultModelRadius).Within(Epsilon));
            Assert.That(mango.WholeMesh.bounds.center.magnitude, Is.LessThan(Epsilon));
            Assert.That(mango.Radius, Is.EqualTo(FruitFactory.DefaultModelRadius).Within(Epsilon));

            // Cut in two and closed, with a flesh face made for it.
            Assert.That(MeshChecks.CountOpenEdges(mango.LeftHalfMesh), Is.Zero);
            Assert.That(MeshChecks.CountOpenEdges(mango.RightHalfMesh), Is.Zero);
            Assert.That(mango.LeftHalfMesh.subMeshCount, Is.EqualTo(mango.WholeMesh.subMeshCount + 1));
            Assert.That(mango.FleshMaterial.GetTexture("_BaseMap"), Is.Not.Null);
            Assert.That(mango.SkinMaterial, Is.Not.Null);

            var problems = new List<string>();
            mango.CollectProblems(problems, "mango_test");
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        [Test]
        public void ImportingAModelTwiceChangesNothing()
        {
            WriteObjSphere($"{_paths.Source}/pear.obj", radius: 1f, centre: Vector3.zero);
            AssetDatabase.ImportAsset($"{_paths.Source}/pear.obj", ImportAssetOptions.ForceSynchronousImport);
            FruitFactory.Run(_paths, new Sprite[0]);
            AssetDatabase.SaveAssets();
            string before = HashOfEverythingIn(_paths.Art + "/Meshes") + HashOfEverythingIn(_paths.Data);

            FruitFactory.Run(_paths, new Sprite[0]);
            AssetDatabase.SaveAssets();

            Assert.That(HashOfEverythingIn(_paths.Art + "/Meshes") + HashOfEverythingIn(_paths.Data), Is.EqualTo(before));
        }

        // ---- Helpers ----------------------------------------------------------------------------------------

        private static void DeleteTempFolder()
        {
            if (AssetDatabase.IsValidFolder(TempRoot))
            {
                AssetDatabase.DeleteAsset(TempRoot);
            }

            if (Directory.Exists(TempRoot))
            {
                Directory.Delete(TempRoot, true);
            }

            if (File.Exists(TempRoot + ".meta"))
            {
                File.Delete(TempRoot + ".meta");
            }

            AssetDatabase.Refresh();
        }

        // One number for the names and contents of every file under a folder, leaving out the .meta files, which carry
        // ids that are made when a file is imported.
        private static string HashOfEverythingIn(string folder)
        {
            if (!Directory.Exists(folder))
            {
                return string.Empty;
            }

            using (SHA256 sha = SHA256.Create())
            {
                var text = new StringBuilder();
                foreach (string file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories)
                             .Where(f => !f.EndsWith(".meta")).OrderBy(f => f, System.StringComparer.Ordinal))
                {
                    text.Append(file).Append(':').Append(System.BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(file)))).Append('\n');
                }

                return text.ToString();
            }
        }

        // A closed UV sphere as an OBJ file, with a normal for every point. Its triangles go counter-clockwise seen from
        // outside, as OBJ expects.
        private static void WriteObjSphere(string path, float radius, Vector3 centre)
        {
            const int Rings = 12;
            const int Sectors = 16;
            var points = new List<Vector3> { centre + (Vector3.up * radius) };
            for (int ring = 1; ring < Rings; ring++)
            {
                float phi = Mathf.PI * ring / Rings;
                for (int sector = 0; sector < Sectors; sector++)
                {
                    float theta = 2f * Mathf.PI * sector / Sectors;
                    points.Add(centre + (radius * new Vector3(
                        Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta))));
                }
            }

            points.Add(centre + (Vector3.down * radius));

            var obj = new StringBuilder("o sphere\n");
            var c = CultureInfo.InvariantCulture;
            foreach (Vector3 point in points)
            {
                obj.Append(string.Format(c, "v {0} {1} {2}\n", point.x, point.y, point.z));
            }

            foreach (Vector3 point in points)
            {
                Vector3 normal = (point - centre).normalized;
                obj.Append(string.Format(c, "vn {0} {1} {2}\n", normal.x, normal.y, normal.z));
            }

            int top = 1;
            int bottom = points.Count;
            int RingStart(int ring) => 2 + ((ring - 1) * Sectors);
            void Face(int a, int b, int d) => obj.Append(string.Format(c, "f {0}//{0} {1}//{1} {2}//{2}\n", a, b, d));

            for (int sector = 0; sector < Sectors; sector++)
            {
                int next = (sector + 1) % Sectors;
                Face(top, RingStart(1) + next, RingStart(1) + sector);
                for (int ring = 1; ring < Rings - 1; ring++)
                {
                    int a = RingStart(ring) + sector;
                    int b = RingStart(ring) + next;
                    int d = RingStart(ring + 1) + sector;
                    int e = RingStart(ring + 1) + next;
                    Face(a, b, d);
                    Face(b, e, d);
                }

                Face(bottom, RingStart(Rings - 1) + sector, RingStart(Rings - 1) + next);
            }

            File.WriteAllText(path, obj.ToString());
        }
    }
}
