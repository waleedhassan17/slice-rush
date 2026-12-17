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

        // Enough halves for two per fruit cut at the busiest, which is a handful of fruit a second falling for 2 seconds.
        private const int HalfPrewarm = 24;
        private const int HalfMax = 96;

        // A burst lasts about a second, and one is played for each fruit cut.
        private const int JuicePrewarm = 8;
        private const int JuiceMax = 24;

        // The most splatters on the wall at once is the cap in SliceSettings. The pool must hold at least that many.
        private const int SplatterPrewarm = 24;
        private const int SplatterMax = 24;
        private const string BackgroundName = "Background";

        /// <summary>Makes sure the pool config lists the fruit prefab. An entry that is already there is left as it is.</summary>
        public static void EnsureFruitPoolEntry()
        {
            EnsurePoolEntry(AssetPaths.FruitPrefab, FruitPrewarm, FruitMax);
        }

        /// <summary>Makes sure the pool config lists the halves and the juice bursts.</summary>
        public static void EnsureSlicingPoolEntries()
        {
            EnsurePoolEntry(AssetPaths.FruitHalfPrefab, HalfPrewarm, HalfMax);
            EnsurePoolEntry(AssetPaths.JuiceBurstPrefab, JuicePrewarm, JuiceMax);
        }

        /// <summary>Makes sure the pool config lists the splatter prefab.</summary>
        public static void EnsureVarietyPoolEntries()
        {
            EnsurePoolEntry(AssetPaths.SplatterPrefab, SplatterPrewarm, SplatterMax);
        }

        /// <summary>Makes sure the pool config lists a prefab. An entry that is already there is left as it is.</summary>
        public static void EnsurePoolEntry(string prefabPath, int prewarm, int max)
        {
            var prefab = AssetFactory.LoadRequired<GameObject>(prefabPath);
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
            entry.FindPropertyRelative("_prewarm").intValue = prewarm;
            entry.FindPropertyRelative("_max").intValue = max;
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

        /// <summary>
        /// Adds the slice detector and the juice system to the GameplaySystems object, wired to the Blade, the
        /// spawner, the pools and their settings.
        /// </summary>
        public static void BuildSlicingInGameScene()
        {
            Scene scene = SceneBuilder.OpenOrCreate(AssetPaths.GameScene);

            var sliceSettings = AssetFactory.LoadRequired<SliceSettings>(AssetPaths.SliceSettings);
            var halfPrefab = AssetFactory.LoadRequired<GameObject>(AssetPaths.FruitHalfPrefab).GetComponent<FruitHalf>();
            var juicePrefab = AssetFactory.LoadRequired<GameObject>(AssetPaths.JuiceBurstPrefab).GetComponent<JuiceBurst>();

            Transform systemsRoot = SceneBuilder.FindOrCreateRoot(scene, SystemsRootName, out _).transform;
            Transform systems = systemsRoot.Find(GameplaySystemsName)
                ?? throw new System.InvalidOperationException("The Game scene has no GameplaySystems object. Run Day 3 setup first.");
            Blade blade = Object.FindAnyObjectByType<Blade>(FindObjectsInactive.Include)
                ?? throw new System.InvalidOperationException("The Game scene has no Blade. Run Day 2 setup first.");
            CameraBounds cameraBounds = SceneBuilder.FindOrCreateRoot(scene, CameraName, out _).GetComponent<CameraBounds>();

            PoolRegistry registry = systems.GetComponent<PoolRegistry>();
            GameplayClock clock = systems.GetComponent<GameplayClock>();
            TemporarySpawner spawner = systems.GetComponent<TemporarySpawner>();

            SliceDetector detector = systems.gameObject.GetOrAdd<SliceDetector>();
            AssetFactory.SetReference(detector, "_blade", blade);
            AssetFactory.SetReference(detector, "_pools", registry);
            AssetFactory.SetReference(detector, "_clock", clock);
            AssetFactory.SetReference(detector, "_bounds", cameraBounds);
            AssetFactory.SetReference(detector, "_settings", sliceSettings);
            AssetFactory.SetReference(detector, "_halfPrefab", halfPrefab);
            AssetFactory.SetReferences(detector, "_spawners", new Object[] { spawner });

            JuiceSystem juice = systems.gameObject.GetOrAdd<JuiceSystem>();
            AssetFactory.SetReference(juice, "_pools", registry);
            AssetFactory.SetReference(juice, "_burstPrefab", juicePrefab);
            AssetFactory.SetReference(juice, "_settings", sliceSettings);

            SceneBuilder.Save(scene, AssetPaths.GameScene);
        }

        /// <summary>
        /// Gives the spawner the fruit catalog and adds the splatter system to the GameplaySystems object, wired to the
        /// pools, the camera and the background it paints on.
        /// </summary>
        public static void BuildVarietyInGameScene()
        {
            Scene scene = SceneBuilder.OpenOrCreate(AssetPaths.GameScene);

            var catalog = AssetFactory.LoadRequired<FruitCatalog>(AssetPaths.FruitCatalog);
            var sliceSettings = AssetFactory.LoadRequired<SliceSettings>(AssetPaths.SliceSettings);
            var splatterPrefab = AssetFactory.LoadRequired<GameObject>(AssetPaths.SplatterPrefab).GetComponent<Splatter>();

            Transform systemsRoot = SceneBuilder.FindOrCreateRoot(scene, SystemsRootName, out _).transform;
            Transform systems = systemsRoot.Find(GameplaySystemsName)
                ?? throw new System.InvalidOperationException("The Game scene has no GameplaySystems object. Run Day 3 setup first.");
            Camera camera = SceneBuilder.FindOrCreateRoot(scene, CameraName, out _).GetComponent<Camera>();
            Transform background = SceneBuilder.FindOrCreateRoot(scene, BackgroundName, out _).transform;

            PoolRegistry registry = systems.GetComponent<PoolRegistry>();
            TemporarySpawner spawner = systems.GetComponent<TemporarySpawner>();
            AssetFactory.SetReference(spawner, "_catalog", catalog);

            SplatterSystem splatters = systems.gameObject.GetOrAdd<SplatterSystem>();
            AssetFactory.SetReference(splatters, "_pools", registry);
            AssetFactory.SetReference(splatters, "_prefab", splatterPrefab);
            AssetFactory.SetReference(splatters, "_settings", sliceSettings);
            AssetFactory.SetReference(splatters, "_camera", camera);
            AssetFactory.SetReference(splatters, "_background", background);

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
