namespace SliceRush.Gameplay
{
    /// <summary>
    /// What a score rule sees and may change for one scoring event. The rules run in order: the first sets the points
    /// from the fruit's base points, and later rules (combos, multipliers, clean cuts) add to or scale
    /// <see cref="Points"/>.
    /// </summary>
    public struct ScoreContext
    {
        /// <summary>Creates a context for a fruit that was cut.</summary>
        /// <param name="fruitId">Which kind of fruit it was.</param>
        /// <param name="basePoints">The fruit's own points, from its data.</param>
        /// <param name="swipeId">The swipe that cut it.</param>
        /// <param name="time">When it was cut, on the blade's clock.</param>
        public ScoreContext(string fruitId, int basePoints, int swipeId, double time)
        {
            FruitId = fruitId;
            BasePoints = basePoints;
            SwipeId = swipeId;
            Time = time;
            Points = 0;
        }

        /// <summary>Which kind of fruit it was.</summary>
        public string FruitId { get; }

        /// <summary>The fruit's own points. Rules read this and don't change it.</summary>
        public int BasePoints { get; }

        /// <summary>The swipe that cut it.</summary>
        public int SwipeId { get; }

        /// <summary>When it was cut.</summary>
        public double Time { get; }

        /// <summary>The points this event is worth so far. Starts at 0. Rules change it.</summary>
        public int Points { get; set; }
    }
}
