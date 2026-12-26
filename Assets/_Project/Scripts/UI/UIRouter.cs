using System;
using SliceRush.Core;
using SliceRush.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SliceRush.UI
{
    /// <summary>
    /// Shows exactly one top-level panel for the state the game is in: the menu, the HUD, the pause screen or the game over screen
    /// (see <see cref="PanelMap"/>). With a <see cref="GameManager"/> it follows the game's state; without one, as in a
    /// scene that is played on its own, it follows the run. It also answers the Android Back button, which the Input
    /// System delivers as the Escape key (see <see cref="BackButtonRules"/>).
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    [DisallowMultipleComponent]
    public sealed class UIRouter : MonoBehaviour
    {
        // Before the views, so the panel they live in is the right one before they update.
        private const int ExecutionOrder = -40;

        [SerializeField] private RunController _run;
        [SerializeField] private GameObject _mainMenu;
        [SerializeField] private GameObject _hud;
        [SerializeField] private GameObject _gameOver;
        [SerializeField] private GameObject _pause;

        private Action<GameState, GameState> _onState;
        private GameManager _watching;
        private bool _applied;

        /// <summary>Raised when Back is pressed in the menu. If nothing listens, the app quits.</summary>
        public event Action QuitRequested;

        /// <summary>Raised after the panel on show has changed.</summary>
        public event Action<UiPanel> PanelChanged;

        /// <summary>The panel on show.</summary>
        public UiPanel Current { get; private set; } = UiPanel.None;

        /// <summary>The state of the game the panels follow.</summary>
        public GameState State
        {
            get
            {
                GameManager manager = GameManager.Instance;
                if (manager != null)
                {
                    return manager.State;
                }

                return _run != null ? PanelMap.StateForRun(_run.State) : GameState.Boot;
            }
        }

        /// <summary>
        /// What the Back button does now, and does it. Called by the Escape key, and by tests.
        /// </summary>
        /// <returns>What it did.</returns>
        public BackAction HandleBack()
        {
            BackAction action = BackButtonRules.Decide(State);
            switch (action)
            {
                case BackAction.QuitApp:
                    if (QuitRequested != null)
                    {
                        QuitRequested();
                    }
                    else
                    {
                        Quit();
                    }

                    break;
                case BackAction.ReturnToMenu:
                    _run.ReturnToMenu();
                    break;
                case BackAction.Resume:
                    _run.Resume();
                    break;
                case BackAction.Pause:
                    _run.Pause();
                    break;
            }

            return action;
        }

        /// <summary>Shows the panel the state asks for now. Called every frame, and at once when the state changes.</summary>
        public void Refresh()
        {
            UiPanel wanted = PanelMap.ForState(State);
            if (_applied && wanted == Current)
            {
                return;
            }

            // The one that goes is hidden before the one that comes is shown, so two are never up together.
            SetShown(_mainMenu, wanted == UiPanel.MainMenu);
            SetShown(_hud, wanted == UiPanel.Hud);
            SetShown(_gameOver, wanted == UiPanel.GameOver);
            SetShown(_pause, wanted == UiPanel.Pause);
            bool changed = wanted != Current;
            Current = wanted;
            _applied = true;
            if (changed && PanelChanged != null)
            {
                PanelChanged(wanted);
            }
        }

        private void Awake()
        {
            _onState = OnStateChanged;
        }

        private void OnEnable()
        {
            _applied = false;
            Watch(GameManager.Instance);
            Refresh();
        }

        private void OnDisable()
        {
            Watch(null);
        }

        private void Update()
        {
            // The game manager comes from the Boot scene and can arrive after this scene's objects.
            if (_watching != GameManager.Instance)
            {
                Watch(GameManager.Instance);
            }

            Refresh();

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                HandleBack();
            }
        }

        private void Watch(GameManager manager)
        {
            if (_watching != null)
            {
                _watching.OnStateChanged -= _onState;
            }

            _watching = manager;
            if (_watching != null)
            {
                _watching.OnStateChanged += _onState;
            }
        }

        private void OnStateChanged(GameState from, GameState to)
        {
            Refresh();
        }

        private static void SetShown(GameObject panel, bool shown)
        {
            if (panel != null && panel.activeSelf != shown)
            {
                panel.SetActive(shown);
            }
        }

        private static void Quit()
        {
#if !UNITY_EDITOR
            Application.Quit();
#endif
        }
    }
}
