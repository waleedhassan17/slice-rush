using SliceRush.Data;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// One setup step per day of development. Each can be run from the "Slice Rush/Setup" menu or in
    /// batch mode with tools/setup-day, and is safe to run again: a second run changes nothing.
    /// </summary>
    public static class DaySetup
    {
        private const string MenuRoot = "Slice Rush/Setup/";

        /// <summary>Configures the project, then creates the shared assets and the Boot and Game scenes.</summary>
        [MenuItem(MenuRoot + "Day 1", priority = 1)]
        public static void RunDay1()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            ProjectConfigurator.Apply();
            TextMeshProSetup.ImportEssentials();

            AssetFactory.CreateAssetIfMissing<GameConfig>(AssetPaths.GameConfig);
            AssetFactory.CreateUnlitMaterialIfMissing(AssetPaths.BackgroundMaterial, SceneBuilder.BackgroundColor);
            AssetDatabase.SaveAssets();
            SceneBuilder.BuildAll();

            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Day 1 complete.");
        }

        /// <summary>Creates the Blade with its settings and material, and places it in the Game scene.</summary>
        [MenuItem(MenuRoot + "Day 2", priority = 2)]
        public static void RunDay2()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            AssetFactory.CreateAssetIfMissing<BladeSettings>(AssetPaths.BladeSettings);
            AssetFactory.CreateMaterialIfMissing(AssetPaths.BladeMaterial, AssetPaths.BladeShader);
            AssetDatabase.SaveAssets();
            BladePrefabBuilder.Build();
            SceneBuilder.PlaceInGameScene(AssetPaths.BladePrefab, "Gameplay");

            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Day 2 complete.");
        }

        /// <summary>
        /// Creates the launch and pool settings and the placeholder Fruit, and places the GameplaySystems
        /// object in the Game scene.
        /// </summary>
        [MenuItem(MenuRoot + "Day 3", priority = 3)]
        public static void RunDay3()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            AssetFactory.CreateAssetIfMissing<LaunchSettings>(AssetPaths.LaunchSettings);
            AssetFactory.CreateAssetIfMissing<TemporarySpawnerSettings>(AssetPaths.TemporarySpawnerSettings);
            AssetFactory.CreateAssetIfMissing<PoolConfig>(AssetPaths.PoolConfig);
            FruitPrefabBuilder.CreateMaterials();
            AssetDatabase.SaveAssets();

            FruitPrefabBuilder.Build();
            GameplaySystemsBuilder.EnsureFruitPoolEntry();
            AssetDatabase.SaveAssets();
            GameplaySystemsBuilder.BuildInGameScene();

            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Day 3 complete.");
        }

        /// <summary>
        /// Makes cutting work: the settings, the juice, the two halves of the placeholder fruit, the FruitHalf and
        /// JuiceBurst prefabs and their pools, and the slice detector and juice system in the Game scene.
        /// </summary>
        [MenuItem(MenuRoot + "Day 4", priority = 4)]
        public static void RunDay4()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            SliceBuilder.CreateAssets();
            AssetDatabase.SaveAssets();

            FruitPrefabBuilder.Build();
            GameplaySystemsBuilder.EnsureSlicingPoolEntries();
            AssetDatabase.SaveAssets();
            GameplaySystemsBuilder.BuildSlicingInGameScene();

            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Day 4 complete.");
        }

        /// <summary>
        /// Makes every fruit data driven: the splatter sprites and prefab, the eight fruit (models, flesh, materials and
        /// data), the catalog, the one generic Fruit prefab, and the catalog and splatter system in the Game scene.
        /// </summary>
        [MenuItem(MenuRoot + "Day 5", priority = 5)]
        public static void RunDay5()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            // The first Day 3 prefab had a green marker block, and its material is no longer used by anything.
            if (AssetDatabase.LoadAssetAtPath<Material>(AssetPaths.FruitMarkerMaterial) != null)
            {
                AssetDatabase.DeleteAsset(AssetPaths.FruitMarkerMaterial);
            }

            SplatterBuilder.CreateAssets();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var fruits = FruitFactory.Run(FruitFactoryPaths.Project, SplatterBuilder.LoadSprites());
            FruitCatalog catalog = FruitCatalogBuilder.Build(AssetPaths.FruitCatalog, fruits);
            AssetDatabase.SaveAssets();

            string report = FruitCatalogEditor.Describe(catalog, out bool valid);
            if (!valid)
            {
                throw new System.InvalidOperationException("The fruit catalog is not valid after setup. " + report);
            }

            Debug.Log("[Setup] " + report);

            FruitPrefabBuilder.CreateMaterials();
            FruitPrefabBuilder.Build();
            GameplaySystemsBuilder.EnsureVarietyPoolEntries();
            AssetDatabase.SaveAssets();
            GameplaySystemsBuilder.BuildVarietyInGameScene();

            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Day 5 complete.");
        }

        /// <summary>
        /// Makes Survival mode: the rules, the seed-pod bomb, the puddle and explosion prefabs and their pools, and in the
        /// Game scene the run controller, the Freshness meter and its HUD, the blast, the shockwave ring, the camera shake,
        /// the sepia overlay and the lane that lets the blade cut bombs.
        /// </summary>
        [MenuItem(MenuRoot + "Day 6", priority = 6)]
        public static void RunDay6()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            SurvivalBuilder.CreateAssets();
            FruitData bomb = BombBuilder.CreateAssets();
            BombBuilder.BuildPrefab();
            AssetDatabase.SaveAssets();

            var problems = new System.Collections.Generic.List<string>();
            bomb.CollectProblems(problems, "The bomb");
            if (problems.Count > 0)
            {
                throw new System.InvalidOperationException("The bomb data is not valid after setup: " + string.Join("; ", problems));
            }

            SurvivalBuilder.EnsurePoolEntries();
            AssetDatabase.SaveAssets();
            SurvivalBuilder.BuildInGameScene();

            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Day 6 complete.");
        }

        /// <summary>
        /// Makes the first playable: the score, the main menu, HUD with the Freshness leaf, game over screen and debug
        /// overlay in the Game scene, the event system for the buttons, and the mobile settings for Android.
        /// </summary>
        [MenuItem(MenuRoot + "Day 7", priority = 7)]
        public static void RunDay7()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            UiBuilder.CreateArt();
            UiBuilder.BuildPrefabs();
            AssetDatabase.SaveAssets();
            UiBuilder.BuildInGameScene();
            MobileConfigurator.Apply();

            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Day 7 complete.");
        }

        /// <summary>
        /// Makes scoring depth: the scoring numbers, the five popup styles, the Clean Cut glint, the popup and glint
        /// prefabs and their pools, and in the Game scene the popup and shine systems, the streak gauge on the HUD, the
        /// pause screen and the score breakdown on the Game Over card. Runs the Day 7 interface step too, because the
        /// gauge, the pause screen and the breakdown are part of the interface and a Day 7 run must not undo them.
        /// </summary>
        [MenuItem(MenuRoot + "Day 8", priority = 8)]
        public static void RunDay8()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            ScoringBuilder.CreateAssets();
            ScoringBuilder.EnsurePoolEntries();
            AssetDatabase.SaveAssets();

            UiBuilder.CreateArt();
            UiBuilder.BuildPrefabs();
            AssetDatabase.SaveAssets();
            UiBuilder.BuildInGameScene();
            ScoringBuilder.BuildInGameScene();

            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Day 8 complete.");
        }
    }
}
