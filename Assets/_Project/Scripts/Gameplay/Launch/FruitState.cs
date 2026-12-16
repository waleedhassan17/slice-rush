namespace SliceRush.Gameplay
{
    /// <summary>What a fruit is doing.</summary>
    public enum FruitState
    {
        /// <summary>Taken from the pool but not launched yet. Also the state of a fruit that is back in the pool.</summary>
        Waiting = 0,

        /// <summary>In the air.</summary>
        Flying = 1,

        /// <summary>Cut by the blade.</summary>
        Sliced = 2,

        /// <summary>Fell back below the screen without being cut.</summary>
        Missed = 3
    }
}
