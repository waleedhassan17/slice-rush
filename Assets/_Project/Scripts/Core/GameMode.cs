namespace SliceRush.Core
{
    /// <summary>The ways to play. Only Survival has rules so far.</summary>
    public enum GameMode
    {
        /// <summary>No lives: a Freshness meter drains when fruit are missed and bombs hit. The run ends at zero.</summary>
        Survival = 0,

        /// <summary>Time attack with Charms. Not built yet.</summary>
        Rush = 1,

        /// <summary>No clock, a Flow score. Not built yet.</summary>
        Calm = 2
    }
}
