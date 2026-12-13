namespace SliceRush.Core
{
    /// <summary>The top-level states the game can be in.</summary>
    public enum GameState
    {
        /// <summary>Services are being registered and the Game scene is loading.</summary>
        Boot = 0,

        /// <summary>The player is in the menus.</summary>
        Menu = 1,

        /// <summary>A round is running.</summary>
        Playing = 2,

        /// <summary>A round is suspended and can be resumed.</summary>
        Paused = 3,

        /// <summary>A round has ended and its result is shown.</summary>
        GameOver = 4
    }
}
