using System.IO;
using SliceRush.Data;
using SliceRush.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Makes the seed-pod bomb: its mesh, skin picture and material, the glowing core's picture, its data asset and
    /// the Bomb prefab with a core and a fuse that throws sparks. Everything is made only if it is missing, so running
    /// it again changes nothing and keeps tuning that was done by hand.
    /// </summary>
    internal static class BombBuilder
    {
        // The bomb is cut by a swipe that comes within this of its centre, spikes included.
        private const float HitRadius = 0.5f;

        // The core is a picture one unit across, scaled to this, so a bright disc fills part of the body.
        private const float CoreScale = 0.5f;

        private const string VisualName = "Visual";
        private const string CoreName = "Core";
        private const string FuseName = "Fuse";

        /// <summary>Makes the bomb's pictures, mesh, material and data, unless they exist.</summary>
        public static FruitData CreateAssets()
        {
            Directory.CreateDirectory(AssetPaths.BombFolder);

            Texture2D skin = ProceduralTextures.EnsurePng(
                AssetPaths.BombSkinTexture,
                BombTextureGenerator.SkinSize.x,
                BombTextureGenerator.SkinSize.y,
                BombTextureGenerator.Skin,
                ProceduralTextures.Kind.ColorRepeating);
            AssetFactory.CreateTexturedLitMaterialIfMissing(AssetPaths.BombSkinMaterial, skin, 0.3f);

            ProceduralTextures.EnsurePng(
                AssetPaths.BombCoreSprite,
                BombTextureGenerator.CoreSize,
                BombTextureGenerator.CoreSize,
                BombTextureGenerator.Core,
                ProceduralTextures.Kind.Sprite,
                BombTextureGenerator.CoreSize);

            if (AssetDatabase.LoadAssetAtPath<Mesh>(AssetPaths.BombMesh) == null)
            {
                MeshHalverTool.SaveMeshAsset(BombMeshBuilder.Build(), AssetPaths.BombMesh);
            }

            AssetDatabase.SaveAssets();
            return EnsureData();
        }

        /// <summary>Makes the Bomb prefab, or updates it and keeps what was changed by hand. The assets must exist.</summary>
        public static void BuildPrefab()
        {
            var coreSprite = ProceduralTextures.LoadSprite(AssetPaths.BombCoreSprite);
            var mesh = AssetFactory.LoadRequired<Mesh>(AssetPaths.BombMesh);
            var skin = AssetFactory.LoadRequired<Material>(AssetPaths.BombSkinMaterial);
            var coreMaterial = AssetFactory.LoadRequired<Material>(AssetPaths.SplatterMaterial);
            var sparkMaterial = AssetFactory.LoadRequired<Material>(AssetPaths.JuiceMaterial);

            PrefabAssets.Build(AssetPaths.BombPrefab, (root, _) =>
            {
                Bomb bomb = root.GetOrAdd<Bomb>();

                Transform visual = PrefabAssets.FindOrCreateChild(root.transform, VisualName, out _);
                MeshFilter filter = visual.gameObject.GetOrAdd<MeshFilter>();
                MeshRenderer renderer = visual.gameObject.GetOrAdd<MeshRenderer>();
                if (filter.sharedMesh == null)
                {
                    filter.sharedMesh = mesh;
                }

                if (renderer.sharedMaterial == null)
                {
                    renderer.sharedMaterial = skin;
                }

                TurnOffExtras(renderer);

                Transform coreTransform = PrefabAssets.FindOrCreateChild(root.transform, CoreName, out bool coreCreated);
                SpriteRenderer core = coreTransform.gameObject.GetOrAdd<SpriteRenderer>();
                core.sprite = coreSprite;
                core.sharedMaterial = coreMaterial;
                core.color = BombTextureGenerator.Glow;
                core.sortingOrder = 5;
                TurnOffExtras(core);
                if (coreCreated)
                {
                    coreTransform.localScale = new Vector3(CoreScale, CoreScale, 1f);
                }

                Transform fuseTransform = PrefabAssets.FindOrCreateChild(root.transform, FuseName, out bool fuseCreated);
                ParticleSystem fuse = fuseTransform.gameObject.GetOrAdd<ParticleSystem>();
                ParticleSystemRenderer fuseRenderer = fuseTransform.GetComponent<ParticleSystemRenderer>();
                fuseRenderer.sharedMaterial = sparkMaterial;
                if (fuseCreated)
                {
                    fuseTransform.localPosition = BombMeshBuilder.FuseTip;
                    ConfigureSparks(fuse, fuseRenderer);
                }

                AssetFactory.SetReference(bomb, "_filter", filter);
                AssetFactory.SetReference(bomb, "_renderer", renderer);
                AssetFactory.SetReference(bomb, "_core", core);
                AssetFactory.SetReference(bomb, "_fuse", fuse);
                var serialized = new SerializedObject(bomb);
                serialized.FindProperty("_baseRadius").floatValue = HitRadius;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        // Written only when the fuse is first made, so tuning by hand is kept.
        private static void ConfigureSparks(ParticleSystem system, ParticleSystemRenderer renderer)
        {
            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.35f), new Color(1f, 0.5f, 0.15f));
            main.gravityModifier = 0.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 24;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = 36f;

            // A cone shoots along Z. Turned to shoot up the bomb's +Y.
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 28f;
            shape.radius = 0.01f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(fade);

            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            TurnOffExtras(renderer);
        }

        private static FruitData EnsureData()
        {
            var existing = AssetDatabase.LoadAssetAtPath<FruitData>(AssetPaths.BombData);
            if (existing != null)
            {
                return existing;
            }

            var data = ScriptableObject.CreateInstance<FruitData>();
            AssetDatabase.CreateAsset(data, AssetPaths.BombData);
            var serialized = new SerializedObject(data);
            serialized.FindProperty("_id").stringValue = Bomb.BombId;
            serialized.FindProperty("_displayName").stringValue = "Seed-pod bomb";
            serialized.FindProperty("_behaviour").enumValueIndex = (int)FruitBehaviour.Bomb;
            serialized.FindProperty("_wholeMesh").objectReferenceValue = AssetFactory.LoadRequired<Mesh>(AssetPaths.BombMesh);
            serialized.FindProperty("_skinMaterial").objectReferenceValue = AssetFactory.LoadRequired<Material>(AssetPaths.BombSkinMaterial);

            // The juice colour of a bomb is the colour of its core and its glow.
            serialized.FindProperty("_juiceColor").colorValue = BombTextureGenerator.Glow;
            serialized.FindProperty("_juiceAmount").floatValue = 0f;
            serialized.FindProperty("_basePoints").intValue = 0;
            serialized.FindProperty("_radius").floatValue = HitRadius;
            serialized.FindProperty("_scaleRange").vector2Value = Vector2.one;
            serialized.FindProperty("_spawnWeight").floatValue = 1f;
            serialized.FindProperty("_launchSpeedMultiplier").floatValue = 1f;
            serialized.FindProperty("_spinRange").vector2Value = new Vector2(40f, 120f);
            serialized.FindProperty("_sliceSoundKey").stringValue = "sfx_bomb_blast";
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Setup] Created {AssetPaths.BombData}");
            return data;
        }

        private static void TurnOffExtras(Renderer renderer)
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
    }
}
