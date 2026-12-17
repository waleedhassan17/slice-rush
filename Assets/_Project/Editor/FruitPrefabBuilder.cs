using System.IO;
using SliceRush.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Creates the placeholder Fruit prefab, or updates it in place and keeps anything added by hand: an
    /// orange sphere with a small green block on its front, so its spin can be seen. It has no collider and
    /// no Rigidbody, because the game does its own physics and cutting.
    /// </summary>
    internal static class FruitPrefabBuilder
    {
        /// <summary>The colour of the placeholder fruit.</summary>
        public static readonly Color FruitColor = new Color(1f, 0.52f, 0.1f);

        /// <summary>The colour of the block that makes the spin visible.</summary>
        public static readonly Color MarkerColor = new Color(0.2f, 0.7f, 0.25f);

        private const string VisualName = "Visual";
        private const string MarkerName = "Marker";
        private const float FruitSmoothness = 0.45f;
        private const float MarkerSize = 0.2f;

        // On the sphere's surface (radius 0.5), facing the camera, so it turns into view as the fruit spins.
        private static readonly Vector3 MarkerPosition = new Vector3(0.3f, 0.3f, -0.28f);

        /// <summary>Creates the two materials, unless they exist.</summary>
        public static void CreateMaterials()
        {
            AssetFactory.CreateLitMaterialIfMissing(AssetPaths.FruitMaterial, FruitColor, FruitSmoothness);
            AssetFactory.CreateLitMaterialIfMissing(AssetPaths.FruitMarkerMaterial, MarkerColor, FruitSmoothness);
        }

        /// <summary>Builds the prefab. The materials must exist.</summary>
        public static void Build()
        {
            bool exists = File.Exists(AssetPaths.FruitPrefab);
            GameObject root = exists
                ? PrefabUtility.LoadPrefabContents(AssetPaths.FruitPrefab)
                : new GameObject(Path.GetFileNameWithoutExtension(AssetPaths.FruitPrefab));
            try
            {
                Configure(root);
                Directory.CreateDirectory(Path.GetDirectoryName(AssetPaths.FruitPrefab));
                PrefabUtility.SaveAsPrefabAsset(root, AssetPaths.FruitPrefab, out bool saved);
                if (!saved)
                {
                    throw new IOException($"Could not save {AssetPaths.FruitPrefab}");
                }
            }
            finally
            {
                if (exists)
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
                else
                {
                    Object.DestroyImmediate(root);
                }
            }

            Debug.Log($"[Setup] Prefab ready: {AssetPaths.FruitPrefab}");
        }

        private static void Configure(GameObject root)
        {
            Fruit fruit = root.GetOrAdd<Fruit>();
            BuildPart(root.transform, VisualName, PrimitiveType.Sphere, AssetPaths.FruitMaterial, Vector3.zero, 1f);
            BuildPart(root.transform, MarkerName, PrimitiveType.Cube, AssetPaths.FruitMarkerMaterial, MarkerPosition, MarkerSize);
            WireHalves(fruit);
        }

        // What a cut leaves behind. The halves exist once Day 4's setup has run, and this is skipped until then.
        private static void WireHalves(Fruit fruit)
        {
            var left = AssetDatabase.LoadAssetAtPath<Mesh>(AssetPaths.PlaceholderLeftMesh);
            var right = AssetDatabase.LoadAssetAtPath<Mesh>(AssetPaths.PlaceholderRightMesh);
            var flesh = AssetDatabase.LoadAssetAtPath<Material>(AssetPaths.FleshPlaceholderMaterial);
            if (left == null || right == null || flesh == null)
            {
                return;
            }

            AssetFactory.SetReference(fruit, "_leftHalfMesh", left);
            AssetFactory.SetReference(fruit, "_rightHalfMesh", right);
            AssetFactory.SetReference(fruit, "_skinMaterial", AssetFactory.LoadRequired<Material>(AssetPaths.FruitMaterial));
            AssetFactory.SetReference(fruit, "_fleshMaterial", flesh);
        }

        private static void BuildPart(
            Transform parent, string name, PrimitiveType shape, string materialPath, Vector3 position, float size)
        {
            Transform part = parent.Find(name);
            if (part == null)
            {
                part = new GameObject(name).transform;
                part.SetParent(parent, false);
                part.localPosition = position;
                part.localScale = Vector3.one * size;
            }

            MeshFilter filter = part.gameObject.GetOrAdd<MeshFilter>();
            if (filter.sharedMesh == null)
            {
                // Copy the built-in mesh without the collider that comes with the primitive.
                GameObject primitive = GameObject.CreatePrimitive(shape);
                filter.sharedMesh = primitive.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(primitive);
            }

            MeshRenderer renderer = part.gameObject.GetOrAdd<MeshRenderer>();
            renderer.sharedMaterial = AssetFactory.LoadRequired<Material>(materialPath);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
    }
}
