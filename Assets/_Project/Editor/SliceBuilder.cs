using SliceRush.Data;
using SliceRush.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Makes what cutting needs: the slice settings, the juice picture, shader material and prefab, the cut-face
    /// material, the two halves of the placeholder fruit and the FruitHalf prefab. Safe to run again.
    /// </summary>
    internal static class SliceBuilder
    {
        // Pale orange flesh for the placeholder. The real fruit get their own on Day 5.
        private static readonly Color PlaceholderFlesh = new Color(1f, 0.82f, 0.45f);

        private const float FleshSmoothness = 0.35f;
        private const int DotSize = 32;
        private const string VisualName = "Visual";

        // The three particle systems of a juice burst. Start values are in world units and seconds.
        private static ParticleSpec BurstSpec() => new ParticleSpec(
            "Burst", ParticleSystemShapeType.Sphere, 0.08f, 0f, 1.2f, 3f, 0.14f, 0.28f, 0.3f, 0.5f, 0.2f);

        private static ParticleSpec SpraySpec() => new ParticleSpec(
            "Spray", ParticleSystemShapeType.Cone, 0.05f, 22f, 4f, 7.5f, 0.1f, 0.2f, 0.35f, 0.6f, 0.6f);

        private static ParticleSpec DropletsSpec() => new ParticleSpec(
            "Droplets", ParticleSystemShapeType.Sphere, 0.1f, 0f, 2f, 4.5f, 0.05f, 0.1f, 0.6f, 1f, 1.3f);

        /// <summary>Everything cutting needs, except what lives in the Game scene.</summary>
        public static void CreateAssets()
        {
            AssetFactory.CreateAssetIfMissing<SliceSettings>(AssetPaths.SliceSettings);

            Texture2D dot = ProceduralTextures.EnsurePng(
                AssetPaths.JuiceDotTexture, DotSize, DotSize, () => ProceduralTextures.SoftDot(DotSize), ProceduralTextures.Kind.Color);
            AssetFactory.CreateMaterialIfMissing(AssetPaths.JuiceMaterial, AssetPaths.JuiceShader, material =>
            {
                material.SetTexture("_MainTex", dot);

                // Juice is drawn over the fruit and the halves, like the blade's trail.
                material.SetFloat("_ZTest", (float)CompareFunction.Always);
            });
            AssetFactory.CreateLitMaterialIfMissing(AssetPaths.FleshPlaceholderMaterial, PlaceholderFlesh, FleshSmoothness);
            AssetDatabase.SaveAssets();

            BuildPlaceholderHalves();
            AssetDatabase.SaveAssets();
            BuildHalfPrefab();
            BuildJuicePrefab();
        }

        // Cuts the built-in sphere across its middle. The halves are saved as meshes, so the setup needs no model.
        private static void BuildPlaceholderHalves()
        {
            GameObject primitive = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Mesh sphere = primitive.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(primitive);
            MeshHalverTool.HalveToAssets(
                sphere, Vector3.up, 0f, AssetPaths.MeshFolder, AssetPaths.PlaceholderName, overwrite: false);
        }

        private static void BuildHalfPrefab()
        {
            PrefabAssets.Build(AssetPaths.FruitHalfPrefab, (root, _) =>
            {
                FruitHalf half = root.GetOrAdd<FruitHalf>();
                Transform visual = PrefabAssets.FindOrCreateChild(root.transform, VisualName, out _);
                MeshFilter filter = visual.gameObject.GetOrAdd<MeshFilter>();
                MeshRenderer renderer = visual.gameObject.GetOrAdd<MeshRenderer>();

                // A look for the prefab on its own. Every half gets its real mesh and materials when it is launched.
                if (filter.sharedMesh == null)
                {
                    filter.sharedMesh = AssetFactory.LoadRequired<Mesh>(AssetPaths.PlaceholderLeftMesh);
                }

                if (renderer.sharedMaterial == null)
                {
                    renderer.sharedMaterials = new[]
                    {
                        AssetFactory.LoadRequired<Material>(AssetPaths.FruitMaterial),
                        AssetFactory.LoadRequired<Material>(AssetPaths.FleshPlaceholderMaterial)
                    };
                }

                TurnOffExtras(renderer);
                AssetFactory.SetReference(half, "_filter", filter);
                AssetFactory.SetReference(half, "_renderer", renderer);
            });
        }

        private static void BuildJuicePrefab()
        {
            PrefabAssets.Build(AssetPaths.JuiceBurstPrefab, (root, _) =>
            {
                JuiceBurst juice = root.GetOrAdd<JuiceBurst>();
                var material = AssetFactory.LoadRequired<Material>(AssetPaths.JuiceMaterial);
                AssetFactory.SetReference(juice, "_burst", BuildSystem(root.transform, BurstSpec(), material));
                AssetFactory.SetReference(juice, "_spray", BuildSystem(root.transform, SpraySpec(), material));
                AssetFactory.SetReference(juice, "_droplets", BuildSystem(root.transform, DropletsSpec(), material));
            });
        }

        // The particle settings are only written when the system is first made, so tuning by hand is kept.
        private static ParticleSystem BuildSystem(Transform parent, ParticleSpec spec, Material material)
        {
            Transform child = PrefabAssets.FindOrCreateChild(parent, spec.Name, out bool created);
            ParticleSystem system = child.gameObject.GetOrAdd<ParticleSystem>();
            ParticleSystemRenderer renderer = child.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            if (created)
            {
                Configure(system, renderer, spec);
            }

            return system;
        }

        private static void Configure(ParticleSystem system, ParticleSystemRenderer renderer, ParticleSpec spec)
        {
            ParticleSystem.MainModule main = system.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(spec.MinLife, spec.MaxLife);
            main.startSpeed = new ParticleSystem.MinMaxCurve(spec.MinSpeed, spec.MaxSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(spec.MinSize, spec.MaxSize);
            main.startColor = Color.white;
            main.gravityModifier = spec.Gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 96;

            // Nothing is emitted over time. The burst asks for exactly the number it wants.
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;

            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = spec.Shape;
            shape.radius = spec.ShapeRadius;
            if (spec.Shape == ParticleSystemShapeType.Cone)
            {
                // A cone shoots along Z. Turned a quarter to shoot along X, which the burst turns to the swipe.
                shape.angle = spec.ConeAngle;
                shape.rotation = new Vector3(0f, 90f, 0f);
            }
            else
            {
                // Flattened, so the drops stay near the play plane instead of flying at the camera.
                shape.scale = new Vector3(1f, 1f, 0.2f);
            }

            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));

            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(fade);

            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            TurnOffExtras(renderer);
        }

        private static void TurnOffExtras(Renderer renderer)
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private readonly struct ParticleSpec
        {
            public ParticleSpec(
                string name, ParticleSystemShapeType shape, float shapeRadius, float coneAngle, float minSpeed, float maxSpeed,
                float minSize, float maxSize, float minLife, float maxLife, float gravity)
            {
                Name = name;
                Shape = shape;
                ShapeRadius = shapeRadius;
                ConeAngle = coneAngle;
                MinSpeed = minSpeed;
                MaxSpeed = maxSpeed;
                MinSize = minSize;
                MaxSize = maxSize;
                MinLife = minLife;
                MaxLife = maxLife;
                Gravity = gravity;
            }

            public string Name { get; }

            public ParticleSystemShapeType Shape { get; }

            public float ShapeRadius { get; }

            public float ConeAngle { get; }

            public float MinSpeed { get; }

            public float MaxSpeed { get; }

            public float MinSize { get; }

            public float MaxSize { get; }

            public float MinLife { get; }

            public float MaxLife { get; }

            public float Gravity { get; }
        }
    }
}
