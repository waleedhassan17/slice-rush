namespace SliceRush.Data
{
    /// <summary>What happens when a launched thing is cut. <see cref="Normal"/> and <see cref="Bomb"/> are used so far.</summary>
    public enum FruitBehaviour
    {
        /// <summary>An ordinary fruit: it scores when cut.</summary>
        Normal = 0,

        /// <summary>Punishes the player when cut: the blast takes Freshness and stuns the blade. Launched as a Bomb, not a Fruit.</summary>
        Bomb = 1,

        /// <summary>Gives the player a special effect when cut.</summary>
        PowerUp = 2,

        /// <summary>Needs more than one cut.</summary>
        MultiHit = 3,

        /// <summary>Scores extra.</summary>
        Golden = 4
    }
}
