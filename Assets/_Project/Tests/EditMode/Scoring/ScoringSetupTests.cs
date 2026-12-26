using System.Collections.Generic;
using NUnit.Framework;
using SliceRush.Core;
using SliceRush.Data;
using SliceRush.EditorTools;
using SliceRush.Gameplay;
using SliceRush.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SliceRush.Tests.EditMode
{
    /// <summary>
    /// Checks what "Slice Rush/Setup/Day 8" made: the scoring numbers, the popup styles, the popup and glint prefabs and
    /// their pools, and in the Game scene the systems and the wiring between the score, the popups, the gauge and the pause.
    /// </summary>
    public sealed class ScoringSetupTests
    {
        private const string GameScene = "Assets/_Project/Scenes/Game.unity";

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.That(asset, Is.Not.Null, $"{path} is missing. Run Slice Rush > Setup > Day 8.");
            return asset;
        }

        private static Object Field(Object target, string name)
        {
            SerializedProperty property = new SerializedObject(target).FindProperty(name);
            Assert.That(property, Is.Not.Null, $"{target.GetType().Name} has no field '{name}'.");
            return property.objectReferenceValue;
        }

        private static void AssertWired(Object target, params string[] fields)
        {
            foreach (string field in fields)
            {
                Assert.That(Field(target, field), Is.Not.Null, $"{target.GetType().Name}.{field} is not wired.");
            }
        }

        [Test]
        public void TheScoringConfigHoldsTheWorkOrdersNumbers()
        {
            var config = Load<ScoringConfig>(AssetPaths.ScoringConfig);
            var problems = new List<string>();
            Assert.That(config.Validate(problems), Is.True, string.Join("; ", problems));

            ScoringTuning tuning = config.CreateTuning();
            Assert.That(tuning.ChainWindow, Is.EqualTo(0.25f));
            Assert.That(tuning.ChainMinimum, Is.EqualTo(3));
            Assert.That(new[] { tuning.ChainBonusFor(3), tuning.ChainBonusFor(4), tuning.ChainBonusFor(5) }, Is.EqualTo(new[] { 3, 5, 8 }));
            Assert.That(tuning.ChainBonusFor(6), Is.EqualTo(10), "Six or more: 2 for each fruit beyond five.");
            Assert.That(tuning.CleanCutFraction, Is.EqualTo(0.15f));
            Assert.That(tuning.CleanCutPoints, Is.EqualTo(3));
            Assert.That(tuning.PerfectEdgeRun, Is.EqualTo(3));
            Assert.That(tuning.PerfectEdgePoints, Is.EqualTo(15));
            Assert.That(tuning.StreakStepSeconds, Is.EqualTo(15f));
            Assert.That(tuning.StreakSteps, Is.EqualTo(new[] { 1f, 1.5f, 2f, 2.5f }));
            Assert.That(tuning.StreakEnabledFor(GameMode.Survival), Is.True);
            Assert.That(tuning.StreakEnabledFor(GameMode.Rush), Is.True);
            Assert.That(tuning.StreakEnabledFor(GameMode.Calm), Is.False, "Calm has no pressure, so no streak.");
        }

        [Test]
        public void TheAssetMatchesTheBuiltInDefaults()
        {
            // A designer who resets the asset must get the same game as one who never made it.
            ScoringTuning asset = Load<ScoringConfig>(AssetPaths.ScoringConfig).CreateTuning();
            ScoringTuning builtIn = ScoringTuning.Default;
            Assert.That(asset.ChainWindow, Is.EqualTo(builtIn.ChainWindow));
            Assert.That(asset.ChainMinimum, Is.EqualTo(builtIn.ChainMinimum));
            Assert.That(asset.ChainPerExtraFruit, Is.EqualTo(builtIn.ChainPerExtraFruit));
            Assert.That(asset.CleanCutFraction, Is.EqualTo(builtIn.CleanCutFraction));
            Assert.That(asset.StreakStepSeconds, Is.EqualTo(builtIn.StreakStepSeconds));
            Assert.That(asset.StreakSteps, Is.EqualTo(builtIn.StreakSteps));
        }

        [TestCase("Popup_Points")]
        [TestCase("Popup_CleanCut")]
        [TestCase("Popup_PerfectEdge")]
        [TestCase("Popup_Chain")]
        [TestCase("Popup_Streak")]
        public void EveryPopupStyleIsUsable(string name)
        {
            var style = Load<PopupStyle>($"{AssetPaths.PopupStyleFolder}/{name}.asset");
            Assert.That(style.FontSize, Is.GreaterThan(0f));
            Assert.That(style.Lifetime, Is.GreaterThan(style.PunchSeconds), "The pop-in has to finish before the popup ends.");
            Assert.That(style.RiseDistance, Is.GreaterThan(0f));
            Assert.That(style.PunchScale, Is.GreaterThan(0f));
            Assert.That(style.ExitFraction, Is.InRange(0f, 1f));
            Assert.That(style.TopColor, Is.Not.EqualTo(style.BottomColor), "A gradient has two colours.");
        }

        [Test]
        public void ThePopupPrefabIsAWorldSpaceTextWithThePopupOnIt()
        {
            var prefab = Load<GameObject>(AssetPaths.PopupPrefab);
            var popup = prefab.GetComponent<Popup>();
            Assert.That(popup, Is.Not.Null);
            AssertWired(popup, "_text");
            var text = (TextMeshPro)Field(popup, "_text");
            Assert.That(text.enableVertexGradient, Is.True);
            Assert.That(text.alignment, Is.EqualTo(TextAlignmentOptions.Center));
            Assert.That(text.GetComponent<MeshRenderer>().sortingOrder, Is.GreaterThan(0), "Drawn over the fruit and the halves.");
        }

        [Test]
        public void TheShinePrefabIsASpriteWithTheGlintOnIt()
        {
            var prefab = Load<GameObject>(AssetPaths.CleanCutShinePrefab);
            var shine = prefab.GetComponent<CleanCutShine>();
            Assert.That(shine, Is.Not.Null);
            AssertWired(shine, "_renderer");
            var renderer = prefab.GetComponent<SpriteRenderer>();
            Assert.That(renderer.sprite, Is.Not.Null, "The glint is on it.");
        }

        [Test]
        public void TheGlintIsAnImportedSpriteThatFadesToNothingAtTheEdge()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetPaths.GlintSprite);
            Assert.That(importer, Is.Not.Null, "Run Slice Rush > Setup > Day 8.");
            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite));

            Color32[] pixels = ScoringTextureGenerator.Glint();
            int size = ScoringTextureGenerator.GlintSize;
            Assert.That(pixels, Has.Length.EqualTo(size * size));
            Assert.That(pixels[((size / 2) * size) + (size / 2)].a, Is.GreaterThan(200), "Bright in the middle.");
            Assert.That(pixels[0].a, Is.Zero, "Nothing at the corner.");
            Assert.That(pixels[(size / 2 * size)].a, Is.LessThan(8), "The streak fades before the picture's edge.");
        }

        [Test]
        public void ThePoolConfigListsThePopupAndTheShine()
        {
            var config = Load<PoolConfig>(AssetPaths.PoolConfig);
            foreach (string path in new[] { AssetPaths.PopupPrefab, AssetPaths.CleanCutShinePrefab })
            {
                var prefab = Load<GameObject>(path);
                Assert.That(config.TryGetEntry(prefab, out PoolEntry entry), Is.True, $"{path} is not in the pool config.");
                Assert.That(entry.Max, Is.GreaterThanOrEqualTo(entry.Prewarm));
                Assert.That(entry.Prewarm, Is.GreaterThan(0), "Prewarmed, so the first chain does not allocate.");
            }
        }

        [Test]
        public void TheGameSceneHasTheScoringSystemsWired()
        {
            EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single);
            var popups = Object.FindAnyObjectByType<PopupSystem>();
            var shine = Object.FindAnyObjectByType<CleanCutShineSystem>();
            var score = Object.FindAnyObjectByType<ScorePresenter>();
            var run = Object.FindAnyObjectByType<RunController>();
            Assert.That(new Object[] { popups, shine, score, run }, Has.None.Null);

            AssertWired(popups, "_pools", "_prefab", "_bounds", "_run", "_points", "_cleanCut", "_perfectEdge", "_chain", "_streak");
            AssertWired(shine, "_pools", "_prefab", "_clock");
            AssertWired(score, "_run", "_config", "_clock", "_blade");
            AssertWired(run, "_score", "_blade");
        }

        [Test]
        public void TheStreakGaugeAndThePauseAndTheBreakdownAreInTheScene()
        {
            EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single);
            var router = Object.FindAnyObjectByType<UIRouter>();
            var pause = (GameObject)Field(router, "_pause");
            Assert.That(pause.GetComponent<PausePanel>(), Is.Not.Null);
            Assert.That(pause.activeSelf, Is.False, "The scene is saved showing the menu only.");
            AssertWired(pause.GetComponent<PausePanel>(), "_run", "_resume", "_menu");

            var gauge = Object.FindAnyObjectByType<StreakGauge>(FindObjectsInactive.Include);
            Assert.That(gauge, Is.Not.Null);
            AssertWired(gauge, "_score", "_root", "_fill", "_label");
            Assert.That(gauge.gameObject.activeSelf, Is.True, "The part that hides is the body; the gauge keeps running to show it again.");
            var root = (GameObject)Field(gauge, "_root");
            Assert.That(root, Is.Not.SameAs(gauge.gameObject));
            Assert.That(root.transform.IsChildOf(gauge.transform), Is.True);
            var fill = (Image)Field(gauge, "_fill");
            Assert.That(fill.type, Is.EqualTo(Image.Type.Filled));

            var gameOver = Object.FindAnyObjectByType<GameOverPanel>(FindObjectsInactive.Include);
            AssertWired(gameOver, "_breakdownLabels", "_breakdownValues");
        }

        [Test]
        public void ThePausePrefabHasTheTwoButtonsAndBlocksNothingElse()
        {
            var prefab = Load<GameObject>(AssetPaths.PausePrefab);
            var panel = prefab.GetComponent<PausePanel>();
            AssertWired(panel, "_resume", "_menu");
            var buttons = new HashSet<Graphic>();
            foreach (Button button in prefab.GetComponentsInChildren<Button>(true))
            {
                buttons.Add(button.targetGraphic);
            }

            foreach (Graphic graphic in prefab.GetComponentsInChildren<Graphic>(true))
            {
                if (!buttons.Contains(graphic))
                {
                    Assert.That(graphic.raycastTarget, Is.False, $"{graphic.name} blocks the pointer.");
                }
            }
        }

        [Test]
        public void TheGameOverCardHasABreakdownBesideTheStats()
        {
            var prefab = Load<GameObject>(AssetPaths.GameOverPrefab);
            var panel = prefab.GetComponent<GameOverPanel>();
            var labels = (TMP_Text)Field(panel, "_breakdownLabels");
            var values = (TMP_Text)Field(panel, "_breakdownValues");
            var stats = (TMP_Text)Field(panel, "_stats");
            Assert.That(labels.text.Split('\n'), Has.Length.EqualTo(4), "Fruit, Slice chains, Clean cuts, Streak bonus.");
            Assert.That(values.text.Split('\n'), Has.Length.EqualTo(4));
            Assert.That(labels.alignment, Is.EqualTo(TextAlignmentOptions.TopLeft));
            Assert.That(values.alignment, Is.EqualTo(TextAlignmentOptions.TopRight));
            Assert.That(labels.transform.parent, Is.SameAs(values.transform.parent), "One box, two columns.");
            Assert.That(
                labels.transform.parent.position.x, Is.GreaterThan(stats.transform.position.x),
                "The breakdown is on the right of the stats.");
        }
    }
}
