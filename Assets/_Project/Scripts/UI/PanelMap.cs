using SliceRush.Core;
using SliceRush.Gameplay;

namespace SliceRush.UI
{
    /// <summary>The top-level panels of the Game scene. Exactly one is shown at a time, or none.</summary>
    public enum UiPanel
    {
        /// <summary>Nothing: the game is still starting.</summary>
        None = 0,

        /// <summary>The main menu.</summary>
        MainMenu = 1,

        /// <summary>The in-game display: score, Freshness and the pause button.</summary>
        Hud = 2,

        /// <summary>The game-over screen.</summary>
        GameOver = 3,

        /// <summary>The pause screen: resume or leave the run.</summary>
        Pause = 4
    }

    /// <summary>Which panel goes with which state of the game. Pure.</summary>
    public static class PanelMap
    {
        /// <summary>The one panel shown in a game state.</summary>
        public static UiPanel ForState(GameState state)
        {
            switch (state)
            {
                case GameState.Menu:
                    return UiPanel.MainMenu;
                case GameState.Playing:
                    return UiPanel.Hud;
                case GameState.Paused:
                    return UiPanel.Pause;
                case GameState.GameOver:
                    return UiPanel.GameOver;
                default:
                    return UiPanel.None;
            }
        }

        /// <summary>
        /// The game state a run is in, for a scene that has no game manager (the Game scene played on its own): no run
        /// is the menu, a run that is going or ending is playing, a paused run is paused and a finished run is game over.
        /// </summary>
        public static GameState StateForRun(RunState state)
        {
            switch (state)
            {
                case RunState.Running:
                case RunState.Ending:
                    return GameState.Playing;
                case RunState.Paused:
                    return GameState.Paused;
                case RunState.Ended:
                    return GameState.GameOver;
                default:
                    return GameState.Menu;
            }
        }
    }
}
