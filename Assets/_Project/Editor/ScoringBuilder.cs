using System;
using System.IO;
using SliceRush.Data;
using SliceRush.Gameplay;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Makes what scoring depth needs apart from the interface: the scoring numbers, the five popup styles, the glint
    /// picture, the popup and glint prefabs and their pools, and in the Game scene the popup and shine systems and the wiring of
    /// the score to the clock, the blade and its numbers. The streak gauge, the pause panel and the score breakdown are
    /// made by <c>UiBuilder</c>. Safe to run again: assets that exist are kept, so numbers changed by hand stay.
    /// </summary>
    internal static class ScoringBuilder
    {
        // Popups on screen at once. A big chain with Clean Cuts shows about a dozen, and the layout has room for them.
        private const int PopupPrewarm = 12;
        private const int PopupMax = 12;

        // Glints on screen at once: one for each Clean Cut, and a chain of them is short.
        private const int ShinePrewarm = 8;
        private const int ShineMax = 8;

        // Draws over the halves and the other popups' glints.
        private const int PopupSortingOrder = 70;

        private const string SystemsRootName = "Systems";
        private const string GameplaySystemsName = "GameplaySystems";
        private const string SurvivalName = "Survival";
        private const string ScoringName = "Scoring";
        private const string CameraName = "Main Camera";

        /// <summary>Makes the scoring numbers, the popup styles, the glint picture and the two prefabs, unless they exist.</summary>
        public static void CreateAssets()
        {
            AssetFactory.CreateAssetIfMissing<ScoringConfig>(AssetPaths.ScoringConfig);

            Directory.CreateDirectory(AssetPaths.PopupStyleFolder);
            CreateStyle(AssetPaths.PopupStylePoints, Color.white, new Color(1f, 0.93f, 0.55f), 5f, 0.3f, 0.18f, 0.8f, 0.85f);
            CreateStyle(AssetPaths.PopupStyleCleanCut, new Color(0.72f, 1f, 0.96f), new Color(0.2f, 0.88f, 0.78f), 4.2f, 0.4f, 0.2f, 0.9f, 1f);
            CreateStyle(AssetPaths.PopupStylePerfectEdge, new Color(1f, 0.95f, 0.5f), new Color(1f, 0.55f, 0.15f), 5.4f, 0.5f, 0.22f, 1f, 1.2f);
            CreateStyle(AssetPaths.PopupStyleChain, new Color(0.86f, 1f, 0.56f), new Color(0.4f, 0.8f, 0.2f), 5.6f, 0.45f, 0.22f, 1f, 1.3f);
            CreateStyle(AssetPaths.PopupStyleStreak, new Color(1f, 0.9f, 0.6f), new Color(1f, 0.65f, 0.2f), 6f, 0.5f, 0.24f, 0.6f, 1.5f);

            Directory.CreateDirectory(AssetPaths.ScoringArtFolder);
            ProceduralTextures.EnsurePng(
                AssetPaths.GlintSprite, ScoringTextureGenerator.GlintSize, ScoringTextureGenerator.GlintSize,
                ScoringTextureGenerator.Glint, ProceduralTextures.Kind.Sprite, ScoringTextureGenerator.GlintSize);
            AssetDatabase.SaveAssets();

            BuildPopupPrefab();
            BuildShinePrefab();
        }

        /// <summary>Makes sure the pool config lists the popup and the glint.</summary>
        public static void EnsurePoolEntries()
        {
            GameplaySystemsBuilder.EnsurePoolEntry(AssetPaths.PopupPrefab, PopupPrewarm, PopupMax);
            GameplaySystemsBuilder.EnsurePoolEntry(AssetPaths.CleanCutShinePrefab, ShinePrewarm, ShineMax);
        }

        /// <summary>
        /// Adds the popup and shine systems to the Game scene and gives the score its numbers, the clock and the blade.
        /// </summary>
        public static void BuildInGameScene()
        {
            Scene scene = SceneBuilder.OpenOrCreate(AssetPaths.GameScene);

            // Assets are loaded only now that the scene is open. Opening a scene unloads assets nothing uses yet.
            var config = AssetFactory.LoadRequired<ScoringConfig>(AssetPaths.ScoringConfig);
            var popupPrefab = AssetFactory.LoadRequired<GameObject>(AssetPaths.PopupPrefab).GetComponent<Popup>();
            var shinePrefab = AssetFactory.LoadRequired<GameObject>(AssetPaths.CleanCutShinePrefab).GetComponent<CleanCutShine>();
            var pointsStyle = AssetFactory.LoadRequired<PopupStyle>(AssetPaths.PopupStylePoints);
            var cleanStyle = AssetFactory.LoadRequired<PopupStyle>(AssetPaths.PopupStyleCleanCut);
            var perfectStyle = AssetFactory.LoadRequired<PopupStyle>(AssetPaths.PopupStylePerfectEdge);
            var chainStyle = AssetFactory.LoadRequired<PopupStyle>(AssetPaths.PopupStyleChain);
            var streakStyle = AssetFactory.LoadRequired<PopupStyle>(AssetPaths.PopupStyleStreak);

            Transform systemsRoot = SceneBuilder.FindOrCreateRoot(scene, SystemsRootName, out _).transform;
            GameObject cameraObject = SceneBuilder.FindOrCreateRoot(scene, CameraName, out _);
            Transform systems = systemsRoot.Find(GameplaySystemsName)
                ?? throw new InvalidOperationException("The Game scene has no GameplaySystems object. Run Day 3 setup first.");
            Transform survival = systemsRoot.Find(SurvivalName)
                ?? throw new InvalidOperationException("The Game scene has no Survival object. Run Day 6 setup first.");

            PoolRegistry registry = systems.GetComponent<PoolRegistry>();
            GameplayClock clock = systems.GetComponent<GameplayClock>();
            CameraBounds bounds = cameraObject.GetComponent<CameraBounds>();
            RunController run = survival.GetComponent<RunController>();
            ScorePresenter score = survival.GetComponent<ScorePresenter>()
                ?? throw new InvalidOperationException("The Game scene has no score. Run Day 7 setup first.");
            Blade blade = UnityEngine.Object.FindAnyObjectByType<Blade>(FindObjectsInactive.Include)
                ?? throw new InvalidOperationException("The Game scene has no blade. Run Day 2 setup first.");

            AssetFactory.SetReference(score, "_config", config);
            AssetFactory.SetReference(score, "_clock", clock);
            AssetFactory.SetReference(score, "_blade", blade);
            AssetFactory.SetReference(run, "_blade", blade);

            GameObject scoring = PrefabAssets.FindOrCreateChild(systemsRoot, ScoringName, out _).gameObject;
            PopupSystem popups = scoring.GetOrAdd<PopupSystem>();
            AssetFactory.SetReference(popups, "_pools", registry);
            AssetFactory.SetReference(popups, "_prefab", popupPrefab);
            AssetFactory.SetReference(popups, "_bounds", bounds);
            AssetFactory.SetReference(popups, "_run", run);
            AssetFactory.SetReference(popups, "_points", pointsStyle);
            AssetFactory.SetReference(popups, "_cleanCut", cleanStyle);
            AssetFactory.SetReference(popups, "_perfectEdge", perfectStyle);
            AssetFactory.SetReference(popups, "_chain", chainStyle);
            AssetFactory.SetReference(popups, "_streak", streakStyle);

            CleanCutShineSystem shine = scoring.GetOrAdd<CleanCutShineSystem>();
            AssetFactory.SetReference(shine, "_pools", registry);
            AssetFactory.SetReference(shine, "_prefab", shinePrefab);
            AssetFactory.SetReference(shine, "_clock", clock);

            SceneBuilder.Save(scene, AssetPaths.GameScene);
        }

        private static void CreateStyle(
            string path, Color top, Color bottom, float fontSize, float punch, float punchSeconds, float rise, float lifetime)
        {
            AssetFactory.CreateAssetIfMissing<PopupStyle>(path, serialized =>
            {
                serialized.FindProperty("_topColor").colorValue = top;
                serialized.FindProperty("_bottomColor").colorValue = bottom;
                serialized.FindProperty("_fontSize").floatValue = fontSize;
                serialized.FindProperty("_punchScale").floatValue = punch;
                serialized.FindProperty("_punchSeconds").floatValue = punchSeconds;
                serialized.FindProperty("_riseDistance").floatValue = rise;
                serialized.FindProperty("_lifetime").floatValue = lifetime;
            });
        }

        // A TextMeshPro text in the world with the Popup component on it.
        private static void BuildPopupPrefab()
        {
            PrefabAssets.Build(AssetPaths.PopupPrefab, (root, _) =>
            {
                TextMeshPro text = root.GetOrAdd<TextMeshPro>();
                text.font = TMP_Settings.defaultFontAsset
                    ?? throw new InvalidOperationException("TextMeshPro has no default font. Run Day 1 setup first.");
                text.text = "+1";
                text.fontSize = 5f;
                text.alignment = TextAlignmentOptions.Center;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.overflowMode = TextOverflowModes.Overflow;
                text.enableVertexGradient = true;
                text.richText = false;
                text.sortingOrder = PopupSortingOrder;
                Popup popup = root.GetOrAdd<Popup>();
                AssetFactory.SetReference(popup, "_text", text);
            });
        }

        // A sprite with the glint on it and the CleanCutShine component.
        private static void BuildShinePrefab()
        {
            PrefabAssets.Build(AssetPaths.CleanCutShinePrefab, (root, _) =>
            {
                SpriteRenderer renderer = root.GetOrAdd<SpriteRenderer>();
                renderer.sprite = ProceduralTextures.LoadSprite(AssetPaths.GlintSprite);
                renderer.color = Color.white;
                CleanCutShine shine = root.GetOrAdd<CleanCutShine>();
                AssetFactory.SetReference(shine, "_renderer", renderer);
            });
        }
    }
}
