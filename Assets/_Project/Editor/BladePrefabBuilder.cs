using System.IO;
using SliceRush.Data;
using SliceRush.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SliceRush.EditorTools
{
    /// <summary>Creates the Blade prefab, or updates it in place and keeps anything added by hand.</summary>
    internal static class BladePrefabBuilder
    {
        private const string TrailName = "Trail";

        /// <summary>Builds the prefab. Its settings and material must exist.</summary>
        public static void Build()
        {
            bool exists = File.Exists(AssetPaths.BladePrefab);
            GameObject root = exists
                ? PrefabUtility.LoadPrefabContents(AssetPaths.BladePrefab)
                : new GameObject(Path.GetFileNameWithoutExtension(AssetPaths.BladePrefab));
            try
            {
                Configure(root, exists);
                Directory.CreateDirectory(Path.GetDirectoryName(AssetPaths.BladePrefab));
                PrefabUtility.SaveAsPrefabAsset(root, AssetPaths.BladePrefab, out bool saved);
                if (!saved)
                {
                    throw new IOException($"Could not save {AssetPaths.BladePrefab}");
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

            Debug.Log($"[Setup] Prefab ready: {AssetPaths.BladePrefab}");
        }

        private static void Configure(GameObject root, bool exists)
        {
            root.GetOrAdd<BladeInput>();
            Blade blade = root.GetOrAdd<Blade>();
            SetReference(blade, "_settings", AssetFactory.LoadRequired<BladeSettings>(AssetPaths.BladeSettings));

            BladeDebugDraw debugDraw = root.GetOrAdd<BladeDebugDraw>();
            if (!exists)
            {
                // Only the first time, so a later run doesn't undo someone's choice.
                debugDraw.enabled = false;
            }

            Transform trail = root.transform.Find(TrailName);
            if (trail == null)
            {
                trail = new GameObject(TrailName).transform;
                trail.SetParent(root.transform, false);
            }

            SetReference(trail.gameObject.GetOrAdd<BladeTrailRenderer>(), "_blade", blade);

            MeshRenderer renderer = trail.gameObject.GetOrAdd<MeshRenderer>();
            renderer.sharedMaterial = AssetFactory.LoadRequired<Material>(AssetPaths.BladeMaterial);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private static void SetReference(Component target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
