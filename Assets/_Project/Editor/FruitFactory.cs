using System;
using System.Collections.Generic;
using System.IO;
using SliceRush.Data;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SliceRush.EditorTools
{
    /// <summary>Where the factory finds its models and puts what it makes. Tests use their own folders.</summary>
    internal sealed class FruitFactoryPaths
    {
        /// <summary>Sets the folders from one art folder and one folder for the fruit data.</summary>
        public FruitFactoryPaths(string artFolder, string dataFolder)
        {
            Art = artFolder;
            Source = artFolder + "/Source";
            Meshes = artFolder + "/Meshes";
            Textures = artFolder + "/Textures";
            Materials = artFolder + "/Materials";
            Data = dataFolder;
        }

        /// <summary>The project's own folders.</summary>
        public static FruitFactoryPaths Project => new FruitFactoryPaths(AssetPaths.FruitArt, AssetPaths.FruitDataFolder);

        /// <summary>The art folder.</summary>
        public string Art { get; }

        /// <summary>Where models to import are put.</summary>
        public string Source { get; }

        /// <summary>Where whole and half meshes are saved.</summary>
        public string Meshes { get; }

        /// <summary>Where pictures are saved.</summary>
        public string Textures { get; }

        /// <summary>Where materials are saved.</summary>
        public string Materials { get; }

        /// <summary>Where the fruit data assets are saved.</summary>
        public string Data { get; }

        /// <summary>The path of a fruit's data asset.</summary>
        public string DataFile(string id)
        {
            return $"{Data}/{id}.asset";
        }
    }

    /// <summary>
    /// Makes the fruit. If there are models in <c>Art/Fruits/Source</c> it imports each one: it sets how the model is read,
    /// scales it to a size, cuts it in half, draws a cut face for it and writes its <see cref="FruitData"/>. If there are none
    /// it makes the eight fruit itself, from code. Nothing that already exists is overwritten, so a second run changes
    /// nothing and a change made by hand is kept. To make a fruit again, delete its assets.
    /// </summary>
    internal static class FruitFactory
    {
        /// <summary>The size a model is scaled to when nothing says otherwise: half its width, in world units.</summary>
        public const float DefaultModelRadius = 0.5f;

        private const float FleshSmoothness = 0.55f;
        private const float ModelSkinSmoothness = 0.4f;

        /// <summary>
        /// Imports the models in the source folder, or makes the eight fruit if there are none. Returns the fruit data
        /// for everything it handled.
        /// </summary>
        /// <param name="paths">The folders to use.</param>
        /// <param name="splatters">The four stain sprites.</param>
        public static IReadOnlyList<FruitData> Run(FruitFactoryPaths paths, Sprite[] splatters)
        {
            if (!AssetDatabase.IsValidFolder(paths.Source))
            {
                Directory.CreateDirectory(paths.Source);
                AssetDatabase.Refresh();
            }

            IReadOnlyList<FruitData> imported = ImportModels(paths, splatters);
            if (imported.Count > 0)
            {
                return imported;
            }

            var made = new List<FruitData>();
            foreach (FruitSpec spec in FruitSpecs.All())
            {
                made.Add(BuildProcedural(spec, paths, splatters));
            }

            return made;
        }

        /// <summary>Makes one of the eight fruit: its mesh, its pictures and materials, its halves and its data.</summary>
        public static FruitData BuildProcedural(FruitSpec spec, FruitFactoryPaths paths, Sprite[] splatters)
        {
            Mesh whole = EnsureWholeMesh(paths, spec.Id, () => FruitMeshBuilder.Build(spec));
            Material skin = EnsureSkinMaterial(paths, spec);
            return Assemble(spec, whole, skin, paths, splatters);
        }

        /// <summary>
        /// Imports every model in the source folder. Each is read with the settings the game needs, scaled so its
        /// outline is about <see cref="DefaultModelRadius"/>, and centred, so the cut through its middle is the plane
        /// Y = 0 of the model as it was exported. Returns the fruit data, or an empty list if there are no models.
        /// </summary>
        /// <param name="paths">The folders to use.</param>
        /// <param name="splatters">The four stain sprites.</param>
        public static IReadOnlyList<FruitData> ImportModels(FruitFactoryPaths paths, Sprite[] splatters)
        {
            var made = new List<FruitData>();
            if (!AssetDatabase.IsValidFolder(paths.Source))
            {
                return made;
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { paths.Source }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                PrepareModel(path);
                string id = IdFromFileName(path);
                FruitSpec spec = ModelSpec(id, splatters.Length > 0 ? made.Count % splatters.Length : 0);
                Mesh whole = EnsureWholeMesh(paths, id, () => NormalisedCopyOfModel(path, DefaultModelRadius));
                Material skin = EnsureModelSkin(paths, spec, path);
                made.Add(Assemble(spec, whole, skin, paths, splatters));
            }

            return made;
        }

        // The one place a fruit is put together, whether it came from code or from a model.
        private static FruitData Assemble(FruitSpec spec, Mesh whole, Material skin, FruitFactoryPaths paths, Sprite[] splatters)
        {
            MeshHalverTool.HalvedAssets halves = MeshHalverTool.HalveToAssets(
                whole, Vector3.up, 0f, paths.Meshes, spec.Id, overwrite: false);

            Texture2D fleshPicture = ProceduralTextures.EnsurePng(
                $"{paths.Textures}/{spec.Id}_Flesh.png",
                FruitTextureGenerator.FleshSize,
                FruitTextureGenerator.FleshSize,
                () => FruitTextureGenerator.Flesh(spec),
                ProceduralTextures.Kind.Color);
            string fleshPath = $"{paths.Materials}/{spec.Id}_Flesh.mat";
            Directory.CreateDirectory(paths.Materials);
            AssetFactory.CreateTexturedLitMaterialIfMissing(fleshPath, fleshPicture, FleshSmoothness);
            AssetDatabase.SaveAssets();

            string dataPath = paths.DataFile(spec.Id);
            var existing = AssetDatabase.LoadAssetAtPath<FruitData>(dataPath);
            if (existing != null)
            {
                return existing;
            }

            Directory.CreateDirectory(paths.Data);
            var data = ScriptableObject.CreateInstance<FruitData>();
            AssetDatabase.CreateAsset(data, dataPath);
            var serialized = new SerializedObject(data);
            serialized.FindProperty("_id").stringValue = spec.Id;
            serialized.FindProperty("_displayName").stringValue = spec.DisplayName;
            serialized.FindProperty("_behaviour").enumValueIndex = (int)FruitBehaviour.Normal;
            serialized.FindProperty("_wholeMesh").objectReferenceValue = whole;
            serialized.FindProperty("_leftHalfMesh").objectReferenceValue = halves.Left;
            serialized.FindProperty("_rightHalfMesh").objectReferenceValue = halves.Right;
            serialized.FindProperty("_skinMaterial").objectReferenceValue = skin;
            serialized.FindProperty("_fleshMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(fleshPath);
            serialized.FindProperty("_juiceColor").colorValue = spec.Juice;
            serialized.FindProperty("_juiceAmount").floatValue = spec.JuiceAmount;
            serialized.FindProperty("_splatterSprite").objectReferenceValue =
                splatters != null && splatters.Length > 0 ? splatters[spec.SplatterIndex % splatters.Length] : null;
            serialized.FindProperty("_basePoints").intValue = spec.Points;
            serialized.FindProperty("_radius").floatValue = spec.Radius;
            serialized.FindProperty("_scaleRange").vector2Value = spec.ScaleRange;
            serialized.FindProperty("_spawnWeight").floatValue = spec.Weight;
            serialized.FindProperty("_launchSpeedMultiplier").floatValue = spec.SpeedMultiplier;
            serialized.FindProperty("_spinRange").vector2Value = spec.SpinRange;
            serialized.FindProperty("_sliceSoundKey").stringValue = $"slice_{spec.Id}";
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Setup] Created {dataPath}");
            return data;
        }

        // The whole mesh asset is made once. If it is there already it is kept, as it might have been changed by hand.
        private static Mesh EnsureWholeMesh(FruitFactoryPaths paths, string id, Func<Mesh> make)
        {
            string path = $"{paths.Meshes}/{id}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                return existing;
            }

            Directory.CreateDirectory(paths.Meshes);
            Mesh mesh = make();
            Mesh saved = MeshHalverTool.SaveMeshAsset(mesh, path);
            AssetDatabase.SaveAssets();
            return saved;
        }

        private static Material EnsureSkinMaterial(FruitFactoryPaths paths, FruitSpec spec)
        {
            Texture2D picture = ProceduralTextures.EnsurePng(
                $"{paths.Textures}/{spec.Id}_Skin.png",
                FruitTextureGenerator.SkinSize.x,
                FruitTextureGenerator.SkinSize.y,
                () => FruitTextureGenerator.Skin(spec),
                ProceduralTextures.Kind.ColorRepeating);
            string path = $"{paths.Materials}/{spec.Id}_Skin.mat";
            Directory.CreateDirectory(paths.Materials);
            AssetFactory.CreateTexturedLitMaterialIfMissing(path, picture, spec.SkinSmoothness);
            AssetDatabase.SaveAssets();
            return AssetFactory.LoadRequired<Material>(path);
        }

        // A model brings its own material. If it has none, a plain one in the fruit's colour is made.
        private static Material EnsureModelSkin(FruitFactoryPaths paths, FruitSpec spec, string modelPath)
        {
            foreach (Object part in AssetDatabase.LoadAllAssetsAtPath(modelPath))
            {
                if (part is Material material)
                {
                    return material;
                }
            }

            string path = $"{paths.Materials}/{spec.Id}_Skin.mat";
            Directory.CreateDirectory(paths.Materials);
            AssetFactory.CreateLitMaterialIfMissing(path, spec.SkinA, ModelSkinSmoothness);
            AssetDatabase.SaveAssets();
            return AssetFactory.LoadRequired<Material>(path);
        }

        // Reads a model the way the game needs: readable, with no compression and none of the extras.
        private static void PrepareModel(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"'{path}' is not a model the importer can read.");
            }

            bool changed = !importer.isReadable
                || importer.meshCompression != ModelImporterMeshCompression.Off
                || importer.importBlendShapes
                || importer.importCameras
                || importer.importLights
                || importer.animationType != ModelImporterAnimationType.None;
            if (!changed)
            {
                return;
            }

            importer.isReadable = true;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.SaveAndReimport();
        }

        // A copy of the model's mesh: one submesh, centred, and scaled until its outline has the given radius.
        private static Mesh NormalisedCopyOfModel(string modelPath, float radius)
        {
            Mesh source = null;
            foreach (Object part in AssetDatabase.LoadAllAssetsAtPath(modelPath))
            {
                if (part is Mesh mesh)
                {
                    source = mesh;
                    break;
                }
            }

            if (source == null)
            {
                throw new InvalidOperationException($"'{modelPath}' has no mesh in it.");
            }

            Vector3[] vertices = source.vertices;
            Vector3 centre = source.bounds.center;
            float widest = 0f;
            foreach (Vector3 vertex in vertices)
            {
                widest = Mathf.Max(widest, new Vector2(vertex.x - centre.x, vertex.y - centre.y).magnitude);
            }

            if (widest <= 0f)
            {
                throw new InvalidOperationException($"'{modelPath}' has no size.");
            }

            float scale = radius / widest;
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = (vertices[i] - centre) * scale;
            }

            var all = new List<int>();
            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                all.AddRange(source.GetTriangles(sub));
            }

            var copy = new Mesh { name = source.name };
            if (vertices.Length > 65535)
            {
                copy.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            }

            copy.vertices = vertices;
            copy.normals = source.normals;
            copy.uv = source.uv;
            copy.SetTriangles(all, 0);
            if (copy.normals.Length != vertices.Length)
            {
                copy.RecalculateNormals();
            }

            copy.RecalculateBounds();
            return copy;
        }

        private static FruitSpec ModelSpec(string id, int splatterIndex)
        {
            Color skin = new Color(0.8f, 0.5f, 0.2f);
            return new FruitSpec
            {
                Id = id,
                DisplayName = char.ToUpperInvariant(id[0]) + id.Substring(1).Replace('_', ' '),
                Shape = FruitShape.Orange,
                Skin = SkinStyle.Pitted,
                Flesh = FleshStyle.Plain,
                Radius = DefaultModelRadius,
                SkinA = skin,
                SkinB = skin,
                SkinC = skin,
                FleshA = new Color(1f, 0.85f, 0.45f),
                FleshB = new Color(1f, 0.95f, 0.75f),
                FleshC = new Color(0.3f, 0.2f, 0.1f),
                Rim = skin,
                Juice = new Color(1f, 0.8f, 0.3f),
                SplatterIndex = splatterIndex
            };
        }

        private static string IdFromFileName(string path)
        {
            return Path.GetFileNameWithoutExtension(path).Trim().ToLowerInvariant().Replace(' ', '_');
        }
    }
}
