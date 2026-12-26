using System.Collections.Generic;
using NUnit.Framework;
using SliceRush.Data;
using SliceRush.Gameplay;
using UnityEditor;
using UnityEngine;

namespace SliceRush.Tests.EditMode
{
    public sealed class ScoringTuningTests
    {
        private ScoringConfig _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<ScoringConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        [TestCase(0, 0)]
        [TestCase(1, 0)]
        [TestCase(2, 0)]
        [TestCase(3, 3)]
        [TestCase(4, 5)]
        [TestCase(5, 8)]
        [TestCase(6, 10)]
        [TestCase(7, 12)]
        [TestCase(8, 14)]
        [TestCase(12, 22)]
        public void TheChainTableIsThreeFiveEightThenTwoPerFruit(int length, int bonus)
        {
            Assert.That(ScoringTuning.Default.ChainBonusFor(length), Is.EqualTo(bonus));
        }

        [Test]
        public void EachCutPaysWhatTheTableGrowsBy()
        {
            ScoringTuning tuning = ScoringTuning.Default;
            int paid = 0;
            for (int length = 1; length <= 10; length++)
            {
                paid += tuning.ChainIncrementFor(length);
                Assert.That(paid, Is.EqualTo(tuning.ChainBonusFor(length)), $"after {length} fruit");
            }

            Assert.That(tuning.ChainIncrementFor(3), Is.EqualTo(3));
            Assert.That(tuning.ChainIncrementFor(4), Is.EqualTo(2));
            Assert.That(tuning.ChainIncrementFor(5), Is.EqualTo(3));
            Assert.That(tuning.ChainIncrementFor(6), Is.EqualTo(2));
        }

        [Test]
        public void TheAssetDefaultsAreTheShippedTuning()
        {
            ScoringTuning fromAsset = _config.CreateTuning();
            ScoringTuning shipped = ScoringTuning.Default;

            Assert.That(fromAsset.ChainWindow, Is.EqualTo(shipped.ChainWindow));
            Assert.That(fromAsset.ChainMinimum, Is.EqualTo(shipped.ChainMinimum));
            Assert.That(fromAsset.ChainPerExtraFruit, Is.EqualTo(shipped.ChainPerExtraFruit));
            Assert.That(fromAsset.CleanCutFraction, Is.EqualTo(shipped.CleanCutFraction));
            Assert.That(fromAsset.CleanCutPoints, Is.EqualTo(shipped.CleanCutPoints));
            Assert.That(fromAsset.PerfectEdgeRun, Is.EqualTo(shipped.PerfectEdgeRun));
            Assert.That(fromAsset.PerfectEdgePoints, Is.EqualTo(shipped.PerfectEdgePoints));
            Assert.That(fromAsset.StreakStepSeconds, Is.EqualTo(shipped.StreakStepSeconds));
            Assert.That(fromAsset.StreakSteps, Is.EqualTo(shipped.StreakSteps));
            Assert.That(fromAsset.StreakInSurvival, Is.EqualTo(shipped.StreakInSurvival));
            Assert.That(fromAsset.StreakInRush, Is.EqualTo(shipped.StreakInRush));
            Assert.That(fromAsset.StreakInCalm, Is.EqualTo(shipped.StreakInCalm));
            for (int i = 0; i < shipped.ChainTiers.Count; i++)
            {
                Assert.That(fromAsset.ChainTiers[i].Count, Is.EqualTo(shipped.ChainTiers[i].Count));
                Assert.That(fromAsset.ChainTiers[i].Bonus, Is.EqualTo(shipped.ChainTiers[i].Bonus));
            }
        }

