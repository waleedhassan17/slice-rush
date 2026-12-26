using System;

namespace SliceRush.Gameplay
{
    /// <summary>What a cut did for the score, besides its points. Rules set the flags they apply.</summary>
    [Flags]
    public enum ScoreFlags
    {
        /// <summary>Nothing special.</summary>
        None = 0,

        /// <summary>The blade passed close to the fruit's centre.</summary>
        CleanCut = 1,

        /// <summary>The cut completed a run of Clean Cuts.</summary>
        PerfectEdge = 2,

        /// <summary>The cut is part of a Slice Chain: it made the chain long enough to count, or longer.</summary>
        ChainStep = 4
    }

    /// <summary>
    /// What a score rule sees and may change for one scoring event. The rules run in order: the first sets the points
    /// from the fruit's base points, and later rules (clean cuts, chains, the streak multiplier) add to or scale
    /// <see cref="Points"/>.
    /// </summary>
    public struct ScoreContext
    {
        /// <summary>Creates a context for a fruit that was cut.</summary>
        /// <param name="fruitId">Which kind of fruit it was.</param>
        /// <param name="basePoints">The fruit's own points, from its data.</param>
        /// <param name="swipeId">The swipe that cut it.</param>
        /// <param name="time">When it was cut, on the blade's clock.</param>
        /// <param name="chainLength">How many fruit the swipe's chain has cut so far, this one included. 0 or 1 if none.</param>
        /// <param name="centerOffset">How far from the fruit's centre the blade passed, in world units. Negative if unknown.</param>
        /// <param name="radius">The fruit's radius, in world units.</param>
        public ScoreContext(
            string fruitId, int basePoints, int swipeId, double time,
            int chainLength = 0, float centerOffset = -1f, float radius = 0f)
        {
            FruitId = fruitId;
            BasePoints = basePoints;
            SwipeId = swipeId;
            Time = time;
            ChainLength = chainLength;
            CenterOffset = centerOffset;
            Radius = radius;
            Points = 0;
            Flags = ScoreFlags.None;
            Multiplier = 1f;
        }

        /// <summary>Which kind of fruit it was.</summary>
        public string FruitId { get; }

        /// <summary>The fruit's own points. Rules read this and don't change it.</summary>
        public int BasePoints { get; }

        /// <summary>The swipe that cut it.</summary>
        public int SwipeId { get; }

        /// <summary>When it was cut.</summary>
        public double Time { get; }

        /// <summary>How many fruit the swipe's chain has cut so far, this one included. Rules read this.</summary>
        public int ChainLength { get; }

        /// <summary>How far from the fruit's centre the blade passed, in world units. Negative if unknown.</summary>
        public float CenterOffset { get; }

        /// <summary>The fruit's radius, in world units.</summary>
        public float Radius { get; }

        /// <summary>The points this event is worth so far. Starts at 0. Rules change it.</summary>
        public int Points { get; set; }

        /// <summary>What the rules found out about the cut. Rules add the flags that apply.</summary>
        public ScoreFlags Flags { get; set; }

        /// <summary>The streak multiplier that was applied. 1 until the multiplier rule runs.</summary>
        public float Multiplier { get; set; }
    }
}
