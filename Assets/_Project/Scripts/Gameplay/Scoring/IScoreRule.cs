namespace SliceRush.Gameplay
{
    /// <summary>
    /// One step of the score pipeline. A <see cref="ScoreSystem"/> runs its rules from the lowest
    /// <see cref="Order"/> to the highest, each one seeing what the ones before it left in the context.
    /// </summary>
    public interface IScoreRule
    {
        /// <summary>Where the rule runs. Lower runs first. Rules with the same order run in the order they were added.</summary>
        int Order { get; }

        /// <summary>Changes the context, normally <see cref="ScoreContext.Points"/>.</summary>
        void Apply(ref ScoreContext context);
    }
}
