using System;
using System.Collections.Generic;
using SliceRush.Core;

namespace SliceRush.Gameplay
{
    /// <summary>What happened to the best score when a run ended.</summary>
    public readonly struct ScoreCommit
    {
        /// <summary>Creates the result.</summary>
        public ScoreCommit(int score, int previousBest, int best, bool isNewBest)
        {
            Score = score;
            PreviousBest = previousBest;
            Best = best;
            IsNewBest = isNewBest;
        }

        /// <summary>The score of the run.</summary>
        public int Score { get; }

        /// <summary>The best before this run.</summary>
        public int PreviousBest { get; }

        /// <summary>The best now.</summary>
        public int Best { get; }

        /// <summary>True if this run beat the best. Matching it is not beating it.</summary>
        public bool IsNewBest { get; }
    }

    /// <summary>
    /// The score of a run. Pure C#. Each scoring event goes through a pipeline of <see cref="IScoreRule"/> in order of
    /// their <see cref="IScoreRule.Order"/>, so combos, multipliers and clean cuts can be plugged in without
    /// changing this class. The total never goes below 0.
    /// </summary>
    public sealed class ScoreSystem
    {
        private readonly List<IScoreRule> _rules = new List<IScoreRule>();

        // What each rule's points are filed as and whether it has state to forget, found once when it is added so a cut
        // costs no type checks.
        private readonly List<ScoreCategory> _categories = new List<ScoreCategory>();
        private readonly List<IScoreRuleState> _states = new List<IScoreRuleState>();
        private ScoreBreakdown _breakdown;

        /// <summary>Creates a system with the base rule, which makes a fruit worth its own points.</summary>
        public ScoreSystem()
            : this(new BasePointsRule())
        {
        }

        /// <summary>Creates a system with the given rules.</summary>
        public ScoreSystem(params IScoreRule[] rules)
        {
            if (rules != null)
            {
                for (int i = 0; i < rules.Length; i++)
                {
                    AddRule(rules[i]);
                }
            }
        }

        /// <summary>Raised after the score changes, with the old and the new score and the reason.</summary>
        public event Action<int, int, ScoreReason> Changed;

        /// <summary>The score of the run so far.</summary>
        public int Total { get; private set; }

        /// <summary>The rules, in the order they run.</summary>
        public IReadOnlyList<IScoreRule> Rules => _rules;

        /// <summary>The score so far, filed by what earned it. Its parts always add up to <see cref="Total"/>.</summary>
        public ScoreBreakdown Breakdown => _breakdown;

        /// <summary>
        /// Adds a rule. It goes after every rule with a lower or equal order, so the order it is added in breaks ties.
        /// </summary>
        public void AddRule(IScoreRule rule)
        {
            if (rule == null)
            {
                throw new ArgumentNullException(nameof(rule));
            }

            int index = _rules.Count;
            while (index > 0 && _rules[index - 1].Order > rule.Order)
            {
                index--;
            }

            _rules.Insert(index, rule);
            _categories.Insert(index, rule is ICategorisedScoreRule categorised ? categorised.Category : ScoreCategory.Base);
            if (rule is IScoreRuleState state)
            {
                _states.Add(state);
            }
        }

        /// <summary>Scores one cut fruit: runs the rules and adds what they leave.</summary>
        /// <returns>The points awarded, never negative.</returns>
        public int Add(in ScoreContext context)
        {
            return Add(in context, out _);
        }

        /// <summary>
        /// Scores one cut fruit and says what it was worth for. The points each rule adds are filed under that rule's
        /// category, so the award's parts add up to its points.
        /// </summary>
        /// <param name="context">The cut.</param>
        /// <param name="award">What the cut earned, and what it was.</param>
        /// <returns>The points awarded, never negative.</returns>
        public int Add(in ScoreContext context, out ScoreAward award)
        {
            ScoreContext working = context;
            var parts = new ScoreBreakdown(0, 0, 0, 0);
            for (int i = 0; i < _rules.Count; i++)
            {
                int before = working.Points;
                _rules[i].Apply(ref working);
                int added = working.Points - before;
                if (added != 0)
                {
                    parts = parts.With(_categories[i], added);
                }
            }

            int points = Math.Max(0, working.Points);
            if (points == 0)
            {
                award = new ScoreAward(0, default, working.Flags, context.ChainLength, working.Multiplier);
                return 0;
            }

            _breakdown = _breakdown.With(ScoreCategory.Base, parts.Fruit)
                .With(ScoreCategory.CleanCut, parts.CleanCuts)
                .With(ScoreCategory.Chain, parts.Chains)
                .With(ScoreCategory.Multiplier, parts.MultiplierBonus);

            int old = Total;
            Total = (int)Math.Min(int.MaxValue, (long)old + points);
            award = new ScoreAward(points, parts, working.Flags, context.ChainLength, working.Multiplier);
            Changed?.Invoke(old, Total, ScoreReason.Slice);
            return points;
        }

        /// <summary>Puts the score back to 0 for a new run. Raises <see cref="Changed"/> only if it was not 0 already.</summary>
        public void Reset()
        {
            for (int i = 0; i < _states.Count; i++)
            {
                _states[i].ResetState();
            }

            _breakdown = default;
            int old = Total;
            Total = 0;
            if (old != 0)
            {
                Changed?.Invoke(old, 0, ScoreReason.Reset);
            }
        }

        /// <summary>
        /// Ends the run for the best score: if the score is higher than the best of the mode, the store keeps it.
        /// </summary>
        /// <param name="mode">The mode that was played.</param>
        /// <param name="store">Where the bests are kept.</param>
        public ScoreCommit CommitBest(GameMode mode, IBestScoreStore store)
        {
            if (store == null)
            {
                throw new ArgumentNullException(nameof(store));
            }

            int previous = store.GetBest(mode);
            if (Total > previous)
            {
                store.SetBest(mode, Total);
                return new ScoreCommit(Total, previous, Total, true);
            }

            return new ScoreCommit(Total, previous, previous, false);
        }
    }
}
