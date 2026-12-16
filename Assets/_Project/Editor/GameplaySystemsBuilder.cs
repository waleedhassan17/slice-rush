using SliceRush.Data;
using SliceRush.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Sets up the pool configuration and the GameplaySystems object in the Game scene: the pool registry,
    /// the gameplay clock, the temporary spawner and the launch debug view, wired to each other and to their
    /// settings. Safe to run again: it keeps values that were changed by hand.
    /// </summary>
    internal static class GameplaySystemsBuilder
    {
        // Enough fruit in the air at once at the default spawn rate and gravity, with room to spare.
        private const int FruitPrewarm = 24;
        private const int FruitMax = 48;

        private const string SystemsRootName = "Systems";
        private const string PoolsRootName = "Pools";
        private const string GameplaySystemsName = "GameplaySystems";
        private const string CameraName = "Main Camera";

        /// <summary>Makes sure the pool config lists the fruit prefab. An entry that is already there is left as it is.</summary>
        public static void EnsureFruitPoolEntry()
        {
            var prefab = AssetFactory.LoadRequired<GameObject>(AssetPaths.FruitPrefab);
            var config = AssetFactory.LoadRequired<PoolConfig>(AssetPaths.PoolConfig);
            if (config.TryGetEntry(prefab, out _))
            {
                return;
            }

            var serialized = new SerializedObject(config);
            SerializedProperty entries = serialized.FindProperty("_entries");
            entries.arraySize++;
            SerializedProperty entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
            entry.FindPropertyRelative("_prefab").objectReferenceValue = prefab;
            entry.FindPropertyRelative("_prewarm").intValue = FruitPrewarm;
            entry.FindPropertyRelative("_max").intValue = FruitMax;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
            Debug.Log($"[Setup] Added {prefab.name} to {AssetPaths.PoolConfig}");
        }

        /// <summary>Adds or updates the GameplaySystems object in the Game scene.</summary>
        public static void BuildInGameScene()
        {
            Scene scene = SceneBuilder.OpenOrCreate(AssetPaths.GameScene);

            // Assets are loaded only now that the scene is open. Opening a scene unloads assets nothing uses yet.
            var launchSettings = AssetFactory.LoadRequired<LaunchSettings>(AssetPaths.LaunchSettings);
            var spawnerSettings = AssetFactory.LoadRequired<TemporarySpawnerSettings>(AssetPaths.TemporarySpawnerSettings);
            var poolConfig = AssetFactory.LoadRequired<PoolConfig>(AssetPaths.PoolConfig);
            var fruitPrefab = AssetFactory.LoadRequired<GameObject>(AssetPaths.FruitPrefab).GetComponent<Fruit>();

            Transform systemsRoot = SceneBuilder.FindOrCreateRoot(scene, SystemsRootName, out _).transform;
            Transform poolsRoot = SceneBuilder.FindOrCreateRoot(scene, PoolsRootName, out _).transform;
            CameraBounds cameraBounds = SceneBuilder.FindOrCreateRoot(scene, CameraName, out _).GetComponent<CameraBounds>();
            if (cameraBounds == null)
            {
                throw new System.InvalidOperationException("The Game scene has no camera with CameraBounds. Run Day 1 setup first.");
            }

            GameObject systems = FindOrCreateChild(systemsRoot, GameplaySystemsName);

            PoolRegistry registry = systems.GetOrAdd<PoolRegistry>();
            AssetFactory.SetReference(registry, "_config", poolConfig);
            AssetFactory.SetReference(registry, "_poolsRoot", poolsRoot);

            GameplayClock clock = systems.GetOrAdd<GameplayClock>();

            TemporarySpawner spawner = systems.GetOrAdd<TemporarySpawner>();
            AssetFactory.SetReference(spawner, "_pools", registry);
            AssetFactory.SetReference(spawner, "_clock", clock);
            AssetFactory.SetReference(spawner, "_bounds", cameraBounds);
            AssetFactory.SetReference(spawner, "_launchSettings", launchSettings);
            AssetFactory.SetReference(spawner, "_settings", spawnerSettings);
            AssetFactory.SetReference(spawner, "_fruitPrefab", fruitPrefab);

            bool debugIsNew = !systems.TryGetComponent(out LaunchDebugDraw _);
            LaunchDebugDraw debugDraw = systems.GetOrAdd<LaunchDebugDraw>();
            AssetFactory.SetReference(debugDraw, "_cameraBounds", cameraBounds);
            AssetFactory.SetReference(debugDraw, "_launchSettings", launchSettings);
            AssetFactory.SetReference(debugDraw, "_clock", clock);
            if (debugIsNew)
            {
                // Only the first time, so a later run doesn't undo someone's choice.
                debugDraw.enabled = false;
            }

            SceneBuilder.Save(scene, AssetPaths.GameScene);
        }

        private static GameObject FindOrCreateChild(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null)
            {
                return child.gameObject;
            }

            var created = new GameObject(name);
            created.transform.SetParent(parent, false);
            return created;
        }
    }
}
