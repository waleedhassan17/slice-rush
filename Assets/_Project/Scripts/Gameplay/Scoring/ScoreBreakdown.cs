using System;

namespace SliceRush.Gameplay
{
    /// <summary>Where a rule's points are filed in the score breakdown.</summary>
    public enum ScoreCategory
    {
        /// <summary>The fruit's own points. Rules that don't say are filed here.</summary>
        Base = 0,

        /// <summary>Clean Cuts and PERFECT EDGEs.</summary>
        CleanCut = 1,

        /// <summary>Slice Chains.</summary>
        Chain = 2,

        /// <summary>What the No-Drop Streak multiplier added.</summary>
        Multiplier = 3
    }

    /// <summary>
    /// A score rule that says which part of the breakdown its points belong to. A rule that doesn't implement this
    /// is filed as <see cref="ScoreCategory.Base"/>.
    /// </summary>
    public interface ICategorisedScoreRule : IScoreRule
    {
        /// <summary>Where the points this rule adds are filed.</summary>
        ScoreCategory Category { get; }
    }

    /// <summary>A score rule that remembers things between cuts, so it must forget them when a new run starts.</summary>
    public interface IScoreRuleState
    {
        /// <summary>Forgets everything it remembers.</summary>
        void ResetState();
    }

    /// <summary>
    /// How a score is made up. The four parts always add up to the score: each point a rule adds is filed under that
    /// rule's category.
    /// </summary>
    public readonly struct ScoreBreakdown
    {
        /// <summary>Creates a breakdown.</summary>
        public ScoreBreakdown(int fruit, int chains, int cleanCuts, int multiplierBonus)
        {
            Fruit = fruit;
            Chains = chains;
            CleanCuts = cleanCuts;
            MultiplierBonus = multiplierBonus;
        }

        /// <summary>Points from the fruit themselves.</summary>
        public int Fruit { get; }

        /// <summary>Points from Slice Chains.</summary>
        public int Chains { get; }

        /// <summary>Points from Clean Cuts and PERFECT EDGEs.</summary>
        public int CleanCuts { get; }

        /// <summary>Points the No-Drop Streak multiplier added on top of everything else.</summary>
        public int MultiplierBonus { get; }

        /// <summary>All four parts added up. The same as the score.</summary>
        public long Sum => (long)Fruit + Chains + CleanCuts + MultiplierBonus;

        /// <summary>This breakdown with some points filed in a category.</summary>
        public ScoreBreakdown With(ScoreCategory category, int points)
        {
            switch (category)
            {
                case ScoreCategory.CleanCut:
                    return new ScoreBreakdown(Fruit, Chains, Saturate(CleanCuts, points), MultiplierBonus);
                case ScoreCategory.Chain:
                    return new ScoreBreakdown(Fruit, Saturate(Chains, points), CleanCuts, MultiplierBonus);
                case ScoreCategory.Multiplier:
                    return new ScoreBreakdown(Fruit, Chains, CleanCuts, Saturate(MultiplierBonus, points));
                default:
                    return new ScoreBreakdown(Saturate(Fruit, points), Chains, CleanCuts, MultiplierBonus);
            }
        }

        private static int Saturate(int current, int add)
        {
            return (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, (long)current + add));
        }
    }

    /// <summary>What one cut was worth, and what it was worth for.</summary>
    public readonly struct ScoreAward
    {
        /// <summary>Creates the award.</summary>
        public ScoreAward(int points, ScoreBreakdown parts, ScoreFlags flags, int chainLength, float multiplier)
        {
            Points = points;
            Parts = parts;
            Flags = flags;
            ChainLength = chainLength;
            Multiplier = multiplier;
        }

        /// <summary>The points added to the score, never negative.</summary>
        public int Points { get; }

        /// <summary>The same points filed by what earned them.</summary>
        public ScoreBreakdown Parts { get; }

        /// <summary>What the cut turned out to be: clean, a PERFECT EDGE, part of a chain.</summary>
        public ScoreFlags Flags { get; }

        /// <summary>How long the swipe's chain was at this cut.</summary>
        public int ChainLength { get; }

        /// <summary>The streak multiplier the cut was scored with.</summary>
        public float Multiplier { get; }

        /// <summary>True if the cut was a Clean Cut.</summary>
        public bool IsCleanCut => (Flags & ScoreFlags.CleanCut) != 0;

        /// <summary>True if the cut completed a PERFECT EDGE.</summary>
        public bool IsPerfectEdge => (Flags & ScoreFlags.PerfectEdge) != 0;
    }
}
