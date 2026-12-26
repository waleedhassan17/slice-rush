using System;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// The Clean Cut rule: a cut whose blade passed close to the fruit's centre is worth extra, and a run of them makes a
    /// PERFECT EDGE worth more. It remembers the run between cuts, so it clears it when the score is reset.
    /// </summary>
    public sealed class CleanCutRule : ICategorisedScoreRule, IScoreRuleState
    {
        /// <summary>Where the rule runs: after the base points, before chains and the multiplier.</summary>
        public const int RuleOrder = 10;

        private readonly CleanCutTracker _tracker;
        private int _cleanPoints;
        private int _perfectPoints;

        /// <summary>Creates the rule.</summary>
        /// <param name="tracker">Decides which cuts are clean and counts them in a row.</param>
        /// <param name="cleanPoints">What a Clean Cut is worth.</param>
        /// <param name="perfectPoints">What a PERFECT EDGE is worth, on top of the Clean Cut that completes it.</param>
        public CleanCutRule(CleanCutTracker tracker, int cleanPoints, int perfectPoints)
        {
            _tracker = tracker ?? throw new ArgumentNullException(nameof(tracker));
            _cleanPoints = cleanPoints;
            _perfectPoints = perfectPoints;
        }

        /// <summary>The tracker the rule counts with.</summary>
        public CleanCutTracker Tracker => _tracker;

        /// <inheritdoc />
        public int Order => RuleOrder;

        /// <inheritdoc />
        public ScoreCategory Category => ScoreCategory.CleanCut;

        /// <summary>Changes what a Clean Cut and a PERFECT EDGE are worth.</summary>
        public void SetPoints(int cleanPoints, int perfectPoints)
        {
            _cleanPoints = cleanPoints;
            _perfectPoints = perfectPoints;
        }

        /// <inheritdoc />
        public void Apply(ref ScoreContext context)
        {
            CleanCutOutcome outcome = _tracker.Register(context.CenterOffset, context.Radius);
            switch (outcome)
            {
                case CleanCutOutcome.Clean:
                    context.Points += _cleanPoints;
                    context.Flags |= ScoreFlags.CleanCut;
                    break;
                case CleanCutOutcome.PerfectEdge:
                    context.Points += _cleanPoints + _perfectPoints;
                    context.Flags |= ScoreFlags.CleanCut | ScoreFlags.PerfectEdge;
                    break;
            }
        }

        /// <inheritdoc />
        public void ResetState()
        {
            _tracker.Reset();
        }
    }

    /// <summary>
    /// The Slice Chain rule: each cut that makes a chain longer pays what the bonus table grows by, so the bonuses of the
    /// cuts of a chain add up to exactly the table's number for its length.
    /// </summary>
    public sealed class ChainRule : ICategorisedScoreRule
    {
        /// <summary>Where the rule runs: after clean cuts, before the multiplier.</summary>
        public const int RuleOrder = 20;

        private ScoringTuning _tuning;

        /// <summary>Creates the rule.</summary>
        public ChainRule(ScoringTuning tuning)
        {
            _tuning = tuning;
        }

        /// <inheritdoc />
        public int Order => RuleOrder;

        /// <inheritdoc />
        public ScoreCategory Category => ScoreCategory.Chain;

        /// <summary>Changes the table the rule pays from.</summary>
        public void SetTuning(ScoringTuning tuning)
        {
            _tuning = tuning;
        }

        /// <inheritdoc />
        public void Apply(ref ScoreContext context)
        {
            int increment = _tuning.ChainIncrementFor(context.ChainLength);
            if (increment != 0)
            {
                context.Points += increment;
            }

            if (context.ChainLength >= _tuning.ChainMinimum)
            {
                context.Flags |= ScoreFlags.ChainStep;
            }
        }
    }

    /// <summary>
    /// The No-Drop Streak rule: scales everything the cut has earned so far by the streak's multiplier, and rounds half
    /// up. The part it adds is what the breakdown shows as the streak bonus.
    /// </summary>
    public sealed class StreakMultiplierRule : ICategorisedScoreRule
    {
        /// <summary>Where the rule runs: last, so it scales the base points, the clean cuts and the chain bonus.</summary>
        public const int RuleOrder = 30;

        private readonly StreakMultiplier _streak;

        /// <summary>Creates the rule.</summary>
        public StreakMultiplierRule(StreakMultiplier streak)
        {
            _streak = streak ?? throw new ArgumentNullException(nameof(streak));
        }

        /// <summary>The streak the rule reads.</summary>
        public StreakMultiplier Streak => _streak;

        /// <inheritdoc />
        public int Order => RuleOrder;

        /// <inheritdoc />
        public ScoreCategory Category => ScoreCategory.Multiplier;

        /// <inheritdoc />
        public void Apply(ref ScoreContext context)
        {
            float value = _streak.Value;
            context.Multiplier = value;
            if (value == 1f || context.Points <= 0)
            {
                return;
            }

            long scaled = (long)Math.Round((double)context.Points * value, MidpointRounding.AwayFromZero);
            context.Points = (int)Math.Min(int.MaxValue, scaled);
        }
    }
}
