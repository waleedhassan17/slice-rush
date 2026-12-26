using SliceRush.Core;

namespace SliceRush.Gameplay
{
    /// <summary>Published when a run starts or restarts.</summary>
    public readonly struct RunStarted
    {
        /// <summary>Creates the event.</summary>
        public RunStarted(GameMode mode)
        {
            Mode = mode;
        }

        /// <summary>The mode being played.</summary>
        public GameMode Mode { get; }
    }

    /// <summary>
    /// Published once when a run is over, after its ending sequence has played. The game is in the GameOver state when
    /// this arrives.
    /// </summary>
    public readonly struct RunEnded
    {
        /// <summary>Creates the event.</summary>
        public RunEnded(RunResult result)
        {
            Result = result;
        }

        /// <summary>What the run added up to.</summary>
        public RunResult Result { get; }
    }

    /// <summary>Published when the player pauses a run that is going.</summary>
    public readonly struct RunPaused
    {
    }

    /// <summary>Published when a paused run goes on.</summary>
    public readonly struct RunResumed
    {
    }

    /// <summary>Published when a run is reset, after everything has been put back.</summary>
    public readonly struct RunReset
    {
    }
}
