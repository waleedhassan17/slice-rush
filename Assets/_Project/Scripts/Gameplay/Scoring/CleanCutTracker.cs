namespace SliceRush.Gameplay
{
    /// <summary>What a cut was, as far as Clean Cuts go.</summary>
    public enum CleanCutOutcome
    {
        /// <summary>An ordinary cut. It also ends any run of Clean Cuts.</summary>
        None = 0,

        /// <summary>The blade passed close to the centre.</summary>
        Clean = 1,

        /// <summary>A Clean Cut that was the last of a run of them.</summary>
        PerfectEdge = 2
    }

    /// <summary>
    /// Decides which cuts are Clean Cuts and counts them in a row. A cut is clean when the blade passed within a fraction
    /// of the fruit's radius from its centre. Enough Clean Cuts in a row make a PERFECT EDGE, and the count starts again
    /// from 0, so six in a row make two. Any cut that is not clean, and any bomb, ends the run. Pure C#.
    /// </summary>
    public sealed class CleanCutTracker
    {
        private float _fraction;
        private int _perfectRun;

        /// <summary>Creates a tracker.</summary>
        /// <param name="fraction">How close to the centre counts, as a fraction of the radius.</param>
        /// <param name="perfectRun">How many Clean Cuts in a row make a PERFECT EDGE.</param>
        public CleanCutTracker(float fraction, int perfectRun)
        {
            Configure(fraction, perfectRun);
        }

        /// <summary>How many Clean Cuts in a row there are now, towards the next PERFECT EDGE.</summary>
        public int Run { get; private set; }

        /// <summary>How close to the centre counts, as a fraction of the radius.</summary>
        public float Fraction => _fraction;

        /// <summary>How many Clean Cuts in a row make a PERFECT EDGE.</summary>
        public int PerfectRun => _perfectRun;

        /// <summary>Changes the numbers.</summary>
        public void Configure(float fraction, int perfectRun)
        {
            _fraction = fraction;
            _perfectRun = perfectRun < 1 ? 1 : perfectRun;
        }

        /// <summary>
        /// Whether a cut was clean: the blade passed at most <see cref="Fraction"/> of the radius from the centre. A cut
        /// whose distance is not known (negative) is never clean.
        /// </summary>
        /// <param name="centerOffset">How far from the centre the blade went, in world units. Negative if unknown.</param>
        /// <param name="radius">The fruit's radius, in world units.</param>
        public bool IsClean(float centerOffset, float radius)
        {
            return centerOffset >= 0f && radius > 0f && centerOffset <= _fraction * radius;
        }

        /// <summary>Counts a cut.</summary>
        public CleanCutOutcome Register(float centerOffset, float radius)
        {
            if (!IsClean(centerOffset, radius))
            {
                Run = 0;
                return CleanCutOutcome.None;
            }

            Run++;
            if (Run >= _perfectRun)
            {
                Run = 0;
                return CleanCutOutcome.PerfectEdge;
            }

            return CleanCutOutcome.Clean;
        }

        /// <summary>A bomb was cut: the run is over.</summary>
        public void Break()
        {
            Run = 0;
        }

        /// <summary>Back to no run, for a new run.</summary>
        public void Reset()
        {
            Run = 0;
        }
    }
}
