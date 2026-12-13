using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SliceRush.Core
{
    /// <summary>
    /// Owns the game's state for the whole session. Created in the Boot scene and kept
    /// across scene loads.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed partial class GameManager : MonoBehaviour
    {
        private readonly GameStateMachine _machine = new GameStateMachine();

        /// <summary>Raised after the state changes, with the old and the new state.</summary>
        public event Action<GameState, GameState> OnStateChanged
        {
            add => _machine.StateChanged += value;
            remove => _machine.StateChanged -= value;
        }

        /// <summary>The live GameManager, or null before the Boot scene has run.</summary>
        [AutoStaticsCleanup]
        public static GameManager Instance { get; private set; }

        /// <summary>The current state.</summary>
        public GameState State => _machine.Current;

        /// <summary>
        /// Moves to a new state. An illegal move logs an error, changes nothing and returns false.
        /// </summary>
        public bool TryTransition(GameState to)
        {
            GameState from = _machine.Current;
            if (_machine.TryTransition(to))
            {
                return true;
            }

            GameLog.Error(LogCategory.Core, $"Illegal state transition {from} -> {to} ignored.", this);
            return false;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
