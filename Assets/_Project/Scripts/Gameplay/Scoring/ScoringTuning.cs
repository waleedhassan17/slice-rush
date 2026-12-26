using System;
using System.Collections.Generic;
using SliceRush.Core;

namespace SliceRush.Gameplay
{
    /// <summary>One step of the chain bonus table: a chain of at least <see cref="Count"/> fruit earns <see cref="Bonus"/> in all.</summary>
    [Serializable]
    public struct ChainTier
    {
        /// <summary>Creates a tier.</summary>
        public ChainTier(int count, int bonus)
        {
            Count = count;
            Bonus = bonus;
        }

        /// <summary>The chain length this tier starts at.</summary>
        public int Count;

        /// <summary>The bonus a chain of exactly <see cref="Count"/> fruit earns, summed over the whole chain.</summary>
        public int Bonus;
    }

    /// <summary>
    /// Every number scoring plays by, with no Unity types, so each rule is tested without a scene.
    /// <c>ScoringConfig</c> makes one from the asset the designer edits.
    /// </summary>
    public readonly struct ScoringTuning
    {
        private static readonly ChainTier[] DefaultTiers =
        {
            new ChainTier(3, 3),
            new ChainTier(4, 5),
            new ChainTier(5, 8)
        };

        private static readonly float[] DefaultSteps = { 1f, 1.5f, 2f, 2.5f };

        private readonly ChainTier[] _tiers;
        private readonly float[] _steps;

        /// <summary>The numbers the game ships with. They match the defaults of the ScoringConfig asset.</summary>
        public static ScoringTuning Default => new ScoringTuning(
            chainWindow: 0.25f, chainMinimum: 3, chainTiers: DefaultTiers, chainPerExtraFruit: 2,
            cleanCutFraction: 0.15f, cleanCutPoints: 3, perfectEdgeRun: 3, perfectEdgePoints: 15,
            streakStepSeconds: 15f, streakSteps: DefaultSteps,
            streakInSurvival: true, streakInRush: true, streakInCalm: false);

        /// <summary>Creates the numbers. Nothing is checked here: the asset checks its own numbers.</summary>
        public ScoringTuning(
            float chainWindow, int chainMinimum, ChainTier[] chainTiers, int chainPerExtraFruit,
            float cleanCutFraction, int cleanCutPoints, int perfectEdgeRun, int perfectEdgePoints,
            float streakStepSeconds, float[] streakSteps,
            bool streakInSurvival, bool streakInRush, bool streakInCalm)
        {
            ChainWindow = chainWindow;
            ChainMinimum = chainMinimum;
            _tiers = chainTiers ?? Array.Empty<ChainTier>();
            ChainPerExtraFruit = chainPerExtraFruit;
            CleanCutFraction = cleanCutFraction;
            CleanCutPoints = cleanCutPoints;
            PerfectEdgeRun = perfectEdgeRun;
            PerfectEdgePoints = perfectEdgePoints;
            StreakStepSeconds = streakStepSeconds;
            _steps = streakSteps != null && streakSteps.Length > 0 ? streakSteps : DefaultSteps;
            StreakInSurvival = streakInSurvival;
            StreakInRush = streakInRush;
            StreakInCalm = streakInCalm;
        }

        /// <summary>The longest gap between two cuts of one swipe that still joins a chain, in seconds. A gap of exactly this joins.</summary>
        public float ChainWindow { get; }

        /// <summary>How many fruit make a chain.</summary>
        public int ChainMinimum { get; }

        /// <summary>The bonus table, from the shortest chain up.</summary>
        public IReadOnlyList<ChainTier> ChainTiers => _tiers;

        /// <summary>What each fruit past the last tier adds to the chain's bonus.</summary>
        public int ChainPerExtraFruit { get; }

        /// <summary>
        /// How close to a fruit's centre the blade must pass for a Clean Cut, as a fraction of the fruit's radius.
        /// </summary>
        public float CleanCutFraction { get; }

        /// <summary>What a Clean Cut is worth.</summary>
        public int CleanCutPoints { get; }

        /// <summary>How many Clean Cuts in a row make a PERFECT EDGE.</summary>
        public int PerfectEdgeRun { get; }

        /// <summary>What a PERFECT EDGE is worth, on top of the Clean Cut that completes it.</summary>
        public int PerfectEdgePoints { get; }

        /// <summary>Seconds without a miss or a bomb that raise the multiplier one step.</summary>
        public float StreakStepSeconds { get; }

        /// <summary>The multiplier at each step, from the lowest.</summary>
        public IReadOnlyList<float> StreakSteps => _steps;

        /// <summary>Whether Survival has a No-Drop Streak.</summary>
        public bool StreakInSurvival { get; }

        /// <summary>Whether Rush has a No-Drop Streak.</summary>
        public bool StreakInRush { get; }

        /// <summary>Whether Calm has a No-Drop Streak.</summary>
        public bool StreakInCalm { get; }

        /// <summary>Whether a mode plays with the No-Drop Streak multiplier.</summary>
        public bool StreakEnabledFor(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.Rush:
                    return StreakInRush;
                case GameMode.Calm:
                    return StreakInCalm;
                default:
                    return StreakInSurvival;
            }
        }

        /// <summary>
        /// The bonus a chain of this many fruit earns in all, which is what its cuts add up to. 0 below the minimum. Up to
        /// the last tier it is that tier's bonus; past it, each extra fruit adds <see cref="ChainPerExtraFruit"/>.
        /// </summary>
        public int ChainBonusFor(int length)
        {
            if (length < ChainMinimum || _tiers.Length == 0)
            {
                return 0;
            }

            int found = -1;
            for (int i = 0; i < _tiers.Length; i++)
            {
                if (_tiers[i].Count <= length)
                {
                    found = i;
                }
            }

            if (found < 0)
            {
                return 0;
            }

            ChainTier tier = _tiers[found];
            if (found == _tiers.Length - 1 && length > tier.Count)
            {
                return tier.Bonus + ((length - tier.Count) * ChainPerExtraFruit);
            }

            return tier.Bonus;
        }

        /// <summary>What the cut that made the chain this long adds: the bonus for this length less the bonus for one fewer.</summary>
        public int ChainIncrementFor(int length)
        {
            return ChainBonusFor(length) - ChainBonusFor(length - 1);
        }
    }
}
