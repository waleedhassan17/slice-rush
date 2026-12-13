using System.IO;
using UnityEditor;
using UnityEngine;

namespace SliceRush.EditorTools
{
    /// <summary>Creates assets that are missing and leaves existing ones as they are.</summary>
    internal static class AssetFactory
    {
        private const string UnlitShader = "Universal Render Pipeline/Unlit";
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        /// <summary>Creates a ScriptableObject asset with its default values, unless it exists.</summary>
        public static void CreateAssetIfMissing<T>(string path) where T : ScriptableObject
        {
            if (!File.Exists(path))
            {
                Create(ScriptableObject.CreateInstance<T>(), path);
            }
        }

        /// <summary>Creates a flat-coloured material, unless it exists.</summary>
        public static void CreateUnlitMaterialIfMissing(string path, Color color)
        {
            if (File.Exists(path))
            {
                return;
            }

            Shader shader = Shader.Find(UnlitShader);
            if (shader == null)
            {
                throw new FileNotFoundException($"Shader '{UnlitShader}' was not found. Is URP installed?");
            }

            var material = new Material(shader);
            material.SetColor(BaseColor, color);
            Create(material, path);
        }

        /// <summary>Creates a material with a shader's default values, unless it exists.</summary>
        public static void CreateMaterialIfMissing(string path, string shaderPath)
        {
            if (!File.Exists(path))
            {
                Create(new Material(LoadRequired<Shader>(shaderPath)), path);
            }
        }

        /// <summary>Loads an asset, or throws if it doesn't exist.</summary>
        public static T LoadRequired<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new FileNotFoundException("A setup asset is missing.", path);
        }

        private static void Create(Object asset, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.CreateAsset(asset, path);
            Debug.Log($"[Setup] Created {path}");
        }
    }
}
