using SliceRush.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Creates the one Fruit prefab, or updates it in place and keeps anything added by hand. It is a plain orange sphere, which
    /// is what a fruit looks like until it is given a <c>FruitData</c>: every launch replaces its mesh, its material
    /// and its size. It has no collider and no Rigidbody, because the game does its own physics and cutting.
    /// </summary>
    internal static class FruitPrefabBuilder
    {
        /// <summary>The colour of the sphere a fruit shows before it is set up.</summary>
        public static readonly Color FruitColor = new Color(1f, 0.52f, 0.1f);

        private const string VisualName = "Visual";

        // The Day 3 prefab had a small green block on the sphere to show its spin. Real fruit don't need it.
        private const string RetiredMarkerName = "Marker";
        private const float FruitSmoothness = 0.45f;

        /// <summary>Creates the material of the plain sphere, unless it exists.</summary>
        public static void CreateMaterials()
        {
            AssetFactory.CreateLitMaterialIfMissing(AssetPaths.FruitMaterial, FruitColor, FruitSmoothness);
        }

        /// <summary>Builds the prefab. The material must exist.</summary>
        public static void Build()
        {
            PrefabAssets.Build(AssetPaths.FruitPrefab, (root, _) => Configure(root));
        }

        private static void Configure(GameObject root)
        {
            Fruit fruit = root.GetOrAdd<Fruit>();

            Transform retired = root.transform.Find(RetiredMarkerName);
            if (retired != null)
            {
                Object.DestroyImmediate(retired.gameObject);
            }

            Transform visual = PrefabAssets.FindOrCreateChild(root.transform, VisualName, out _);
            MeshFilter filter = visual.gameObject.GetOrAdd<MeshFilter>();
            if (filter.sharedMesh == null)
            {
                // Copy the built-in mesh without the collider that comes with the primitive.
                GameObject primitive = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                filter.sharedMesh = primitive.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(primitive);
            }

            MeshRenderer renderer = visual.gameObject.GetOrAdd<MeshRenderer>();
            if (renderer.sharedMaterial == null)
            {
                renderer.sharedMaterial = AssetFactory.LoadRequired<Material>(AssetPaths.FruitMaterial);
            }

            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

            AssetFactory.SetReference(fruit, "_filter", filter);
            AssetFactory.SetReference(fruit, "_renderer", renderer);
        }
    }
}
