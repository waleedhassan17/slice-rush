using System;

namespace SliceRush.Core
{
    /// <summary>
    /// The game's state and the explicit table of legal moves between states.
    /// Plain C# with no UnityEngine dependency.
    /// </summary>
    public sealed class GameStateMachine
    {
        // The whole transition table. Anything not listed here is illegal, including
        // moving to the state the game is already in.
        private static readonly (GameState From, GameState To)[] LegalTransitions =
        {
            (GameState.Boot, GameState.Menu),
            (GameState.Menu, GameState.Playing),
            (GameState.Playing, GameState.Paused),
            (GameState.Playing, GameState.GameOver),
            (GameState.Paused, GameState.Playing),
            (GameState.Paused, GameState.Menu),
            (GameState.GameOver, GameState.Playing),
            (GameState.GameOver, GameState.Menu)
        };

        /// <summary>Raised after the state changes, with the old and the new state.</summary>
        public event Action<GameState, GameState> StateChanged;

        /// <summary>The current state. Starts as <see cref="GameState.Boot"/>.</summary>
        public GameState Current { get; private set; } = GameState.Boot;

        /// <summary>Returns whether the table allows moving from one state to another.</summary>
        public static bool IsLegal(GameState from, GameState to)
        {
            for (int i = 0; i < LegalTransitions.Length; i++)
            {
                if (LegalTransitions[i].From == from && LegalTransitions[i].To == to)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Moves to <paramref name="to"/> if the table allows it.
        /// Returns false and changes nothing if it does not.
        /// </summary>
        public bool TryTransition(GameState to)
        {
            GameState from = Current;
            if (!IsLegal(from, to))
            {
                return false;
            }

            Current = to;
            StateChanged?.Invoke(from, to);
            return true;
        }
    }
}
