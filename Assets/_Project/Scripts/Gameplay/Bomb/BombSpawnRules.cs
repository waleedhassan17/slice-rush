namespace SliceRush.Gameplay
{
    /// <summary>
    /// When a bomb may be launched. Plain arithmetic: the caller supplies the dice roll, so a test can set it.
    /// <list type="bullet">
    /// <item><description>Never in the first <c>noBombSeconds</c> of a run.</description></item>
    /// <item><description>Never a second bomb in one burst before <c>noPairSeconds</c> of the run.</description></item>
    /// <item><description>Otherwise a roll below <c>chance</c> makes the next launch a bomb.</description></item>
    /// </list>
    /// </summary>
    public sealed class BombSpawnRules
    {
        private readonly float _chance;
        private readonly float _noBombSeconds;
        private readonly float _noPairSeconds;

        /// <summary>Creates the rules.</summary>
        /// <param name="chance">The chance of a bomb for each launch, from 0 to 1.</param>
        /// <param name="noBombSeconds">Run seconds at the start with no bombs.</param>
        /// <param name="noPairSeconds">Run seconds before two bombs may share a burst.</param>
        public BombSpawnRules(float chance, float noBombSeconds, float noPairSeconds)
        {
            _chance = chance;
            _noBombSeconds = noBombSeconds;
            _noPairSeconds = noPairSeconds;
        }

        /// <summary>The chance of a bomb for each launch once the gates are open.</summary>
        public float Chance => _chance;

        /// <summary>Run seconds at the start with no bombs.</summary>
        public float NoBombSeconds => _noBombSeconds;

        /// <summary>Run seconds before two bombs may share a burst.</summary>
        public float NoPairSeconds => _noPairSeconds;

        /// <summary>True if the gates are open for a bomb: the start is over and, if the burst has one, pairs are allowed.</summary>
        /// <param name="runSeconds">Seconds of gameplay time since the run started.</param>
        /// <param name="bombsInBurst">Bombs already chosen for the burst being built.</param>
        public bool MayLaunch(float runSeconds, int bombsInBurst)
        {
            if (runSeconds < _noBombSeconds)
            {
                return false;
            }

            return bombsInBurst <= 0 || runSeconds >= _noPairSeconds;
        }

        /// <summary>True if this launch is a bomb.</summary>
        /// <param name="runSeconds">Seconds of gameplay time since the run started.</param>
        /// <param name="bombsInBurst">Bombs already chosen for the burst being built.</param>
        /// <param name="roll">A random number from 0 up to but not including 1.</param>
        public bool ShouldLaunch(float runSeconds, int bombsInBurst, double roll)
        {
            return MayLaunch(runSeconds, bombsInBurst) && roll < _chance;
        }
    }
}
