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
            GameMode mode, int score, float durationSeconds, int fruitsSliced, int fruitsMissed, int bombsHit, RunEndCause cause,
            int best = 0, bool isNewBest = false, ScoreBreakdown breakdown = default)
        {
            Breakdown = breakdown;
            Best = best;
            IsNewBest = isNewBest;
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

        /// <summary>The score of the run.</summary>
        public int Score { get; }

        /// <summary>
        /// How the score was made up: fruit, chains, Clean Cuts and the streak bonus. The parts add up to <see cref="Score"/>.
        /// </summary>
        public ScoreBreakdown Breakdown { get; }

        /// <summary>The best score of the mode, this run included.</summary>
        public int Best { get; }

        /// <summary>True if this run beat the best score of its mode.</summary>
        public bool IsNewBest { get; }

        /// <summary>
        /// The share of the fruit that were cut, from 0 to 1: cut divided by cut plus missed. 0 if no fruit was launched
        /// that counted.
        /// </summary>
        public float Accuracy
        {
            get
            {
                int total = FruitsSliced + FruitsMissed;
                return total <= 0 ? 0f : FruitsSliced / (float)total;
            }
        }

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
