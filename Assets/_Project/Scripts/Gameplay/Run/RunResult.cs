using SliceRush.Core;

namespace SliceRush.Gameplay
{
    /// <summary>Why a run ended.</summary>
    public enum RunEndCause
    {
        /// <summary>A bomb took the last Freshness.</summary>
        Bomb = 0,

        /// <summary>Missed fruit took the last Freshness.</summary>
        FreshnessEmpty = 1,

        /// <summary>The player left the run before it ended on its own.</summary>
        Quit = 2
    }

    /// <summary>What a finished run adds up to. Published with <see cref="RunEnded"/>.</summary>
    public readonly struct RunResult
    {
        /// <summary>Creates a result.</summary>
        public RunResult(
            GameMode mode, int score, float durationSeconds, int fruitsSliced, int fruitsMissed, int bombsHit, RunEndCause cause)
        {
            Mode = mode;
            Score = score;
            DurationSeconds = durationSeconds;
            FruitsSliced = fruitsSliced;
            FruitsMissed = fruitsMissed;
            BombsHit = bombsHit;
            Cause = cause;
        }

        /// <summary>The mode that was played.</summary>
        public GameMode Mode { get; }

        /// <summary>The score. A placeholder, always 0, until scoring is built.</summary>
        public int Score { get; }

        /// <summary>How long the run lasted, in seconds of gameplay time.</summary>
        public float DurationSeconds { get; }

        /// <summary>Whole fruit that were cut. Halves and bombs are not counted.</summary>
        public int FruitsSliced { get; }

        /// <summary>Fruit that fell off the screen uncut.</summary>
        public int FruitsMissed { get; }

        /// <summary>Bombs that were cut.</summary>
        public int BombsHit { get; }

        /// <summary>Why it ended.</summary>
        public RunEndCause Cause { get; }
    }
}
