namespace SliceRush.Data
{
    /// <summary>What happens when a launched thing is cut. Only <see cref="Normal"/> is used so far.</summary>
    public enum FruitBehaviour
    {
        /// <summary>An ordinary fruit: it scores when cut.</summary>
        Normal = 0,

        /// <summary>Punishes the player when cut.</summary>
        Bomb = 1,

        /// <summary>Gives the player a special effect when cut.</summary>
        PowerUp = 2,

        /// <summary>Needs more than one cut.</summary>
        MultiHit = 3,

        /// <summary>Scores extra.</summary>
        Golden = 4
    }
}
