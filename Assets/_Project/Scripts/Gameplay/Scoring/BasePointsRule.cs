namespace SliceRush.Gameplay
{
    /// <summary>The first rule: a cut fruit is worth its own base points.</summary>
    public sealed class BasePointsRule : IScoreRule
    {
        /// <summary>The order of the base rule. Rules that change the points sit above it.</summary>
        public const int RuleOrder = 0;

        /// <inheritdoc />
        public int Order => RuleOrder;

        /// <inheritdoc />
        public void Apply(ref ScoreContext context)
        {
            context.Points = context.BasePoints;
        }
    }
}
