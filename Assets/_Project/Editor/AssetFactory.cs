using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SliceRush.EditorTools
{
    /// <summary>Creates assets that are missing and leaves existing ones as they are.</summary>
    internal static class AssetFactory
    {
        private const string UnlitShader = "Universal Render Pipeline/Unlit";
        private const string BaseMap = "_BaseMap";
        private const string LitShader = "Universal Render Pipeline/Lit";
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
        private static readonly int Metallic = Shader.PropertyToID("_Metallic");

        /// <summary>Creates a ScriptableObject asset with its default values, unless it exists.</summary>
        public static void CreateAssetIfMissing<T>(string path) where T : ScriptableObject
        {
            if (!File.Exists(path))
            {
                Create(ScriptableObject.CreateInstance<T>(), path);
            }
        }

        /// <summary>
        /// Creates a ScriptableObject asset, unless it exists. <paramref name="configure"/> sets its values through a
        /// serialized object before it is saved, so the file is the same on the first run and on every run after it, and
        /// values changed by hand later are kept.
        /// </summary>
        public static void CreateAssetIfMissing<T>(string path, Action<SerializedObject> configure) where T : ScriptableObject
        {
            if (File.Exists(path))
            {
                return;
            }

            T asset = ScriptableObject.CreateInstance<T>();
            var serialized = new SerializedObject(asset);
            configure(serialized);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Create(asset, path);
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

        /// <summary>Creates a lit, non-metallic material of one colour, unless it exists.</summary>
        public static void CreateLitMaterialIfMissing(string path, Color color, float smoothness)
        {
            if (File.Exists(path))
            {
                return;
            }

            Shader shader = Shader.Find(LitShader);
            if (shader == null)
            {
                throw new FileNotFoundException($"Shader '{LitShader}' was not found. Is URP installed?");
            }

            var material = new Material(shader);
            material.SetColor(BaseColor, color);
            material.SetFloat(Smoothness, smoothness);
            material.SetFloat(Metallic, 0f);
            Create(material, path);
        }

        /// <summary>
        /// Creates a lit, non-metallic material that shows a picture, unless it exists. The picture is set before the
        /// material is saved, so the file is the same on the first run and on every run after it.
        /// </summary>
        public static void CreateTexturedLitMaterialIfMissing(string path, Texture2D picture, float smoothness)
        {
            if (File.Exists(path))
            {
                return;
            }

            Shader shader = Shader.Find(LitShader);
            if (shader == null)
            {
                throw new FileNotFoundException($"Shader '{LitShader}' was not found. Is URP installed?");
            }

            var material = new Material(shader);
            material.SetColor(BaseColor, Color.white);
            material.SetTexture(BaseMap, picture);
            material.SetFloat(Smoothness, smoothness);
            material.SetFloat(Metallic, 0f);
            Create(material, path);
        }

        /// <summary>Points an object reference field of a component or asset at something, by the field's name.</summary>
        public static void SetReference(UnityEngine.Object target, string field, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field)
                ?? throw new System.ArgumentException($"{target.GetType().Name} has no serialized field '{field}'.");
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Points an array of object references on a component or asset at some objects, by the field's name.
        /// </summary>
        public static void SetReferences(UnityEngine.Object target, string field, UnityEngine.Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field)
                ?? throw new ArgumentException($"{target.GetType().Name} has no serialized field '{field}'.");
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Creates a material with a shader's default values, unless it exists. <paramref name="configure"/>
        /// runs only when the material is made, so values changed by hand later are kept.
        /// </summary>
        public static void CreateMaterialIfMissing(string path, string shaderPath, Action<Material> configure = null)
        {
            if (!File.Exists(path))
            {
                var material = new Material(LoadRequired<Shader>(shaderPath));
                configure?.Invoke(material);
                Create(material, path);
            }
        }

        /// <summary>Loads an asset, or throws if it doesn't exist.</summary>
        public static T LoadRequired<T>(string path) where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new FileNotFoundException("A setup asset is missing.", path);
        }

        private static void Create(UnityEngine.Object asset, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.CreateAsset(asset, path);
            Debug.Log($"[Setup] Created {path}");
        }
    }
}
