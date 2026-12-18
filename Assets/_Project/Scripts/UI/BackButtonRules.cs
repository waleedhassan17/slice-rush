using SliceRush.Core;

namespace SliceRush.UI
{
    /// <summary>What the Android Back button should do.</summary>
    public enum BackAction
    {
        /// <summary>Nothing. The press is ignored.</summary>
        None = 0,

        /// <summary>Leave the game.</summary>
        QuitApp = 1,

        /// <summary>Go back to the main menu.</summary>
        ReturnToMenu = 2,

        /// <summary>Carry on playing.</summary>
        Resume = 3
    }

    /// <summary>What Back does in each state of the game. Pure.</summary>
    public static class BackButtonRules
    {
        /// <summary>
        /// The menu leaves the game, the game-over screen goes to the menu and a paused game resumes. In the middle of a run
        /// Back does nothing, so a stray press can't throw a run away: pausing comes with a real pause.
        /// </summary>
        public static BackAction Decide(GameState state)
        {
            switch (state)
            {
                case GameState.Menu:
                    return BackAction.QuitApp;
                case GameState.GameOver:
                    return BackAction.ReturnToMenu;
                case GameState.Paused:
                    return BackAction.Resume;
                default:
                    return BackAction.None;
            }
        }
    }
}
