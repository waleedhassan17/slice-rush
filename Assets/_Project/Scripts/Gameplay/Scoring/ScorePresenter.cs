using SliceRush.Core;
using SliceRush.Services;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Connects the score to the game: it owns the <see cref="ScoreSystem"/>, scores every fruit that is cut while the
    /// run is going, publishes <see cref="ScoreChanged"/> and keeps the best score in the save file. Outside a run it
    /// ignores cuts, so nothing counts in the menu or after the game is over.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ScorePresenter : MonoBehaviour
    {
        [Tooltip("Only counts while this run is going. Optional: without it every cut counts.")]
        [SerializeField] private RunController _run;

        private ScoreSystem _system;
        private IBestScoreStore _fallbackStore;

        /// <summary>The score rules' state. Null before the scene has loaded.</summary>
        public ScoreSystem Score => _system;

        /// <summary>The score of the run so far.</summary>
        public int Total => _system != null ? _system.Total : 0;

        private bool IsCounting => _run == null || _run.State == RunState.Running;

        /// <summary>The best score of a mode, from the save file.</summary>
        public int BestOf(GameMode mode)
        {
            return Store().GetBest(mode);
        }

        /// <summary>Ends the run for the best score and keeps it if it is a new one.</summary>
        public ScoreCommit CommitBest(GameMode mode)
        {
            return _system != null ? _system.CommitBest(mode, Store()) : default;
        }

        /// <summary>Puts the score back to 0 for a new run.</summary>
        public void ResetScore()
        {
            if (_system != null)
            {
                _system.Reset();
            }
        }

        private void Awake()
        {
            _system = new ScoreSystem();
            _system.Changed += OnChanged;
        }

        private void OnDestroy()
        {
            if (_system != null)
            {
                _system.Changed -= OnChanged;
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<FruitSliced>(OnSliced);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<FruitSliced>(OnSliced);
        }

        private void OnSliced(FruitSliced sliced)
        {
            if (!IsCounting)
            {
                return;
            }

            _system.Add(new ScoreContext(sliced.FruitId, sliced.Points, sliced.SwipeId, sliced.Time));
        }

        private void OnChanged(int oldScore, int newScore, ScoreReason reason)
        {
            EventBus.Publish(new ScoreChanged(oldScore, newScore, reason));
        }

        // The save file if there is a save service, else memory, so a scene without the boot flow still works.
        private IBestScoreStore Store()
        {
            if (ServiceLocator.TryGet(out ISaveService save))
            {
                return new SaveBestScoreStore(save);
            }

            return _fallbackStore ?? (_fallbackStore = new InMemoryBestScoreStore());
        }
    }
}
