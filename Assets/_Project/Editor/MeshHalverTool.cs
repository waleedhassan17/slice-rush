using System.IO;
using UnityEditor;
using UnityEngine;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// The menu command and the helper that turn a whole fruit mesh into a left and a right half and save them as
    /// mesh assets. The cut face is the last submesh of each half.
    /// </summary>
    public static class MeshHalverTool
    {
        private const string MenuItemPath = "Slice Rush/Tools/Halve Selected Mesh";
        private const string LeftSuffix = "_Left";
        private const string RightSuffix = "_Right";

        /// <summary>The two saved halves.</summary>
        public readonly struct HalvedAssets
        {
            /// <summary>Creates the pair.</summary>
            public HalvedAssets(Mesh left, Mesh right, MeshHalves halves)
            {
                Left = left;
                Right = right;
                Halves = halves;
            }

            /// <summary>The half on the +Y side of the cut. With the swipe as the X axis, this is the half on its left.</summary>
            public Mesh Left { get; }

            /// <summary>The half on the -Y side.</summary>
            public Mesh Right { get; }

            /// <summary>Details of the cut, such as how many outlines it made.</summary>
            public MeshHalves Halves { get; }
        }

        /// <summary>
        /// Cuts the selected mesh, or the first mesh of the selected model, across its middle (the plane Y = 0), and
        /// saves the two halves next to it as <c>Name_Left</c> and <c>Name_Right</c>. Existing halves are replaced.
        /// </summary>
        [MenuItem(MenuItemPath)]
        public static void HalveSelection()
        {
            Mesh mesh = SelectedMesh();
            if (mesh == null)
            {
                Debug.LogWarning("[MeshHalver] Select a mesh, or a model that has one, in the Project window.");
                return;
            }

            string source = AssetDatabase.GetAssetPath(mesh);
            string folder = string.IsNullOrEmpty(source) ? "Assets" : Path.GetDirectoryName(source).Replace('\\', '/');
            HalvedAssets saved = HalveToAssets(mesh, Vector3.up, 0f, folder, mesh.name, overwrite: true);
            Debug.Log($"[MeshHalver] Saved {AssetDatabase.GetAssetPath(saved.Left)} and {AssetDatabase.GetAssetPath(saved.Right)}.");
        }

        [MenuItem(MenuItemPath, true)]
        private static bool CanHalveSelection()
        {
            return SelectedMesh() != null;
        }

        /// <summary>Cuts a mesh and saves both halves as assets.</summary>
        /// <param name="source">A closed, readable mesh.</param>
        /// <param name="planeNormal">The cut plane's direction. The left half is on this side.</param>
        /// <param name="planeDistance">Where the plane is along its normal.</param>
        /// <param name="folder">The asset folder to save into.</param>
        /// <param name="baseName">The halves are saved as this name with _Left and _Right added.</param>
        /// <param name="overwrite">Replace halves that already exist. When false they are kept as they are.</param>
        public static HalvedAssets HalveToAssets(
            Mesh source, Vector3 planeNormal, float planeDistance, string folder, string baseName, bool overwrite)
        {
            string leftPath = $"{folder}/{baseName}{LeftSuffix}.asset";
            string rightPath = $"{folder}/{baseName}{RightSuffix}.asset";
            if (!overwrite)
            {
                var existingLeft = AssetDatabase.LoadAssetAtPath<Mesh>(leftPath);
                var existingRight = AssetDatabase.LoadAssetAtPath<Mesh>(rightPath);
                if (existingLeft != null && existingRight != null)
                {
                    return new HalvedAssets(existingLeft, existingRight, null);
                }
            }

            MeshHalves halves = MeshHalver.Cut(source, planeNormal, planeDistance);
            if (halves.Positive == null || halves.Negative == null)
            {
                throw new System.InvalidOperationException($"The plane does not go through '{source.name}', so there are no two halves.");
            }

            if (halves.ProblemLoops > 0)
            {
                Debug.LogWarning($"[MeshHalver] '{source.name}' may not be a closed mesh: {halves.ProblemLoops} outline(s) of the cut could not be filled cleanly.");
            }

            Mesh left = Save(halves.Positive, leftPath, baseName + LeftSuffix);
            Mesh right = Save(halves.Negative, rightPath, baseName + RightSuffix);
            return new HalvedAssets(left, right, halves);
        }

        /// <summary>
        /// Saves a mesh as an asset. If one is already there, its contents are replaced and the asset keeps its identity,
        /// so prefabs that use it stay connected. The mesh is named after the file.
        /// </summary>
        public static Mesh SaveMeshAsset(Mesh mesh, string path)
        {
            return Save(mesh, path, Path.GetFileNameWithoutExtension(path));
        }

        // Keeps the asset's identity when it exists, so prefabs that use it stay connected.
        private static Mesh Save(Mesh mesh, string path, string name)
        {
            mesh.name = name;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                Debug.Log($"[Setup] Created {path}");
                return mesh;
            }

            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static Mesh SelectedMesh()
        {
            Object selected = Selection.activeObject;
            switch (selected)
            {
                case Mesh mesh:
                    return mesh;
                case GameObject gameObject:
                    if (gameObject.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null)
                    {
                        return filter.sharedMesh;
                    }

                    foreach (Object part in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(gameObject)))
                    {
                        if (part is Mesh found)
                        {
                            return found;
                        }
                    }

                    return null;
                default:
                    return null;
            }
        }
    }
}
