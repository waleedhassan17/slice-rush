using System.Linq;
using NUnit.Framework;
using SliceRush.Core;
using SliceRush.Gameplay;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SliceRush.Tests.EditMode
{
    /// <summary>Checks what the Day 1 setup is responsible for.</summary>
    public sealed class ProjectSetupTests
    {
        private const string BootScene = "Assets/_Project/Scenes/Boot.unity";
        private const string GameScene = "Assets/_Project/Scenes/Game.unity";

        [Test]
        public void AndroidPlayerSettingsAreCorrect()
        {
            Assert.That(PlayerSettings.productName, Is.EqualTo("Slice Rush"));
            Assert.That(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android), Is.EqualTo("com.wgames.slicerush"));
            Assert.That(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android), Is.EqualTo(ScriptingImplementation.IL2CPP));
            Assert.That(PlayerSettings.Android.targetArchitectures, Is.EqualTo(AndroidArchitecture.ARM64));
            Assert.That((int)PlayerSettings.Android.minSdkVersion, Is.EqualTo(26));
            Assert.That(PlayerSettings.Android.targetSdkVersion, Is.EqualTo(AndroidSdkVersions.AndroidApiLevelAuto));
        }

        [Test]
        public void OnlyLandscapeIsAllowed()
        {
            Assert.That(PlayerSettings.defaultInterfaceOrientation, Is.EqualTo(UIOrientation.AutoRotation));
            Assert.That(PlayerSettings.allowedAutorotateToLandscapeLeft, Is.True);
            Assert.That(PlayerSettings.allowedAutorotateToLandscapeRight, Is.True);
            Assert.That(PlayerSettings.allowedAutorotateToPortrait, Is.False);
            Assert.That(PlayerSettings.allowedAutorotateToPortraitUpsideDown, Is.False);
        }

        [Test]
        public void OneQualityLevelUsesTheMobilePipeline()
        {
            Assert.That(QualitySettings.names, Is.EqualTo(new[] { "Mobile" }));
            Assert.That(GraphicsSettings.currentRenderPipeline, Is.Not.Null);
            Assert.That(GraphicsSettings.currentRenderPipeline.name, Is.EqualTo("Mobile_RPAsset"));
            Assert.That(QualitySettings.vSyncCount, Is.Zero);
        }

        [Test]
        public void TextMeshProEssentialsAreImported()
        {
            Assert.That(AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset"), Is.Not.Null);
            Assert.That(TMP_Settings.defaultFontAsset, Is.Not.Null);
        }

        [Test]
        public void BuildSettingsListBootThenGame()
        {
            Assert.That(EditorBuildSettings.scenes.Select(scene => scene.path), Is.EqualTo(new[] { BootScene, GameScene }));
            Assert.That(EditorBuildSettings.scenes.All(scene => scene.enabled), Is.True);
        }

        [Test]
        public void BootSceneHasTheBootObjects()
        {
            Scene scene = EditorSceneManager.OpenScene(BootScene, OpenSceneMode.Single);
            GameObject[] roots = scene.GetRootGameObjects();
            Assert.That(roots.Count(root => root.TryGetComponent(out GameManager _)), Is.EqualTo(1));

            Bootstrapper bootstrapper = roots.Select(root => root.GetComponent<Bootstrapper>()).Single(found => found != null);
            Assert.That(new SerializedObject(bootstrapper).FindProperty("_config").objectReferenceValue, Is.Not.Null);
        }

        [Test]
        public void BladePrefabIsCompleteAndInTheGameScene()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Blade.prefab");
            Assert.That(prefab.GetComponent<BladeInput>(), Is.Not.Null);
            Assert.That(prefab.GetComponent<Blade>().Settings, Is.Not.Null);
            Assert.That(prefab.GetComponent<BladeDebugDraw>().enabled, Is.False);

            BladeTrailRenderer trail = prefab.GetComponentInChildren<BladeTrailRenderer>();
            Assert.That(new SerializedObject(trail).FindProperty("_blade").objectReferenceValue, Is.EqualTo(prefab.GetComponent<Blade>()));
            Material material = trail.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.That(material.shader.name, Is.EqualTo("Slice Rush/Blade Trail"));
            Assert.That(material.shader.isSupported || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null, Is.True);

            EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single);
            Transform gameplay = GameObject.Find("Gameplay").transform;
            Assert.That(gameplay.GetComponentsInChildren<Blade>(true).Length, Is.EqualTo(1));
            GameObject placed = gameplay.GetComponentInChildren<Blade>(true).gameObject;
            Assert.That(PrefabUtility.GetCorrespondingObjectFromSource(placed), Is.EqualTo(prefab));
        }

        [Test]
        public void GameSceneHasTheCameraAndRoots()
        {
            Scene scene = EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single);
            string[] names = scene.GetRootGameObjects().Select(root => root.name).ToArray();
            Assert.That(names, Is.EquivalentTo(new[]
            {
                "Main Camera", "Directional Light", "Background", "Systems", "Gameplay", "Pools", "UI"
            }));

            MeshRenderer background = GameObject.Find("Background").GetComponent<MeshRenderer>();
            Assert.That(background.sharedMaterial, Is.Not.Null);
            Assert.That(background.GetComponent<MeshFilter>().sharedMesh, Is.Not.Null);

            Camera camera = Camera.main;
            Assert.That(camera.transform.position, Is.EqualTo(new Vector3(0f, 0f, -10f)));
            Assert.That(camera.fieldOfView, Is.EqualTo(40f));
            Assert.That(camera.orthographic, Is.False);
            Assert.That(camera.GetComponent<CameraBounds>(), Is.Not.Null);
        }
    }
}
