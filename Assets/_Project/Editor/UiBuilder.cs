using System;
using System.IO;
using SliceRush.Gameplay;
using SliceRush.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Makes the user interface of the first playable: the leaf, badge and panel pictures, the main menu, HUD, game over
    /// and debug overlay prefabs, and in the Game scene the router, the score, the event system and the wiring between
    /// them and the run. Safe to run again: pictures that exist are kept, prefabs and the scene are brought up to date.
    /// </summary>
    internal static class UiBuilder
    {
        private const string SystemsRootName = "Systems";
        private const string UiRootName = "UI";
        private const string SurvivalName = "Survival";
        private const string HudCanvasName = "HUD";
        private const string SepiaName = "Sepia";
        private const string LegacyBarName = "FreshnessBar";
        private const string StreakName = "Streak";
        private const string EventSystemName = "EventSystem";
        private const string DebugName = "DebugOverlay";

        // The debug overlay is drawn over everything, the sepia overlay included.
        private const int DebugSortingOrder = 100;

        private static readonly Color White = Color.white;
        private static readonly Color Dim = new Color(1f, 1f, 1f, 0.72f);
        private static readonly Color Gold = new Color(1f, 0.86f, 0.42f, 1f);
        private static readonly Color Green = new Color(0.34f, 0.68f, 0.24f, 1f);
        private static readonly Color Blue = new Color(0.25f, 0.46f, 0.74f, 1f);

        /// <summary>Makes the pictures, unless they exist.</summary>
        public static void CreateArt()
        {
            Directory.CreateDirectory(AssetPaths.UiArtFolder);
            ProceduralTextures.EnsurePng(
                AssetPaths.LeafSprite, UiTextureGenerator.LeafSize.x, UiTextureGenerator.LeafSize.y,
                UiTextureGenerator.Leaf, ProceduralTextures.Kind.Sprite);
            ProceduralTextures.EnsurePng(
                AssetPaths.BadgeSprite, UiTextureGenerator.BadgeSize, UiTextureGenerator.BadgeSize,
                UiTextureGenerator.Badge, ProceduralTextures.Kind.Sprite);
            ProceduralTextures.EnsurePng(
                AssetPaths.PanelSprite, UiTextureGenerator.PanelSize, UiTextureGenerator.PanelSize,
                UiTextureGenerator.Panel, ProceduralTextures.Kind.Sprite);
            EnsureBorder(AssetPaths.PanelSprite, UiTextureGenerator.PanelCorner);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Makes the five prefabs, or brings them up to date.</summary>
        public static void BuildPrefabs()
        {
            Sprite leaf = ProceduralTextures.LoadSprite(AssetPaths.LeafSprite);
            Sprite badge = ProceduralTextures.LoadSprite(AssetPaths.BadgeSprite);
            Sprite panel = ProceduralTextures.LoadSprite(AssetPaths.PanelSprite);
            Directory.CreateDirectory(AssetPaths.UiPrefabFolder);

            PrefabAssets.Build(AssetPaths.HudPrefab, (root, _) => ConfigureHud(root, leaf, panel), ui: true);
            PrefabAssets.Build(AssetPaths.MainMenuPrefab, (root, _) => ConfigureMainMenu(root, panel), ui: true);
            PrefabAssets.Build(AssetPaths.GameOverPrefab, (root, _) => ConfigureGameOver(root, badge, panel), ui: true);
            PrefabAssets.Build(AssetPaths.PausePrefab, (root, _) => ConfigurePause(root, panel), ui: true);
            PrefabAssets.Build(AssetPaths.DebugOverlayPrefab, (root, _) => ConfigureDebug(root, panel), ui: true);
        }

        /// <summary>
        /// Puts the interface in the Game scene and wires it to the run: the four panels under the HUD canvas, the
        /// router, the score, the Freshness leaf, the streak gauge and the event system the buttons need.
        /// </summary>
        public static void BuildInGameScene()
        {
            Scene scene = SceneBuilder.OpenOrCreate(AssetPaths.GameScene);

            // Assets are loaded only now that the scene is open. Opening a scene unloads assets nothing uses yet.
            var hudPrefab = AssetFactory.LoadRequired<GameObject>(AssetPaths.HudPrefab);
            var menuPrefab = AssetFactory.LoadRequired<GameObject>(AssetPaths.MainMenuPrefab);
            var gameOverPrefab = AssetFactory.LoadRequired<GameObject>(AssetPaths.GameOverPrefab);
            var pausePrefab = AssetFactory.LoadRequired<GameObject>(AssetPaths.PausePrefab);
            var debugPrefab = AssetFactory.LoadRequired<GameObject>(AssetPaths.DebugOverlayPrefab);

            Transform systemsRoot = SceneBuilder.FindOrCreateRoot(scene, SystemsRootName, out _).transform;
            Transform uiRoot = SceneBuilder.FindOrCreateRoot(scene, UiRootName, out _).transform;
            Transform survival = systemsRoot.Find(SurvivalName)
                ?? throw new InvalidOperationException("The Game scene has no Survival object. Run Day 6 setup first.");
            Transform canvas = uiRoot.Find(HudCanvasName)
                ?? throw new InvalidOperationException("The Game scene has no HUD canvas. Run Day 6 setup first.");

            RunController run = survival.GetComponent<RunController>();
            FreshnessPresenter freshness = survival.GetComponent<FreshnessPresenter>();
            ScorePresenter score = survival.gameObject.GetOrAdd<ScorePresenter>();
            AssetFactory.SetReference(score, "_run", run);
            AssetFactory.SetReference(run, "_score", score);

            // Day 6's plain bar is replaced by the leaf.
            Transform legacyBar = canvas.Find(LegacyBarName);
            if (legacyBar != null)
            {
                UnityEngine.Object.DestroyImmediate(legacyBar.gameObject);
            }

            canvas.gameObject.GetOrAdd<GraphicRaycaster>();

            GameObject menu = Place(menuPrefab, canvas, 0);
            GameObject hud = Place(hudPrefab, canvas, 1);
            GameObject gameOver = Place(gameOverPrefab, canvas, 2);
            GameObject pause = Place(pausePrefab, canvas, 3);
            Transform sepia = canvas.Find(SepiaName);
            if (sepia != null)
            {
                sepia.SetAsLastSibling();
            }

            AssetFactory.SetReference(menu.GetComponent<MainMenuPanel>(), "_run", run);
            AssetFactory.SetReference(hud.GetComponent<HudView>(), "_run", run);
            AssetFactory.SetReference(gameOver.GetComponent<GameOverPanel>(), "_run", run);
            AssetFactory.SetReference(pause.GetComponent<PausePanel>(), "_run", run);
            AssetFactory.SetReference(hud.GetComponentInChildren<StreakGauge>(true), "_score", score);
            AssetFactory.SetReference(freshness, "_meter", hud.GetComponentInChildren<LeafMeter>(true));

            UIRouter router = canvas.gameObject.GetOrAdd<UIRouter>();
            AssetFactory.SetReference(router, "_run", run);
            AssetFactory.SetReference(router, "_mainMenu", menu);
            AssetFactory.SetReference(router, "_hud", hud);
            AssetFactory.SetReference(router, "_gameOver", gameOver);
            AssetFactory.SetReference(router, "_pause", pause);

            // How the scene is saved: the menu is the one on show. The router decides at run time.
            menu.SetActive(true);
            hud.SetActive(false);
            gameOver.SetActive(false);
            pause.SetActive(false);

            PlaceOnRoot(debugPrefab, uiRoot, DebugName);
            BuildEventSystem(systemsRoot);

            SceneBuilder.Save(scene, AssetPaths.GameScene);
        }

        private static void ConfigureHud(GameObject root, Sprite leaf, Sprite panel)
        {
            Stretch(root);
            HudView view = root.GetOrAdd<HudView>();
            RectTransform safe = SafeContainer(root.transform);

            RectTransform score = UiFactory.Child(safe, "Score");
            UiFactory.Place(score, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -20f), new Vector2(560f, 124f));
            TMP_Text scoreText = UiFactory.Text(score, "0", 108f, TextAlignmentOptions.Left, White, FontStyles.Bold);

            RectTransform bestCaption = UiFactory.Child(safe, "BestCaption");
            UiFactory.Place(bestCaption, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(54f, -148f), new Vector2(100f, 44f));
            UiFactory.Text(bestCaption, "BEST", 30f, TextAlignmentOptions.Left, Dim, FontStyles.Bold);

            RectTransform best = UiFactory.Child(safe, "Best");
            UiFactory.Place(best, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(150f, -148f), new Vector2(320f, 44f));
            TMP_Text bestText = UiFactory.Text(best, "0", 34f, TextAlignmentOptions.Left, Gold, FontStyles.Bold);

            RectTransform pause = UiFactory.Child(safe, "Pause");
            UiFactory.Place(pause, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -32f), new Vector2(96f, 96f));
            Button pauseButton = UiFactory.PushButton(pause, "II", 44f, panel, new Color(0f, 0f, 0f, 0.45f));
            pauseButton.interactable = true;

            // The meter: a leaf that leans as it empties, and the number on a dark pill under it.
            RectTransform meter = UiFactory.Child(safe, "FreshnessLeaf");
            UiFactory.Place(meter, new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(-224f, -28f), new Vector2(110f, 196f));
            LeafMeter leafMeter = meter.gameObject.GetOrAdd<LeafMeter>();

            RectTransform leafBody = UiFactory.Child(meter, "Leaf");
            UiFactory.Place(leafBody, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, -132f), new Vector2(110f, 132f));
            RectTransform back = UiFactory.Child(leafBody, "Back");
            UiFactory.Stretch(back);
            UiFactory.Picture(back, leaf, new Color(0f, 0f, 0f, 0.5f), false);
            RectTransform fill = UiFactory.Child(leafBody, "Fill");
            UiFactory.Stretch(fill);
            Image fillImage = UiFactory.Picture(fill, leaf, new Color(0.45f, 0.82f, 0.28f, 1f), false);
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Vertical;
            fillImage.fillOrigin = (int)Image.OriginVertical.Bottom;
            fillImage.fillAmount = 1f;

            RectTransform pill = UiFactory.Child(meter, "Pill");
            UiFactory.Place(pill, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(104f, 52f));
            UiFactory.Picture(pill, panel, new Color(0f, 0f, 0f, 0.55f), false, Image.Type.Sliced);
            RectTransform label = UiFactory.Child(pill, "Label");
            UiFactory.Stretch(label);
            TMP_Text number = UiFactory.Text(label, "100", 38f, TextAlignmentOptions.Center, White, FontStyles.Bold);

            AssetFactory.SetReference(leafMeter, "_root", meter);
            AssetFactory.SetReference(leafMeter, "_leaf", leafBody);
            AssetFactory.SetReference(leafMeter, "_fill", fillImage);
            AssetFactory.SetReference(leafMeter, "_label", number);

            ConfigureStreakGauge(safe, leaf);

            AssetFactory.SetReference(view, "_score", scoreText);
            AssetFactory.SetReference(view, "_best", bestText);
            AssetFactory.SetReference(view, "_pause", pauseButton);
        }

        // The No-Drop Streak: a small leaf that fills towards the next step, and the multiplier beside it. The part that
        // is hidden in a mode without a streak is a child, so the gauge itself keeps running and can show again.
        private static void ConfigureStreakGauge(RectTransform safe, Sprite leaf)
        {
            RectTransform gauge = UiFactory.Child(safe, StreakName);
            UiFactory.Place(gauge, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(54f, -204f), new Vector2(300f, 64f));
            StreakGauge view = gauge.gameObject.GetOrAdd<StreakGauge>();

            RectTransform body = UiFactory.Child(gauge, "Body");
            UiFactory.Stretch(body);

            RectTransform leafBody = UiFactory.Child(body, "Leaf");
            UiFactory.Place(leafBody, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(46f, 56f));
            RectTransform back = UiFactory.Child(leafBody, "Back");
            UiFactory.Stretch(back);
            UiFactory.Picture(back, leaf, new Color(0f, 0f, 0f, 0.5f), false);
            RectTransform fill = UiFactory.Child(leafBody, "Fill");
            UiFactory.Stretch(fill);
            Image fillImage = UiFactory.Picture(fill, leaf, new Color(0.55f, 0.8f, 0.3f, 1f), false);
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Vertical;
            fillImage.fillOrigin = (int)Image.OriginVertical.Bottom;
            fillImage.fillAmount = 0f;

            RectTransform label = UiFactory.Child(body, "Label");
            UiFactory.Place(label, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(60f, 0f), new Vector2(220f, 56f));
            TMP_Text text = UiFactory.Text(label, "x1", 44f, TextAlignmentOptions.Left, Gold, FontStyles.Bold);

            AssetFactory.SetReference(view, "_root", body.gameObject);
            AssetFactory.SetReference(view, "_fill", fillImage);
            AssetFactory.SetReference(view, "_label", text);
        }

        // A dim sheet over the frozen game, with a card: PAUSED, RESUME, MENU.
        private static void ConfigurePause(GameObject root, Sprite panel)
        {
            Stretch(root);
            PausePanel view = root.GetOrAdd<PausePanel>();
            Backdrop(root.transform, new Color(0.02f, 0.04f, 0.07f, 0.62f));
            RectTransform safe = SafeContainer(root.transform);

            RectTransform card = UiFactory.Child(safe, "Card");
            UiFactory.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700f, 600f));
            UiFactory.Picture(card, panel, new Color(0.09f, 0.14f, 0.21f, 0.96f), false, Image.Type.Sliced);

            TopText(card, "Title", "PAUSED", 96f, -44f, 120f, White);

            RectTransform resume = UiFactory.Child(card, "Resume");
            UiFactory.Place(resume, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 230f), new Vector2(520f, 130f));
            Button resumeButton = UiFactory.PushButton(resume, "RESUME", 54f, panel, Green);
            RectTransform menu = UiFactory.Child(card, "Menu");
            UiFactory.Place(menu, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 62f), new Vector2(520f, 130f));
            Button menuButton = UiFactory.PushButton(menu, "MENU", 54f, panel, Blue);

            AssetFactory.SetReference(view, "_resume", resumeButton);
            AssetFactory.SetReference(view, "_menu", menuButton);
        }

        private static void ConfigureMainMenu(GameObject root, Sprite panel)
        {
            Stretch(root);
            MainMenuPanel view = root.GetOrAdd<MainMenuPanel>();
            Backdrop(root.transform, new Color(0.03f, 0.07f, 0.12f, 0.62f));
            RectTransform safe = SafeContainer(root.transform);

            RectTransform title = UiFactory.Child(safe, "Title");
            UiFactory.Place(title, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 230f), new Vector2(1500f, 200f));
            UiFactory.Text(title, "SLICE RUSH", 156f, TextAlignmentOptions.Center, new Color(0.66f, 0.92f, 0.42f, 1f), FontStyles.Bold);

            RectTransform tagline = UiFactory.Child(safe, "Tagline");
            UiFactory.Place(tagline, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1200f, 60f));
            UiFactory.Text(tagline, "Slice the fruit. Spare the seed pods.", 40f, TextAlignmentOptions.Center, Dim);

            RectTransform play = UiFactory.Child(safe, "Play");
            UiFactory.Place(play, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(580f, 150f));
            Button playButton = UiFactory.PushButton(play, "PLAY SURVIVAL", 54f, panel, Green);

            RectTransform best = UiFactory.Child(safe, "Best");
            UiFactory.Place(best, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -200f), new Vector2(700f, 64f));
            TMP_Text bestText = UiFactory.Text(best, "BEST  0", 44f, TextAlignmentOptions.Center, Gold, FontStyles.Bold);

            AssetFactory.SetReference(view, "_play", playButton);
            AssetFactory.SetReference(view, "_best", bestText);
        }

        private static void ConfigureGameOver(GameObject root, Sprite badge, Sprite panel)
        {
            Stretch(root);
            GameOverPanel view = root.GetOrAdd<GameOverPanel>();
            Backdrop(root.transform, new Color(0.02f, 0.04f, 0.07f, 0.7f));
            RectTransform safe = SafeContainer(root.transform);

            RectTransform card = UiFactory.Child(safe, "Card");
            UiFactory.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 840f));
            UiFactory.Picture(card, panel, new Color(0.09f, 0.14f, 0.21f, 0.96f), false, Image.Type.Sliced);
            CanvasGroup group = card.gameObject.GetOrAdd<CanvasGroup>();

            TMP_Text title = TopText(card, "Title", "GAME OVER", 72f, -34f, 92f, new Color(1f, 0.6f, 0.42f, 1f));
            TMP_Text score = TopText(card, "Score", "0", 160f, -126f, 180f, White);
            TMP_Text best = TopText(card, "Best", "BEST 0", 40f, -308f, 56f, Dim);

            RectTransform stats = UiFactory.Child(card, "Stats");
            UiFactory.Place(stats, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-290f, -392f), new Vector2(480f, 200f));
            TMP_Text statsText = UiFactory.Text(stats, "Fruit sliced  0\nAccuracy  0%\nTime  0:00", 40f, TextAlignmentOptions.Center, White);
            statsText.lineSpacing = 8f;

            // Where the score came from, beside the stats: the names on the left, the points on the right.
            RectTransform breakdown = UiFactory.Child(card, "Breakdown");
            UiFactory.Place(breakdown, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(290f, -372f), new Vector2(500f, 240f));
            UiFactory.Picture(breakdown, panel, new Color(0f, 0f, 0f, 0.3f), false, Image.Type.Sliced);
            RectTransform breakdownLabels = UiFactory.Child(breakdown, "Labels");
            UiFactory.Stretch(breakdownLabels, 24f);
            TMP_Text breakdownLabelsText = UiFactory.Text(
                breakdownLabels, "Fruit\nSlice chains\nClean cuts\nStreak bonus", 34f, TextAlignmentOptions.TopLeft, Dim);
            breakdownLabelsText.lineSpacing = 8f;
            RectTransform breakdownValues = UiFactory.Child(breakdown, "Values");
            UiFactory.Stretch(breakdownValues, 24f);
            TMP_Text breakdownValuesText = UiFactory.Text(
                breakdownValues, "0\n0\n0\n0", 34f, TextAlignmentOptions.TopRight, White, FontStyles.Bold);
            breakdownValuesText.lineSpacing = 8f;

            RectTransform badgeRect = UiFactory.Child(card, "Badge");
            UiFactory.Place(badgeRect, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-70f, -60f), new Vector2(200f, 200f));
            badgeRect.localRotation = Quaternion.Euler(0f, 0f, -12f);
            UiFactory.Picture(badgeRect, badge, Gold, false);
            RectTransform badgeLabel = UiFactory.Child(badgeRect, "Label");
            UiFactory.Stretch(badgeLabel);
            TMP_Text badgeText = UiFactory.Text(badgeLabel, "NEW\nBEST", 40f, TextAlignmentOptions.Center, new Color(0.3f, 0.14f, 0f, 1f), FontStyles.Bold);
            badgeText.lineSpacing = -10f;
            badgeRect.gameObject.SetActive(false);

            RectTransform retry = UiFactory.Child(card, "Retry");
            UiFactory.Place(retry, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-215f, 44f), new Vector2(390f, 130f));
            Button retryButton = UiFactory.PushButton(retry, "RETRY", 54f, panel, Green);
            RectTransform menu = UiFactory.Child(card, "Menu");
            UiFactory.Place(menu, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(215f, 44f), new Vector2(390f, 130f));
            Button menuButton = UiFactory.PushButton(menu, "MENU", 54f, panel, Blue);

            AssetFactory.SetReference(view, "_card", card);
            AssetFactory.SetReference(view, "_cardGroup", group);
            AssetFactory.SetReference(view, "_title", title);
            AssetFactory.SetReference(view, "_score", score);
            AssetFactory.SetReference(view, "_best", best);
            AssetFactory.SetReference(view, "_badge", badgeRect);
            AssetFactory.SetReference(view, "_stats", statsText);
            AssetFactory.SetReference(view, "_breakdownLabels", breakdownLabelsText);
            AssetFactory.SetReference(view, "_breakdownValues", breakdownValuesText);
            AssetFactory.SetReference(view, "_retry", retryButton);
            AssetFactory.SetReference(view, "_menu", menuButton);
        }

        private static void ConfigureDebug(GameObject root, Sprite panel)
        {
            Stretch(root);
            Canvas canvas = root.GetOrAdd<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = DebugSortingOrder;
            CanvasScaler scaler = root.GetOrAdd<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            DebugOverlay overlay = root.GetOrAdd<DebugOverlay>();

            RectTransform safe = SafeContainer(root.transform);
            RectTransform box = UiFactory.Child(safe, "Panel");
            UiFactory.Place(box, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(860f, 56f));
            UiFactory.Picture(box, panel, new Color(0f, 0f, 0f, 0.66f), false, Image.Type.Sliced);
            RectTransform label = UiFactory.Child(box, "Label");
            UiFactory.Stretch(label, 6f);
            TMP_Text text = UiFactory.Text(label, "60 FPS", 30f, TextAlignmentOptions.Center, White);
            box.gameObject.SetActive(false);

            AssetFactory.SetReference(overlay, "_panel", box.gameObject);
            AssetFactory.SetReference(overlay, "_label", text);
        }

        private static TMP_Text TopText(RectTransform card, string name, string text, float size, float y, float height, Color color)
        {
            RectTransform rect = UiFactory.Child(card, name);
            UiFactory.Place(rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(820f, height));
            return UiFactory.Text(rect, text, size, TextAlignmentOptions.Center, color, FontStyles.Bold);
        }

        private static void Stretch(GameObject root)
        {
            UiFactory.Stretch((RectTransform)root.transform);
        }

        private static RectTransform SafeContainer(Transform parent)
        {
            RectTransform safe = UiFactory.Child(parent, "Safe");
            UiFactory.Stretch(safe);
            safe.gameObject.GetOrAdd<SafeAreaFitter>();
            return safe;
        }

        // A dim sheet over the whole screen, behind the panel's content. It lets touches through.
        private static void Backdrop(Transform parent, Color color)
        {
            RectTransform sheet = UiFactory.Child(parent, "Backdrop");
            UiFactory.Stretch(sheet);
            UiFactory.Picture(sheet, null, color, false);
            sheet.SetAsFirstSibling();
        }

        // An instance of a prefab under a parent, at a place among its siblings. One that is there is kept.
        private static GameObject Place(GameObject prefab, Transform parent, int siblingIndex)
        {
            Transform existing = parent.Find(prefab.name);
            GameObject instance = existing != null
                ? existing.gameObject
                : (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.SetSiblingIndex(siblingIndex);
            return instance;
        }

        private static void PlaceOnRoot(GameObject prefab, Transform parent, string name)
        {
            if (parent.Find(name) == null)
            {
                PrefabUtility.InstantiatePrefab(prefab, parent);
            }
        }

        private static void BuildEventSystem(Transform systemsRoot)
        {
            Transform existing = systemsRoot.Find(EventSystemName);
            GameObject target = existing != null ? existing.gameObject : new GameObject(EventSystemName);
            target.transform.SetParent(systemsRoot, false);
            target.GetOrAdd<EventSystem>();
            target.GetOrAdd<InputSystemUIInputModule>();
        }

        // A picture used as a nine-slice panel needs its border set once.
        private static void EnsureBorder(string path, int border)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var wanted = new Vector4(border, border, border, border);
            if (importer.spriteBorder != wanted)
            {
                importer.spriteBorder = wanted;
                importer.SaveAndReimport();
            }
        }
    }
}
