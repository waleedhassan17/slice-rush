using System;
using System.Collections.Generic;
using SliceRush.Gameplay;
using UnityEngine;

namespace SliceRush.Data
{
    /// <summary>
    /// Every number of scoring depth in one asset: how Slice Chains pay, what a Clean Cut and a PERFECT EDGE are
    /// worth and how close to the centre the blade must pass, and how the No-Drop Streak climbs and which modes have it.
    /// Change them here, not in code.
    /// </summary>
    [CreateAssetMenu(fileName = "ScoringConfig", menuName = "Slice Rush/Scoring Config")]
    public sealed class ScoringConfig : ScriptableObject
    {
        [Header("Slice Chain")]
        [Tooltip("The longest gap between two cuts of one swipe that still joins a chain, in seconds. A gap of exactly this joins.")]
        [SerializeField, Min(0.05f)] private float _chainWindow = 0.25f;

        [Tooltip("How many fruit one swipe must cut to make a chain.")]
        [SerializeField, Min(2)] private int _chainMinimum = 3;

        [Tooltip("What a chain of at least this many fruit earns in all. The first tier must start at the minimum.")]
        [SerializeField] private ChainTier[] _chainTiers =
        {
            new ChainTier(3, 3),
            new ChainTier(4, 5),
            new ChainTier(5, 8)
        };

        [Tooltip("What each fruit past the last tier adds to the chain's bonus.")]
        [SerializeField, Min(0)] private int _chainPerExtraFruit = 2;

        [Header("Clean Cut")]
        [Tooltip("The blade must pass within this fraction of the fruit's radius from its centre. 0.15 is within 15%.")]
        [SerializeField, Range(0.01f, 1f)] private float _cleanCutFraction = 0.15f;

        [Tooltip("What a Clean Cut is worth.")]
        [SerializeField, Min(0)] private int _cleanCutPoints = 3;

        [Tooltip("How many Clean Cuts in a row make a PERFECT EDGE.")]
        [SerializeField, Min(2)] private int _perfectEdgeRun = 3;

        [Tooltip("What a PERFECT EDGE is worth, on top of the Clean Cut that completes it.")]
        [SerializeField, Min(0)] private int _perfectEdgePoints = 15;

        [Header("No-Drop Streak")]
        [Tooltip("Seconds without a missed fruit or a cut bomb that raise the multiplier one step.")]
        [SerializeField, Min(1f)] private float _streakStepSeconds = 15f;

        [Tooltip("The multiplier at each step, lowest first. The last one is the cap. A miss or a bomb drops one step.")]
        [SerializeField] private float[] _streakSteps = { 1f, 1.5f, 2f, 2.5f };

        [Tooltip("Whether Survival has the streak.")]
        [SerializeField] private bool _streakInSurvival = true;

        [Tooltip("Whether Rush has the streak.")]
        [SerializeField] private bool _streakInRush = true;

        [Tooltip("Whether Calm has the streak. Calm has no pressure to build a streak against, so it is off.")]
        [SerializeField] private bool _streakInCalm;

        /// <summary>The longest gap that still joins a chain, in seconds.</summary>
        public float ChainWindow => _chainWindow;

        /// <summary>How many fruit make a chain.</summary>
        public int ChainMinimum => _chainMinimum;

        /// <summary>How close to the centre counts as a Clean Cut, as a fraction of the radius.</summary>
        public float CleanCutFraction => _cleanCutFraction;

        /// <summary>Seconds without a miss or a bomb that raise the multiplier one step.</summary>
        public float StreakStepSeconds => _streakStepSeconds;

        /// <summary>The numbers for the scoring rules.</summary>
        public ScoringTuning CreateTuning()
        {
            return new ScoringTuning(
                _chainWindow, _chainMinimum, (ChainTier[])_chainTiers.Clone(), _chainPerExtraFruit,
                _cleanCutFraction, _cleanCutPoints, _perfectEdgeRun, _perfectEdgePoints,
                _streakStepSeconds, (float[])_streakSteps.Clone(),
                _streakInSurvival, _streakInRush, _streakInCalm);
        }

        /// <summary>Adds a line to <paramref name="problems"/> for each number that makes no sense together with the others.</summary>
        /// <returns>True if nothing is wrong.</returns>
        public bool Validate(List<string> problems)
        {
            int before = problems.Count;
            if (_chainTiers == null || _chainTiers.Length == 0)
            {
                problems.Add("The chain table needs at least one tier.");
            }
            else
            {
                if (_chainTiers[0].Count != _chainMinimum)
                {
                    problems.Add($"The first chain tier ({_chainTiers[0].Count}) must start at the minimum chain ({_chainMinimum}).");
                }

                for (int i = 1; i < _chainTiers.Length; i++)
                {
                    if (_chainTiers[i].Count <= _chainTiers[i - 1].Count)
                    {
                        problems.Add($"Chain tier {i + 1} ({_chainTiers[i].Count}) must be a longer chain than tier {i} ({_chainTiers[i - 1].Count}).");
                    }

                    if (_chainTiers[i].Bonus < _chainTiers[i - 1].Bonus)
                    {
                        problems.Add($"Chain tier {i + 1} pays less ({_chainTiers[i].Bonus}) than tier {i} ({_chainTiers[i - 1].Bonus}): a longer chain must not pay less.");
                    }
                }
            }

            if (_streakSteps == null || _streakSteps.Length == 0)
            {
                problems.Add("The streak needs at least one step.");
            }
            else
            {
                if (_streakSteps[0] != 1f)
                {
                    problems.Add($"The first streak step ({_streakSteps[0]}) should be 1, so a run with no streak scores normally.");
                }

                for (int i = 1; i < _streakSteps.Length; i++)
                {
                    if (_streakSteps[i] < _streakSteps[i - 1])
                    {
                        problems.Add($"Streak step {i + 1} ({_streakSteps[i]}) is lower than step {i} ({_streakSteps[i - 1]}).");
                    }
                }
            }

            return problems.Count == before;
        }

        [ContextMenu("Validate")]
        private void ValidateFromMenu()
        {
            var problems = new List<string>();
            if (Validate(problems))
            {
                Debug.Log($"The scoring config '{name}' is fine.", this);
                return;
            }

            for (int i = 0; i < problems.Count; i++)
            {
                Debug.LogWarning($"Scoring config '{name}': {problems[i]}", this);
            }
        }

        private void OnValidate()
        {
            if (_chainTiers != null && _chainTiers.Length > 0)
            {
                _chainTiers[0].Count = Math.Max(_chainTiers[0].Count, _chainMinimum);
            }
        }
    }
}
