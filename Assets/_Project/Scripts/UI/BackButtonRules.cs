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
        Resume = 3,

        /// <summary>Pause the run that is going.</summary>
        Pause = 4
    }

    /// <summary>What Back does in each state of the game. Pure.</summary>
    public static class BackButtonRules
    {
        /// <summary>
        /// The menu leaves the game, the game-over screen goes to the menu, a paused game resumes and a game that is going
        /// pauses. Back never throws a run away: leaving it is a second, deliberate press on the pause screen.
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
                case GameState.Playing:
                    return BackAction.Pause;
                default:
                    return BackAction.None;
            }
        }
    }
}