        [Test]
        public void TheShippedNumbersAreTheWorkOrdersNumbers()
        {
            ScoringTuning tuning = ScoringTuning.Default;

            Assert.That(tuning.ChainWindow, Is.EqualTo(0.25f));
            Assert.That(tuning.ChainMinimum, Is.EqualTo(3));
            Assert.That(tuning.CleanCutFraction, Is.EqualTo(0.15f));
            Assert.That(tuning.CleanCutPoints, Is.EqualTo(3));
            Assert.That(tuning.PerfectEdgeRun, Is.EqualTo(3));
            Assert.That(tuning.PerfectEdgePoints, Is.EqualTo(15));
            Assert.That(tuning.StreakStepSeconds, Is.EqualTo(15f));
            Assert.That(tuning.StreakSteps, Is.EqualTo(new[] { 1f, 1.5f, 2f, 2.5f }));
        }

        [Test]
        public void TheDefaultsAreValid()
        {
            var problems = new List<string>();

            Assert.That(_config.Validate(problems), Is.True, string.Join("; ", problems));
        }

        [Test]
        public void RaisingTheMinimumPullsTheFirstTierUpWithIt()
        {
            var serialized = new SerializedObject(_config);
            serialized.FindProperty("_chainMinimum").intValue = 4;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.That(_config.CreateTuning().ChainTiers[0].Count, Is.EqualTo(4));
        }

        [Test]
        public void ATableThatDoesNotStartAtTheMinimumIsReported()
        {
            var serialized = new SerializedObject(_config);
            serialized.FindProperty("_chainTiers").GetArrayElementAtIndex(0).FindPropertyRelative("Count").intValue = 5;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var problems = new List<string>();

            Assert.That(_config.Validate(problems), Is.False);
            Assert.That(problems, Has.Some.Contains("minimum"));
        }

        [Test]
        public void ALongerChainThatPaysLessIsReported()
        {
            var serialized = new SerializedObject(_config);
            SerializedProperty tiers = serialized.FindProperty("_chainTiers");
            tiers.GetArrayElementAtIndex(2).FindPropertyRelative("Bonus").intValue = 1;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var problems = new List<string>();

            Assert.That(_config.Validate(problems), Is.False);
            Assert.That(problems, Has.Some.Contains("pays less"));
        }

        [Test]
        public void AStreakThatGoesDownIsReported()
        {
            var serialized = new SerializedObject(_config);
            SerializedProperty steps = serialized.FindProperty("_streakSteps");
            steps.GetArrayElementAtIndex(2).floatValue = 1.2f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var problems = new List<string>();

            Assert.That(_config.Validate(problems), Is.False);
            Assert.That(problems, Has.Some.Contains("lower"));
        }

        [Test]
        public void ACalmOnlyStreakIsPossible()
        {
            var serialized = new SerializedObject(_config);
            serialized.FindProperty("_streakInSurvival").boolValue = false;
            serialized.FindProperty("_streakInCalm").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            ScoringTuning tuning = _config.CreateTuning();

            Assert.That(tuning.StreakEnabledFor(SliceRush.Core.GameMode.Survival), Is.False);
            Assert.That(tuning.StreakEnabledFor(SliceRush.Core.GameMode.Calm), Is.True);
        }

        [Test]
        public void ChainFeedbackRisesWithTheChain()
        {
            Assert.That(ChainFeedback.PitchSemitones(2), Is.EqualTo(0));
            Assert.That(ChainFeedback.PitchSemitones(3), Is.EqualTo(0));
            Assert.That(ChainFeedback.PitchSemitones(5), Is.EqualTo(2));
            Assert.That(ChainFeedback.PitchSemitones(100), Is.EqualTo(ChainFeedback.MaxSemitones));
            Assert.That(ChainFeedback.Strength(3), Is.EqualTo(SliceRush.Services.HapticStrength.Light));
            Assert.That(ChainFeedback.Strength(5), Is.EqualTo(SliceRush.Services.HapticStrength.Medium));
            Assert.That(ChainFeedback.Strength(7), Is.EqualTo(SliceRush.Services.HapticStrength.Heavy));
        }
    }
}
