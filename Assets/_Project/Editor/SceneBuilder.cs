using System.IO;
using SliceRush.Core;
using SliceRush.Data;
using SliceRush.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Creates the Boot and Game scenes, or updates them in place. Objects are found by name and
    /// reused, so anything added to the scenes by hand or by later days is kept.
    /// </summary>
    internal static class SceneBuilder
    {
        /// <summary>Placeholder backdrop colour until the art pass.</summary>
        public static readonly Color BackgroundColor = new Color(0.13f, 0.19f, 0.27f);

        private static readonly Color AmbientColor = new Color(0.55f, 0.58f, 0.64f);

        // Gameplay happens on the Z = 0 plane, 10 units in front of the camera.
        private const float CameraZ = -10f;
        private const float CameraFieldOfView = 40f;
        private const float CameraNear = 0.3f;
        private const float CameraFar = 50f;

        // Behind the gameplay plane. At this depth a 21:9 screen sees about 34 x 14.6 units.
        private const float BackgroundZ = 10f;
        private const float BackgroundWidth = 40f;
        private const float BackgroundHeight = 18f;

        private static readonly Vector3 LightAngles = new Vector3(50f, -30f, 0f);
        private const float LightIntensity = 1.2f;

        private static readonly string[] GameRoots = { "Systems", "Gameplay", "Pools", "UI" };

        /// <summary>Builds both scenes and lists them in Build Settings, Boot first.</summary>
        public static void BuildAll()
        {
            BuildBoot();
            BuildGame();
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(AssetPaths.BootScene, true),
                new EditorBuildSettingsScene(AssetPaths.GameScene, true)
            };
        }

        /// <summary>
        /// Puts an instance of a prefab under one of the Game scene's root objects, unless there is one.
        /// </summary>
        public static void PlaceInGameScene(string prefabPath, string rootName)
        {
            Scene scene = OpenOrCreate(AssetPaths.GameScene);
            var prefab = AssetFactory.LoadRequired<GameObject>(prefabPath);
            Transform root = FindOrCreateRoot(scene, rootName, out _).transform;
            if (root.Find(prefab.name) == null)
            {
                PrefabUtility.InstantiatePrefab(prefab, root);
            }

            Save(scene, AssetPaths.GameScene);
        }

        private static void BuildBoot()
        {
            Scene scene = OpenOrCreate(AssetPaths.BootScene);

            FindOrCreateRoot(scene, "GameManager", out _).GetOrAdd<GameManager>();

            Bootstrapper bootstrapper = FindOrCreateRoot(scene, "Bootstrapper", out _).GetOrAdd<Bootstrapper>();
            var serialized = new SerializedObject(bootstrapper);
            // Load assets only once the scene is open. Opening a scene unloads assets that nothing uses yet,
            // which would turn a reference loaded earlier into null.
            serialized.FindProperty("_config").objectReferenceValue =
                AssetFactory.LoadRequired<GameConfig>(AssetPaths.GameConfig);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Save(scene, AssetPaths.BootScene);
        }

        private static void BuildGame()
        {
            Scene scene = OpenOrCreate(AssetPaths.GameScene);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = AmbientColor;

            BuildCamera(scene);
            BuildLight(scene);
            BuildBackground(scene, AssetFactory.LoadRequired<Material>(AssetPaths.BackgroundMaterial));
            foreach (string root in GameRoots)
            {
                FindOrCreateRoot(scene, root, out _);
            }

            Save(scene, AssetPaths.GameScene);
        }

        private static void BuildCamera(Scene scene)
        {
            GameObject cameraObject = FindOrCreateRoot(scene, "Main Camera", out _);
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 0f, CameraZ), Quaternion.identity);

            Camera camera = cameraObject.GetOrAdd<Camera>();
            camera.orthographic = false;
            camera.fieldOfView = CameraFieldOfView;
            camera.nearClipPlane = CameraNear;
            camera.farClipPlane = CameraFar;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = BackgroundColor;

            cameraObject.GetOrAdd<UniversalAdditionalCameraData>();
            cameraObject.GetOrAdd<AudioListener>();
            cameraObject.GetOrAdd<CameraBounds>();
        }

        private static void BuildLight(Scene scene)
        {
            GameObject lightObject = FindOrCreateRoot(scene, "Directional Light", out _);
            lightObject.transform.rotation = Quaternion.Euler(LightAngles);

            Light light = lightObject.GetOrAdd<Light>();
            light.type = LightType.Directional;
            light.intensity = LightIntensity;
            light.shadows = LightShadows.None;
            lightObject.GetOrAdd<UniversalAdditionalLightData>();
        }

        private static void BuildBackground(Scene scene, Material material)
        {
            GameObject quad = FindOrCreateRoot(scene, "Background", out bool created);
            if (created)
            {
                // Copy the built-in quad mesh without its collider, which nothing here needs.
                GameObject primitive = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.GetOrAdd<MeshFilter>().sharedMesh = primitive.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(primitive);
            }

            quad.transform.position = new Vector3(0f, 0f, BackgroundZ);
            quad.transform.localScale = new Vector3(BackgroundWidth, BackgroundHeight, 1f);

            MeshRenderer renderer = quad.GetOrAdd<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private static Scene OpenOrCreate(string path)
        {
            return File.Exists(path)
                ? EditorSceneManager.OpenScene(path, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        private static void Save(Scene scene, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new IOException($"Could not save {path}");
            }

            Debug.Log($"[Setup] Scene ready: {path}");
        }

        private static GameObject FindOrCreateRoot(Scene scene, string name, out bool created)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    created = false;
                    return root;
                }
            }

            created = true;
            return new GameObject(name);
        }
    }
}
