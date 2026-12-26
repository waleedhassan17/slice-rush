namespace SliceRush.Gameplay
{
    /// <summary>Where a run is, as the run controller sees it.</summary>
    public enum RunState
    {
        /// <summary>No run: nothing has started, or it was reset.</summary>
        Idle = 0,

        /// <summary>The run is going: fruit fly and Freshness counts.</summary>
        Running = 1,

        /// <summary>It has ended and the ending sequence is playing. Nothing counts any more.</summary>
        Ending = 2,

        /// <summary>The ending sequence is over, the result is published and the game is in Game Over.</summary>
        Ended = 3,

        /// <summary>The player paused a run that was going. Nothing moves, nothing is cut and nothing counts until it resumes.</summary>
        Paused = 4
    }
}
