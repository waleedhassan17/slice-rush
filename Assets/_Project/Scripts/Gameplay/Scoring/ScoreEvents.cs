namespace SliceRush.Gameplay
{
    /// <summary>Why the score changed.</summary>
    public enum ScoreReason
    {
        /// <summary>A run began or was reset and the score went back to 0.</summary>
        Reset = 0,

        /// <summary>A fruit was cut.</summary>
        Slice = 1
    }

    /// <summary>Published on the event bus whenever the score changes.</summary>
    public readonly struct ScoreChanged
    {
        /// <summary>Creates the event.</summary>
        public ScoreChanged(int oldScore, int newScore, ScoreReason reason)
        {
            OldScore = oldScore;
            NewScore = newScore;
            Reason = reason;
        }

        /// <summary>The score before.</summary>
        public int OldScore { get; }

        /// <summary>The score now.</summary>
        public int NewScore { get; }

        /// <summary>Why it changed.</summary>
        public ScoreReason Reason { get; }
    }
}
