using System;
using System.IO;
using SliceRush.Data;
using SliceRush.Gameplay;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Makes what Survival mode needs apart from the bomb: the rules asset, the puddle and ring pictures, the puddle and
    /// explosion prefabs, and in the Game scene the run controller, the Freshness meter and its HUD, the blast, the
    /// shockwave ring, the camera shake, the sepia overlay and the lane that lets the blade cut bombs. Safe to run
    /// again: it keeps values that were changed by hand.
    /// </summary>
    internal static class SurvivalBuilder
    {
        // The bomb pool: a few in the air at once at most, with a bomb every dozen launches or so.
        private const int BombPrewarm = 4;
        private const int BombMax = 8;

        // The puddle pool is as big as the most puddles there can be, so it never has to grow.
        private const int PuddlePrewarm = 8;
        private const int PuddleMax = 8;

        // One explosion at a time, two if a bomb follows soon after another.
        private const int ExplosionPrewarm = 2;
        private const int ExplosionMax = 4;

        private const string SystemsRootName = "Systems";
        private const string GameplayRootName = "Gameplay";
        private const string UiRootName = "UI";
        private const string CameraName = "Main Camera";
        private const string GameplaySystemsName = "GameplaySystems";
        private const string SurvivalName = "Survival";
        private const string RingName = "ShockwaveRing";
        private const string HudName = "HUD";

        // The meter at the top of the screen, in the units of a 1920 by 1080 canvas.
        private static readonly Vector2 BarSize = new Vector2(560f, 40f);
        private const float BarTopMargin = 36f;
        private const float BarPadding = 4f;

        /// <summary>Makes the rules asset, the pictures and the two prefabs, unless they exist.</summary>
        public static void CreateAssets()
        {
            AssetFactory.CreateAssetIfMissing<SurvivalRules>(AssetPaths.SurvivalRules);
            Directory.CreateDirectory(AssetPaths.SurvivalArtFolder);

            ProceduralTextures.EnsurePng(
                AssetPaths.PuddleSprite,
                SurvivalTextureGenerator.PuddleSize.x,
                SurvivalTextureGenerator.PuddleSize.y,
                SurvivalTextureGenerator.Puddle,
                ProceduralTextures.Kind.Sprite,
                SurvivalTextureGenerator.PuddleSize.y / SurvivalTextureGenerator.PuddleWorldSize.y);
            ProceduralTextures.EnsurePng(
                AssetPaths.RingSprite,
                SurvivalTextureGenerator.RingSize,
                SurvivalTextureGenerator.RingSize,
                SurvivalTextureGenerator.Ring,
                ProceduralTextures.Kind.Sprite,
                SurvivalTextureGenerator.RingSize / SurvivalTextureGenerator.RingWorldSize);
            AssetDatabase.SaveAssets();

            BuildPuddlePrefab();
            BuildExplosionPrefab();
        }

        /// <summary>Makes sure the pool config lists the bomb, the puddle and the explosion.</summary>
        public static void EnsurePoolEntries()
        {
            GameplaySystemsBuilder.EnsurePoolEntry(AssetPaths.BombPrefab, BombPrewarm, BombMax);
            GameplaySystemsBuilder.EnsurePoolEntry(AssetPaths.MissPuddlePrefab, PuddlePrewarm, PuddleMax);
            GameplaySystemsBuilder.EnsurePoolEntry(AssetPaths.ExplosionBurstPrefab, ExplosionPrewarm, ExplosionMax);
        }

        /// <summary>
        /// Adds Survival to the Game scene and wires it to the spawner, the detector, the blade and the camera. The
        /// spawner's start-on-load is switched off, because the run controller now starts the run.
        /// </summary>
        public static void BuildInGameScene()
        {
            Scene scene = SceneBuilder.OpenOrCreate(AssetPaths.GameScene);

            // Assets are loaded only now that the scene is open. Opening a scene unloads assets nothing uses yet.
            var rules = AssetFactory.LoadRequired<SurvivalRules>(AssetPaths.SurvivalRules);
            var bombPrefab = AssetFactory.LoadRequired<GameObject>(AssetPaths.BombPrefab).GetComponent<Bomb>();
            var bombData = AssetFactory.LoadRequired<FruitData>(AssetPaths.BombData);
            var puddlePrefab = AssetFactory.LoadRequired<GameObject>(AssetPaths.MissPuddlePrefab).GetComponent<MissPuddle>();
            var explosionPrefab = AssetFactory.LoadRequired<GameObject>(AssetPaths.ExplosionBurstPrefab).GetComponent<ExplosionBurst>();
            var puddleSprite = ProceduralTextures.LoadSprite(AssetPaths.PuddleSprite);
            var ringSprite = ProceduralTextures.LoadSprite(AssetPaths.RingSprite);
            var juiceMaterial = AssetFactory.LoadRequired<Material>(AssetPaths.JuiceMaterial);

            Transform systemsRoot = SceneBuilder.FindOrCreateRoot(scene, SystemsRootName, out _).transform;
            Transform gameplayRoot = SceneBuilder.FindOrCreateRoot(scene, GameplayRootName, out _).transform;
            Transform uiRoot = SceneBuilder.FindOrCreateRoot(scene, UiRootName, out _).transform;
            GameObject cameraObject = SceneBuilder.FindOrCreateRoot(scene, CameraName, out _);
            Transform systems = systemsRoot.Find(GameplaySystemsName)
                ?? throw new InvalidOperationException("The Game scene has no GameplaySystems object. Run Day 3 setup first.");

            PoolRegistry registry = systems.GetComponent<PoolRegistry>();
            GameplayClock clock = systems.GetComponent<GameplayClock>();
            TemporarySpawner spawner = systems.GetComponent<TemporarySpawner>();
            SliceDetector detector = systems.GetComponent<SliceDetector>();
            CameraBounds bounds = cameraObject.GetComponent<CameraBounds>();
            BladeTrailRenderer trail = UnityEngine.Object.FindAnyObjectByType<BladeTrailRenderer>(FindObjectsInactive.Include)
                ?? throw new InvalidOperationException("The Game scene has no blade trail. Run Day 2 setup first.");

            Transform survival = PrefabAssets.FindOrCreateChild(systemsRoot, SurvivalName, out _);
            GameObject survivalObject = survival.gameObject;

            BladeStun stun = survivalObject.GetOrAdd<BladeStun>();
            BombLane lane = survivalObject.GetOrAdd<BombLane>();
            AssetFactory.SetReference(lane, "_spawner", spawner);

            CameraShake shake = cameraObject.GetOrAdd<CameraShake>();
            ShockwaveRing ring = BuildRing(gameplayRoot, ringSprite, juiceMaterial);
            Hud hud = BuildHud(uiRoot);

            RunController run = survivalObject.GetOrAdd<RunController>();
            FreshnessPresenter freshness = survivalObject.GetOrAdd<FreshnessPresenter>();
            BombBlastPlayer blast = survivalObject.GetOrAdd<BombBlastPlayer>();
            MissPuddleSystem puddles = survivalObject.GetOrAdd<MissPuddleSystem>();

            AssetFactory.SetReference(freshness, "_rules", rules);
            AssetFactory.SetReference(freshness, "_run", run);
            AssetFactory.SetReference(freshness, "_bar", hud.Bar);
            AssetFactory.SetReference(freshness, "_fill", hud.Fill);
            AssetFactory.SetReference(freshness, "_fillImage", hud.FillImage);
            AssetFactory.SetReference(freshness, "_label", hud.Label);

            AssetFactory.SetReference(blast, "_rules", rules);
            AssetFactory.SetReference(blast, "_clock", clock);
            AssetFactory.SetReference(blast, "_stun", stun);
            AssetFactory.SetReference(blast, "_shake", shake);
            AssetFactory.SetReference(blast, "_ring", ring);
            AssetFactory.SetReference(blast, "_sepia", hud.Sepia);
            AssetFactory.SetReference(blast, "_pools", registry);
            AssetFactory.SetReference(blast, "_explosionPrefab", explosionPrefab);

            AssetFactory.SetReference(puddles, "_pools", registry);
            AssetFactory.SetReference(puddles, "_prefab", puddlePrefab);
            AssetFactory.SetReference(puddles, "_sprite", puddleSprite);
            AssetFactory.SetReference(puddles, "_rules", rules);
            AssetFactory.SetReference(puddles, "_bounds", bounds);
            AssetFactory.SetReference(puddles, "_run", run);

            AssetFactory.SetReference(run, "_rules", rules);
            AssetFactory.SetReference(run, "_clock", clock);
            AssetFactory.SetReference(run, "_pools", registry);
            AssetFactory.SetReference(run, "_spawner", spawner);
            AssetFactory.SetReference(run, "_detector", detector);
            AssetFactory.SetReference(run, "_freshness", freshness);
            AssetFactory.SetReference(run, "_blast", blast);
            AssetFactory.SetReference(run, "_stun", stun);

            AssetFactory.SetReference(spawner, "_bombPrefab", bombPrefab);
            AssetFactory.SetReference(spawner, "_bombData", bombData);
            AssetFactory.SetReference(spawner, "_survivalRules", rules);
            AssetFactory.SetReference(spawner, "_run", run);
            SetBool(spawner, "_startOnLoad", false);

            AssetFactory.SetReferences(detector, "_spawners", new UnityEngine.Object[] { spawner, lane });
            AssetFactory.SetReference(detector, "_stun", stun);
            AssetFactory.SetReference(trail, "_stun", stun);

            SceneBuilder.Save(scene, AssetPaths.GameScene);
        }

        private static void BuildPuddlePrefab()
        {
            var material = AssetFactory.LoadRequired<Material>(AssetPaths.SplatterMaterial);
            PrefabAssets.Build(AssetPaths.MissPuddlePrefab, (root, _) =>
            {
                MissPuddle puddle = root.GetOrAdd<MissPuddle>();
                SpriteRenderer renderer = root.GetOrAdd<SpriteRenderer>();
                renderer.sharedMaterial = material;
                TurnOffExtras(renderer);
                AssetFactory.SetReference(puddle, "_renderer", renderer);
            });
        }

        private static void BuildExplosionPrefab()
        {
            var material = AssetFactory.LoadRequired<Material>(AssetPaths.JuiceMaterial);
            PrefabAssets.Build(AssetPaths.ExplosionBurstPrefab, (root, _) =>
            {
                ExplosionBurst explosion = root.GetOrAdd<ExplosionBurst>();
                ParticleSystem fire = BuildSystem(
                    root.transform, "Fire", material, ParticleKind.Fire);
                ParticleSystem sparks = BuildSystem(
                    root.transform, "Sparks", material, ParticleKind.Sparks);
                ParticleSystem smoke = BuildSystem(
                    root.transform, "Smoke", material, ParticleKind.Smoke);
                AssetFactory.SetReference(explosion, "_fire", fire);
                AssetFactory.SetReference(explosion, "_sparks", sparks);
                AssetFactory.SetReference(explosion, "_smoke", smoke);
            });
        }

        private enum ParticleKind
        {
            Fire,
            Sparks,
            Smoke
        }

        // The particle settings are only written when the system is first made, so tuning by hand is kept.
        private static ParticleSystem BuildSystem(Transform parent, string name, Material material, ParticleKind kind)
        {
            Transform child = PrefabAssets.FindOrCreateChild(parent, name, out bool created);
            ParticleSystem system = child.gameObject.GetOrAdd<ParticleSystem>();
            ParticleSystemRenderer renderer = child.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            if (created)
            {
                ConfigureSystem(system, renderer, kind);
            }

            return system;
        }

        private static void ConfigureSystem(ParticleSystem system, ParticleSystemRenderer renderer, ParticleKind kind)
        {
            ParticleSystem.MainModule main = system.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;

            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;

            // Flattened, so the pieces stay near the play plane instead of flying at the camera.
            shape.scale = new Vector3(1f, 1f, 0.2f);

            var fade = new Gradient();
            float holdUntil;
            switch (kind)
            {
                case ParticleKind.Fire:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.82f, 0.3f), new Color(1f, 0.4f, 0.1f));
                    main.gravityModifier = 0f;
                    shape.radius = 0.12f;
                    holdUntil = 0.35f;
                    break;
                case ParticleKind.Sparks:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 9f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.92f, 0.55f), new Color(1f, 0.6f, 0.2f));
                    main.gravityModifier = 1.2f;
                    shape.radius = 0.06f;
                    holdUntil = 0.5f;
                    break;
                default:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.1f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.3f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
                    main.startColor = new Color(0.28f, 0.24f, 0.27f, 0.7f);
                    main.gravityModifier = -0.1f;
                    shape.radius = 0.2f;
                    holdUntil = 0.25f;
                    break;
            }

            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, kind == ParticleKind.Smoke
                ? AnimationCurve.Linear(0f, 0.5f, 1f, 1f)
                : AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, holdUntil), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(fade);

            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            TurnOffExtras(renderer);
        }

        private static ShockwaveRing BuildRing(Transform parent, Sprite sprite, Material material)
        {
            Transform ringTransform = PrefabAssets.FindOrCreateChild(parent, RingName, out _);
            SpriteRenderer renderer = ringTransform.gameObject.GetOrAdd<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.color = new Color(1f, 0.85f, 0.5f, 0f);
            renderer.sortingOrder = 100;
            renderer.enabled = false;
            TurnOffExtras(renderer);
            ShockwaveRing ring = ringTransform.gameObject.GetOrAdd<ShockwaveRing>();
            AssetFactory.SetReference(ring, "_renderer", renderer);
            return ring;
        }

        // The HUD: a canvas with the Freshness bar at the top middle and, above everything, the sepia overlay.
        private static Hud BuildHud(Transform uiRoot)
        {
            Transform hudTransform = FindOrCreateUi(uiRoot, HudName);
            Canvas canvas = hudTransform.gameObject.GetOrAdd<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            CanvasScaler scaler = hudTransform.gameObject.GetOrAdd<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform bar = (RectTransform)FindOrCreateUi(hudTransform, "FreshnessBar");
            bar.anchorMin = new Vector2(0.5f, 1f);
            bar.anchorMax = new Vector2(0.5f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = new Vector2(0f, -BarTopMargin);
            bar.sizeDelta = BarSize;

            RectTransform back = (RectTransform)FindOrCreateUi(bar, "Back");
            Stretch(back, 0f);
            Image backImage = back.gameObject.GetOrAdd<Image>();
            backImage.color = new Color(0f, 0f, 0f, 0.55f);
            backImage.raycastTarget = false;

            RectTransform area = (RectTransform)FindOrCreateUi(bar, "FillArea");
            Stretch(area, BarPadding);

            RectTransform fill = (RectTransform)FindOrCreateUi(area, "Fill");
            Stretch(fill, 0f);
            Image fillImage = fill.gameObject.GetOrAdd<Image>();
            fillImage.color = new Color(0.55f, 0.82f, 0.3f, 1f);
            fillImage.raycastTarget = false;

            TMP_Text label = BuildText((RectTransform)FindOrCreateUi(bar, "Label"), "100", 30f, TextAlignmentOptions.Center, Color.white);
            Stretch((RectTransform)label.transform, 0f);

            RectTransform caption = (RectTransform)FindOrCreateUi(bar, "Caption");
            caption.anchorMin = new Vector2(0f, 0f);
            caption.anchorMax = new Vector2(1f, 0f);
            caption.pivot = new Vector2(0.5f, 1f);
            caption.anchoredPosition = new Vector2(0f, -2f);
            caption.sizeDelta = new Vector2(0f, 26f);
            BuildText(caption, "FRESHNESS", 20f, TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.8f));

            RectTransform sepiaTransform = (RectTransform)FindOrCreateUi(hudTransform, "Sepia");
            Stretch(sepiaTransform, 0f);
            Image sepiaImage = sepiaTransform.gameObject.GetOrAdd<Image>();
            sepiaImage.color = new Color(0.45f, 0.3f, 0.16f, 0f);
            sepiaImage.raycastTarget = false;
            sepiaImage.enabled = false;
            SepiaFade sepia = sepiaTransform.gameObject.GetOrAdd<SepiaFade>();
            AssetFactory.SetReference(sepia, "_image", sepiaImage);

            // The overlay is drawn last, so it covers the meter too.
            sepiaTransform.SetAsLastSibling();

            return new Hud(bar, fill, fillImage, label, sepia);
        }

        private static TMP_Text BuildText(RectTransform target, string text, float size, TextAlignmentOptions alignment, Color color)
        {
            TextMeshProUGUI label = target.gameObject.GetOrAdd<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.alignment = alignment;
            label.color = color;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return label;
        }

        private static void Stretch(RectTransform target, float padding)
        {
            target.anchorMin = Vector2.zero;
            target.anchorMax = Vector2.one;
            target.pivot = new Vector2(0.5f, 0.5f);
            target.offsetMin = new Vector2(padding, padding);
            target.offsetMax = new Vector2(-padding, -padding);
        }

        // A child with a RectTransform, found by name or made.
        private static Transform FindOrCreateUi(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null)
            {
                return child;
            }

            var created = new GameObject(name, typeof(RectTransform));
            created.transform.SetParent(parent, false);
            return created.transform;
        }

        private static void SetBool(UnityEngine.Object target, string field, bool value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field)
                ?? throw new ArgumentException($"{target.GetType().Name} has no serialized field '{field}'.");
            property.boolValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void TurnOffExtras(Renderer renderer)
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        // The HUD parts the Freshness presenter and the blast need.
        private readonly struct Hud
        {
            public Hud(RectTransform bar, RectTransform fill, Image fillImage, TMP_Text label, SepiaFade sepia)
            {
                Bar = bar;
                Fill = fill;
                FillImage = fillImage;
                Label = label;
                Sepia = sepia;
            }

            public RectTransform Bar { get; }

            public RectTransform Fill { get; }

            public Image FillImage { get; }

            public TMP_Text Label { get; }

            public SepiaFade Sepia { get; }
        }
    }
}
