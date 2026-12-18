using System.Collections.Generic;
using NUnit.Framework;
using SliceRush.Data;
using SliceRush.Gameplay;
using UnityEngine;

namespace SliceRush.Tests.EditMode
{
    public sealed class SurvivalRulesTests
    {
        private SurvivalRules _rules;

        [SetUp]
        public void SetUp()
        {
            _rules = ScriptableObject.CreateInstance<SurvivalRules>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_rules);
        }

        [Test]
        public void TheDefaultsAreTheNumbersOfTheWorkOrder()
        {
            Assert.That(_rules.MaxFreshness, Is.EqualTo(100f));
            Assert.That(_rules.DrainSmall, Is.EqualTo(12f));
            Assert.That(_rules.DrainMedium, Is.EqualTo(18f));
            Assert.That(_rules.DrainLarge, Is.EqualTo(25f));
            Assert.That(_rules.ChainMinimum, Is.EqualTo(3));
            Assert.That(_rules.ChainRefill, Is.EqualTo(4f));
            Assert.That(_rules.BombDamage, Is.EqualTo(45f));
            Assert.That(_rules.LowThreshold, Is.EqualTo(25f));
            Assert.That(_rules.BombChance, Is.EqualTo(0.08f));
            Assert.That(_rules.NoBombSeconds, Is.EqualTo(5f));
            Assert.That(_rules.NoBombPairSeconds, Is.EqualTo(30f));
            Assert.That(_rules.FreezeSeconds, Is.EqualTo(0.25f));
            Assert.That(_rules.StunSeconds, Is.EqualTo(0.6f));
            Assert.That(_rules.FadeSeconds, Is.EqualTo(0.8f));
            Assert.That(_rules.PuddleFadeSeconds, Is.EqualTo(1f));
            Assert.That(_rules.FreezeOnGameOver, Is.True);
        }

        [Test]
        public void TheDefaultsAreValid()
        {
            var problems = new List<string>();

            Assert.That(_rules.Validate(problems), Is.True, string.Join("; ", problems));
        }

        [Test]
        public void TheFreshnessConfigMatchesTheShippedDefault()
        {
            FreshnessConfig fromAsset = _rules.CreateFreshnessConfig();
            FreshnessConfig shipped = FreshnessConfig.Default;

            Assert.That(fromAsset.Max, Is.EqualTo(shipped.Max));
            Assert.That(fromAsset.DrainSmall, Is.EqualTo(shipped.DrainSmall));
            Assert.That(fromAsset.DrainMedium, Is.EqualTo(shipped.DrainMedium));
            Assert.That(fromAsset.DrainLarge, Is.EqualTo(shipped.DrainLarge));
            Assert.That(fromAsset.SmallMaxRadius, Is.EqualTo(shipped.SmallMaxRadius));
            Assert.That(fromAsset.LargeMinRadius, Is.EqualTo(shipped.LargeMinRadius));
            Assert.That(fromAsset.ChainMinimum, Is.EqualTo(shipped.ChainMinimum));
            Assert.That(fromAsset.ChainRefill, Is.EqualTo(shipped.ChainRefill));
            Assert.That(fromAsset.ChainWindow, Is.EqualTo(shipped.ChainWindow));
            Assert.That(fromAsset.BombDamage, Is.EqualTo(shipped.BombDamage));
            Assert.That(fromAsset.LowThreshold, Is.EqualTo(shipped.LowThreshold));
        }

        [Test]
        public void TheBombRulesAndBlastTimelineUseTheAssetsNumbers()
        {
            BombSpawnRules bombs = _rules.CreateBombRules();
            BlastSequence blast = _rules.CreateBlastSequence();

            Assert.That(bombs.Chance, Is.EqualTo(0.08f));
            Assert.That(bombs.NoBombSeconds, Is.EqualTo(5f));
            Assert.That(bombs.NoPairSeconds, Is.EqualTo(30f));
            Assert.That(blast.LengthOf(BlastKind.GameOver), Is.EqualTo(0.8f).Within(1e-6f));
            Assert.That(blast.LengthOf(BlastKind.Fatal), Is.EqualTo(1.05f).Within(1e-6f));
        }

        [Test]
        public void ValidateNamesABombThatTakesNothing()
        {
            var serialized = new UnityEditor.SerializedObject(_rules);
            serialized.FindProperty("_bombDamage").floatValue = 0f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var problems = new List<string>();

            bool valid = _rules.Validate(problems);

            Assert.That(valid, Is.False);
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("bomb"));
        }

        [Test]
        public void EditingKeepsTheNumbersInStep()
        {
            var serialized = new UnityEditor.SerializedObject(_rules);
            serialized.FindProperty("_smallMaxRadius").floatValue = 0.7f;
            serialized.FindProperty("_lowThreshold").floatValue = 500f;
            serialized.FindProperty("_noBombPairSeconds").floatValue = 1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var problems = new List<string>();

            Assert.That(_rules.LargeMinRadius, Is.GreaterThan(_rules.SmallMaxRadius), "large stays above small");
            Assert.That(_rules.LowThreshold, Is.LessThanOrEqualTo(_rules.MaxFreshness), "low stays within the meter");
            Assert.That(_rules.NoBombPairSeconds, Is.GreaterThanOrEqualTo(_rules.NoBombSeconds), "pairs never come before bombs");
            Assert.That(_rules.Validate(problems), Is.False, "a low threshold at the maximum is still named");
        }
    }
}
