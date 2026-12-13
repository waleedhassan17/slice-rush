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
    }
}
