using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SliceRush.EditorTools
{
    /// <summary>Creates a prefab, or opens the one that exists, lets a method change it and saves it again.</summary>
    internal static class PrefabAssets
    {
        /// <summary>Builds or updates a prefab. Whatever was added to an existing prefab by hand is kept.</summary>
        /// <param name="path">The prefab's asset path.</param>
        /// <param name="configure">Gets the root, and whether the prefab existed before.</param>
        /// <param name="ui">True if the root is a user interface object, so it is made with a RectTransform.</param>
        public static void Build(string path, Action<GameObject, bool> configure, bool ui = false)
        {
            bool exists = File.Exists(path);
            GameObject root = exists
                ? PrefabUtility.LoadPrefabContents(path)
                : ui
                    ? new GameObject(Path.GetFileNameWithoutExtension(path), typeof(RectTransform))
                    : new GameObject(Path.GetFileNameWithoutExtension(path));
            try
            {
                configure(root, exists);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                if (!saved)
                {
                    throw new IOException($"Could not save {path}");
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
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }

            Debug.Log($"[Setup] Prefab ready: {path}");
        }

        /// <summary>Finds a child by name, or makes it. <paramref name="created"/> says which.</summary>
        public static Transform FindOrCreateChild(Transform parent, string name, out bool created)
        {
            Transform child = parent.Find(name);
            created = child == null;
            if (created)
            {
                child = new GameObject(name).transform;
                child.SetParent(parent, false);
            }

            return child;
        }
    }
}
