using System;
using System.Collections.Generic;
using SliceRush.Gameplay;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// The settings that keep the game fast on a phone: the cheap URP asset, a background that batches by itself, GPU
    /// instancing on the fruit materials, ASTC textures and the Android player options a game wants. Safe to run again.
    /// </summary>
    internal static class MobileConfigurator
    {
        private const string BackgroundName = "Background";

        // The folders whose materials are the fruit and the bomb. Every material in them gets instancing.
        private static readonly string[] InstancedFolders =
        {
            AssetPaths.FruitArt,
            AssetPaths.BombFolder
        };

        private static readonly string[] InstancedMaterials =
        {
            AssetPaths.FruitMaterial,
            AssetPaths.FleshPlaceholderMaterial
        };

        /// <summary>Applies every mobile setting.</summary>
        public static void Apply()
        {
            // MSAA 2x, no HDR, no depth or opaque texture, no shadows, SRP Batcher on.
            ProjectConfigurator.ConfigurePipeline();
            ConfigureAndroid();
            int instanced = EnableInstancing();
            MarkBackgroundStatic();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Setup] Mobile settings applied: ASTC, IL2CPP release, instancing on {instanced} materials.");
        }

        /// <summary>Lists every material that is part of the fruit or the bomb.</summary>
        public static List<string> FindInstancedMaterialPaths()
        {
            var paths = new List<string>(InstancedMaterials);
            foreach (string guid in AssetDatabase.FindAssets("t:Material", InstancedFolders))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!paths.Contains(path))
                {
                    paths.Add(path);
                }
            }

            return paths;
        }

        private static void ConfigureAndroid()
        {
            NamedBuildTarget android = NamedBuildTarget.Android;

            // ASTC is on every phone that can run the game's minimum Android and compresses best for its size.
            PlayerSettings.Android.textureCompressionFormats = new[] { TextureCompressionFormat.ASTC };
            PlayerSettings.Android.optimizedFramePacing = true;

            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCompilerConfiguration(android, Il2CppCompilerConfiguration.Release);
            PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Medium);
            PlayerSettings.gcIncremental = true;
        }

        private static int EnableInstancing()
        {
            int count = 0;
            foreach (string path in FindInstancedMaterialPaths())
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    continue;
                }

                count++;
                if (!material.enableInstancing)
                {
                    material.enableInstancing = true;
                    EditorUtility.SetDirty(material);
                }
            }

            return count;
        }

        // The backdrop never moves, so Unity can merge it with anything else static into one draw.
        private static void MarkBackgroundStatic()
        {
            Scene scene = SceneBuilder.OpenOrCreate(AssetPaths.GameScene);
            GameObject background = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == BackgroundName)
                {
                    background = root;
                    break;
                }
            }

            if (background == null)
            {
                throw new InvalidOperationException("The Game scene has no Background. Run Day 1 setup first.");
            }

            StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(background);
            if ((flags & StaticEditorFlags.BatchingStatic) == 0)
            {
                GameObjectUtility.SetStaticEditorFlags(background, flags | StaticEditorFlags.BatchingStatic);
                SceneBuilder.Save(scene, AssetPaths.GameScene);
            }
        }
    }
}
