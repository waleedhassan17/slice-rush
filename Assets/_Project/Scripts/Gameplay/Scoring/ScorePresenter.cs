using SliceRush.Core;
using SliceRush.Data;
using SliceRush.Services;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Connects scoring to the game. It owns the <see cref="ScoreSystem"/> and the three things its rules lean on: the
    /// <see cref="ChainTracker"/> that groups a swipe's cuts, the <see cref="CleanCutTracker"/> that counts Clean Cuts in a
    /// row and the <see cref="StreakMultiplier"/>. It is the one place a cut is scored, so the chain's length is known
    /// before the rules run. While a run is going it listens to cuts, misses and bombs; at any other time it ignores them, so
    /// nothing counts in the menu, in a pause or after the game is over.
    /// <para>
    /// It publishes <see cref="ScoreChanged"/>, <see cref="SliceScored"/> (for the popups and the shine),
    /// <see cref="ChainExtended"/> and <see cref="ChainCompleted"/> (for the popups, and for the audio and haptics to come)
    /// and <see cref="StreakChanged"/>. It keeps the best score in the save file.
    /// </para>
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    [DisallowMultipleComponent]
    public sealed class ScorePresenter : MonoBehaviour
    {
        // After the slice detector (-30) has turned this frame's blade into cuts, so a swipe that ends inside a fruit has
        // cut it before its chain is closed.
        private const int ExecutionOrder = -20;

        [Tooltip("Only counts while this run is going. Optional: without it every cut counts.")]
        [SerializeField] private RunController _run;

        [Tooltip("The scoring numbers. Optional: without it the numbers the game ships with are used.")]
        [SerializeField] private ScoringConfig _config;

        [Tooltip("The clock the streak counts gameplay time on. Optional: without it the streak does not climb.")]
        [SerializeField] private GameplayClock _clock;

        [Tooltip("Its clock closes a chain once the window has passed with no new cut. Optional.")]
        [SerializeField] private Blade _blade;

        private ScoringTuning _tuning;
        private ScoreSystem _system;
        private ChainTracker _chains;
        private CleanCutTracker _cleanCuts;
        private StreakMultiplier _streak;
        private IBestScoreStore _fallbackStore;
        private int _endedSwipe;
        private bool _hasEndedSwipe;

        /// <summary>The score rules' state. Null before the scene has loaded.</summary>
        public ScoreSystem Score => _system;

        /// <summary>The score of the run so far.</summary>
        public int Total => _system != null ? _system.Total : 0;

        /// <summary>The score so far, filed by what earned it.</summary>
        public ScoreBreakdown Breakdown => _system != null ? _system.Breakdown : default;

        /// <summary>Groups the swipe's cuts into Slice Chains. Null before the scene has loaded.</summary>
        public ChainTracker Chains => _chains;

        /// <summary>Counts Clean Cuts in a row. Null before the scene has loaded.</summary>
        public CleanCutTracker CleanCuts => _cleanCuts;

        /// <summary>The No-Drop Streak. Null before the scene has loaded.</summary>
        public StreakMultiplier Streak => _streak;

        /// <summary>The numbers scoring plays by.</summary>
        public ScoringTuning Tuning => _tuning;

        private bool IsCounting => _run == null || _run.State == RunState.Running;

        private bool IsPaused => _run != null && _run.State == RunState.Paused;

        private GameMode Mode => _run != null ? _run.Mode : GameMode.Survival;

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

        /// <summary>Puts the score, the chain, the run of Clean Cuts and the streak back to the start for a new run.</summary>
        public void ResetScore()
        {
            if (_system == null)
            {
                return;
            }

            _system.Reset();
            _chains.Reset();
            _cleanCuts.Reset();
            _streak.Reset();
            _streak.SetEnabled(_tuning.StreakEnabledFor(Mode));
            _hasEndedSwipe = false;
        }

        private void Awake()
        {
            _tuning = _config != null ? _config.CreateTuning() : ScoringTuning.Default;
            _chains = new ChainTracker(_tuning.ChainWindow, _tuning.ChainMinimum);
            _cleanCuts = new CleanCutTracker(_tuning.CleanCutFraction, _tuning.PerfectEdgeRun);
            _streak = new StreakMultiplier(_tuning.StreakStepSeconds, _tuning.StreakSteps, _tuning.StreakEnabledFor(Mode));
            _system = new ScoreSystem(
                new BasePointsRule(),
                new CleanCutRule(_cleanCuts, _tuning.CleanCutPoints, _tuning.PerfectEdgePoints),
                new ChainRule(_tuning),
                new StreakMultiplierRule(_streak));

            _system.Changed += OnChanged;
            _chains.Completed += OnChainCompleted;
            _streak.Changed += OnStreakChanged;
        }

        private void OnDestroy()
        {
            if (_system != null)
            {
                _system.Changed -= OnChanged;
                _chains.Completed -= OnChainCompleted;
                _streak.Changed -= OnStreakChanged;
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<FruitSliced>(OnSliced);
            EventBus.Subscribe<FruitMissed>(OnMissed);
            EventBus.Subscribe<BombHit>(OnBombHit);
            EventBus.Subscribe<BladeEnded>(OnBladeEnded);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<FruitSliced>(OnSliced);
            EventBus.Unsubscribe<FruitMissed>(OnMissed);
            EventBus.Unsubscribe<BombHit>(OnBombHit);
            EventBus.Unsubscribe<BladeEnded>(OnBladeEnded);
        }

        private void Update()
        {
            // While the game is paused an open chain waits as it is. Closing it now would announce it behind the pause card,
            // where its popup is not shown. It closes in the first frame after play carries on.
            if (!IsPaused)
            {
                // A swipe that ended this frame has had all its cuts counted by now.
                if (_hasEndedSwipe)
                {
                    _hasEndedSwipe = false;
                    _chains.EndSwipe(_endedSwipe);
                }

                if (_blade != null)
                {
                    _chains.Tick(_blade.Now);
                }
            }

            if (_clock != null && IsCounting)
            {
                _streak.Advance(_clock.DeltaTime);
            }
        }

        private void OnSliced(FruitSliced sliced)
        {
            if (!IsCounting)
            {
                return;
            }

            int length = _chains.RegisterSlice(sliced.SwipeId, sliced.Time, sliced.Position);
            var context = new ScoreContext(
                sliced.FruitId, sliced.Points, sliced.SwipeId, sliced.Time, length, sliced.CenterOffset, sliced.Radius);
            int points = _system.Add(context, out ScoreAward award);

            if (length >= _tuning.ChainMinimum)
            {
                EventBus.Publish(new ChainExtended(sliced.SwipeId, length, sliced.Position));
            }

            EventBus.Publish(new SliceScored(
                sliced.Position, sliced.Direction, sliced.SwipeId, points, award.Flags, sliced.Radius,
                sliced.Velocity, sliced.Gravity, length, award.Multiplier));
        }

        private void OnMissed(FruitMissed missed)
        {
            if (IsCounting)
            {
                _streak.Penalise(StreakChangeReason.Miss);
            }
        }

        private void OnBombHit(BombHit hit)
        {
            if (!IsCounting)
            {
                return;
            }

            _chains.RegisterBreak();
            _cleanCuts.Break();
            _streak.Penalise(StreakChangeReason.Bomb);
        }

        private void OnBladeEnded(BladeEnded ended)
        {
            _endedSwipe = ended.SwipeId;
            _hasEndedSwipe = true;
        }

        private void OnChanged(int oldScore, int newScore, ScoreReason reason)
        {
            EventBus.Publish(new ScoreChanged(oldScore, newScore, reason));
        }

        private void OnChainCompleted(ChainResult result)
        {
            EventBus.Publish(new ChainCompleted(result.Count, result.Centroid, result.SwipeId, _tuning.ChainBonusFor(result.Count)));
        }

        private void OnStreakChanged(int oldStep, int newStep, StreakChangeReason reason)
        {
            EventBus.Publish(new StreakChanged(oldStep, newStep, _streak.Value, reason));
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
