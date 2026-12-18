using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SliceRush.EditorTools;
using SliceRush.Gameplay;
using SliceRush.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SliceRush.Tests.EditMode
{
    /// <summary>Checks what the Day 7 setup is responsible for: the UI prefabs, their wiring in the Game scene and the mobile settings.</summary>
    public sealed class UiSetupTests
    {
        private const string HudPrefab = "Assets/_Project/Prefabs/UI/Hud.prefab";
        private const string MenuPrefab = "Assets/_Project/Prefabs/UI/MainMenu.prefab";
        private const string GameOverPrefab = "Assets/_Project/Prefabs/UI/GameOver.prefab";
        private const string DebugPrefab = "Assets/_Project/Prefabs/UI/DebugOverlay.prefab";
        private const string GameScene = "Assets/_Project/Scenes/Game.unity";

        private static GameObject Load(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null, $"{path} is missing. Run Slice Rush > Setup > Day 7.");
            return prefab;
        }

        private static object Field(Object target, string name)
        {
            SerializedProperty property = new SerializedObject(target).FindProperty(name);
            Assert.That(property, Is.Not.Null, $"{target.GetType().Name} has no field '{name}'.");
            return property.propertyType == SerializedPropertyType.ObjectReference ? property.objectReferenceValue : (object)property;
        }

        private static void AssertWired(Object target, params string[] fields)
        {
            foreach (string field in fields)
            {
                Assert.That(Field(target, field), Is.Not.Null, $"{target.GetType().Name}.{field} is not wired.");
            }
        }

        [Test]
        public void TheHudPrefabIsWired()
        {
            GameObject prefab = Load(HudPrefab);
            AssertWired(prefab.GetComponent<HudView>(), "_score", "_best", "_pause");
            LeafMeter leaf = prefab.GetComponentInChildren<LeafMeter>(true);
            Assert.That(leaf, Is.Not.Null);
            AssertWired(leaf, "_root", "_leaf", "_fill", "_label");
            Assert.That(prefab.GetComponentInChildren<SafeAreaFitter>(true), Is.Not.Null, "The HUD respects the safe area.");

            var fill = (Image)Field(leaf, "_fill");
            Assert.That(fill.type, Is.EqualTo(Image.Type.Filled));
            Assert.That(fill.fillMethod, Is.EqualTo(Image.FillMethod.Vertical));
            Assert.That(fill.sprite, Is.Not.Null);

            var pause = (Button)Field(prefab.GetComponent<HudView>(), "_pause");
            Assert.That(pause.interactable, Is.False, "The pause button is a placeholder.");
        }

        [Test]
        public void TheMenuAndGameOverPrefabsAreWired()
        {
            AssertWired(Load(MenuPrefab).GetComponent<MainMenuPanel>(), "_play", "_best");
            AssertWired(
                Load(GameOverPrefab).GetComponent<GameOverPanel>(),
                "_card", "_cardGroup", "_title", "_score", "_best", "_badge", "_stats", "_retry", "_menu");
            var badge = (RectTransform)Field(Load(GameOverPrefab).GetComponent<GameOverPanel>(), "_badge");
            Assert.That(badge.gameObject.activeSelf, Is.False, "The badge starts hidden.");
        }

        [Test]
        public void TheDebugOverlayStartsHidden()
        {
            GameObject prefab = Load(DebugPrefab);
            DebugOverlay overlay = prefab.GetComponent<DebugOverlay>();
            AssertWired(overlay, "_panel", "_label");
            var panel = (GameObject)Field(overlay, "_panel");
            Assert.That(panel.activeSelf, Is.False);
            Assert.That(panel.transform.IsChildOf(prefab.transform), Is.True, "The panel hides; the component that watches for the tap stays.");
            Assert.That(prefab.GetComponent<Canvas>().sortingOrder, Is.GreaterThan(10), "Drawn over the HUD.");
        }

        [TestCase(HudPrefab)]
        [TestCase(MenuPrefab)]
        [TestCase(GameOverPrefab)]
        [TestCase(DebugPrefab)]
        public void OnlyButtonsBlockTheBlade(string path)
        {
            // The blade ignores a swipe that starts on anything the pointer can hit, so a label that blocks it would
            // make a patch of dead screen.
            GameObject prefab = Load(path);
            var allowed = new HashSet<Graphic>(prefab.GetComponentsInChildren<Button>(true).Select(button => button.targetGraphic));
            foreach (Graphic graphic in prefab.GetComponentsInChildren<Graphic>(true))
            {
                if (!allowed.Contains(graphic))
                {
                    Assert.That(graphic.raycastTarget, Is.False, $"{path}: {graphic.name} blocks the pointer.");
                }
            }
        }

        [Test]
        public void TheGameSceneHasTheInterfaceWiredToTheRun()
        {
            Scene scene = EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single);
            Assert.That(scene.IsValid(), Is.True);

            var run = Object.FindAnyObjectByType<RunController>();
            var score = Object.FindAnyObjectByType<ScorePresenter>();
            var freshness = Object.FindAnyObjectByType<FreshnessPresenter>();
            var router = Object.FindAnyObjectByType<UIRouter>();
            Assert.That(new[] { (Object)run, score, freshness, router }, Has.None.Null);

            Assert.That(Field(run, "_score"), Is.EqualTo(score));
            Assert.That(Field(score, "_run"), Is.EqualTo(run));
            Assert.That(Field(router, "_run"), Is.EqualTo(run));
            Assert.That(Field(freshness, "_meter"), Is.Not.Null, "Freshness drives the leaf.");

            var menu = (GameObject)Field(router, "_mainMenu");
            var hud = (GameObject)Field(router, "_hud");
            var gameOver = (GameObject)Field(router, "_gameOver");
            Assert.That(new[] { menu, hud, gameOver }, Has.None.Null);
            Assert.That(menu.GetComponent<MainMenuPanel>(), Is.Not.Null);
            Assert.That(hud.GetComponent<HudView>(), Is.Not.Null);
            Assert.That(gameOver.GetComponent<GameOverPanel>(), Is.Not.Null);
            foreach (GameObject panel in new[] { menu, hud, gameOver })
            {
                AssertWired(panel.GetComponent<MonoBehaviour>(), "_run");
            }

            Assert.That(menu.activeSelf && !hud.activeSelf && !gameOver.activeSelf, Is.True, "The scene is saved showing the menu only.");
            Assert.That(GameObject.Find("FreshnessBar"), Is.Null, "Day 6's plain bar is gone: the leaf replaced it.");
        }

        [Test]
        public void TheCanvasScalesFrom1920By1080AndHasARaycaster()
        {
            EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single);
            Canvas canvas = Object.FindAnyObjectByType<UIRouter>().GetComponent<Canvas>();
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            Assert.That(scaler.uiScaleMode, Is.EqualTo(CanvasScaler.ScaleMode.ScaleWithScreenSize));
            Assert.That(scaler.referenceResolution, Is.EqualTo(new Vector2(1920f, 1080f)));
            Assert.That(scaler.matchWidthOrHeight, Is.EqualTo(0.5f));
            Assert.That(canvas.GetComponent<GraphicRaycaster>(), Is.Not.Null, "Without one, no button can be pressed.");

            Transform sepia = canvas.transform.Find("Sepia");
            Assert.That(sepia, Is.Not.Null);
            Assert.That(sepia.GetSiblingIndex(), Is.EqualTo(canvas.transform.childCount - 1), "The sepia is drawn over the panels.");
        }

        [Test]
        public void TheGameSceneHasAnEventSystemForTheButtons()
        {
            EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single);
            Assert.That(Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include), Has.Length.EqualTo(1));
            Assert.That(Object.FindAnyObjectByType<InputSystemUIInputModule>(), Is.Not.Null, "The project uses the new Input System only.");
            Assert.That(Object.FindAnyObjectByType<StandaloneInputModule>(), Is.Null);
        }

        [Test]
        public void TheLeafIsALeaf()
        {
            var leaf = UiTextureGenerator.Leaf();
            int width = UiTextureGenerator.LeafSize.x;
            int height = UiTextureGenerator.LeafSize.y;
            Assert.That(leaf, Has.Length.EqualTo(width * height));

            byte At(int x, int y) => leaf[(y * width) + x].a;
            Assert.That(At(width / 2, height / 3), Is.EqualTo(255), "The body is solid.");
            Assert.That(At(2, height / 3), Is.Zero, "There is air beside it.");
            Assert.That(At(width / 2, 2), Is.GreaterThan(0), "A stem at the bottom.");
            Assert.That(At(10, 2), Is.Zero, "The stem is thin.");
            Assert.That(At(width / 2, height - 1), Is.Zero.Or.LessThan(255), "It ends in a point.");

            int Row(int y)
            {
                int count = 0;
                for (int x = 0; x < width; x++)
                {
                    if (leaf[(y * width) + x].a > 127)
                    {
                        count++;
                    }
                }

                return count;
            }

            Assert.That(Row(height / 3), Is.GreaterThan(Row(height - 12)), "Wider low down than near the tip.");
        }

        [Test]
        public void ThePanelPictureStretchesWithoutBendingItsCorners()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetPaths.PanelSprite);
            Assert.That(importer, Is.Not.Null, "Run Slice Rush > Setup > Day 7.");
            Assert.That(importer.spriteBorder, Is.EqualTo(new Vector4(
                UiTextureGenerator.PanelCorner, UiTextureGenerator.PanelCorner, UiTextureGenerator.PanelCorner, UiTextureGenerator.PanelCorner)));
        }
    }

    /// <summary>Checks the settings that keep the game fast on a phone.</summary>
    public sealed class MobileSettingsTests
    {
        private static SerializedObject Pipeline()
        {
            var asset = AssetDatabase.LoadAssetAtPath<Object>("Assets/Settings/Mobile_RPAsset.asset");
            Assert.That(asset, Is.Not.Null);
            return new SerializedObject(asset);
        }

        [Test]
        public void TheMobilePipelineIsCheap()
        {
            SerializedObject pipeline = Pipeline();
            Assert.That(pipeline.FindProperty("m_MSAA").intValue, Is.EqualTo(2), "MSAA 2x.");
            Assert.That(pipeline.FindProperty("m_SupportsHDR").boolValue, Is.False, "No HDR.");
            Assert.That(pipeline.FindProperty("m_MainLightShadowsSupported").boolValue, Is.False, "No shadows.");
            Assert.That(pipeline.FindProperty("m_UseSRPBatcher").boolValue, Is.True, "The SRP Batcher is on.");
            Assert.That(pipeline.FindProperty("m_RequireDepthTexture").boolValue, Is.False);
            Assert.That(pipeline.FindProperty("m_RequireOpaqueTexture").boolValue, Is.False);
            Assert.That(pipeline.FindProperty("m_RenderScale").floatValue, Is.EqualTo(1f));
        }

        [Test]
        public void FruitAndBombMaterialsAreInstanced()
        {
            List<string> paths = MobileConfigurator.FindInstancedMaterialPaths();
            Assert.That(paths.Count, Is.GreaterThanOrEqualTo(15), "Every fruit has a skin and a flesh, and there is the bomb.");
            foreach (string path in paths)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                Assert.That(material, Is.Not.Null, path);
                Assert.That(material.enableInstancing, Is.True, $"{path} is not instanced.");
            }
        }

        [Test]
        public void TheBackgroundIsStaticBatched()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Game.unity", OpenSceneMode.Single);
            GameObject background = GameObject.Find("Background");
            Assert.That(background, Is.Not.Null);
            Assert.That(GameObjectUtility.GetStaticEditorFlags(background).HasFlag(StaticEditorFlags.BatchingStatic), Is.True);
        }

        [Test]
        public void AndroidUsesAstcAndTheReleaseCompiler()
        {
            Assert.That(PlayerSettings.Android.textureCompressionFormats, Does.Contain(TextureCompressionFormat.ASTC));
            Assert.That(PlayerSettings.GetIl2CppCompilerConfiguration(NamedBuildTarget.Android), Is.EqualTo(Il2CppCompilerConfiguration.Release));
            Assert.That(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android), Is.EqualTo(ScriptingImplementation.IL2CPP));
            Assert.That(PlayerSettings.Android.targetArchitectures, Is.EqualTo(AndroidArchitecture.ARM64));
        }

        [Test]
        public void TheBuildFolderIsNotInVersionControl()
        {
            string ignore = System.IO.File.ReadAllText(System.IO.Path.Combine(
                System.IO.Directory.GetParent(Application.dataPath).FullName, ".gitignore"));
            Assert.That(ignore, Does.Contain("/Builds/"));
            Assert.That(ignore, Does.Contain("*.apk"));
            Assert.That(ignore, Does.Contain("*.keystore"));
        }
    }
}
