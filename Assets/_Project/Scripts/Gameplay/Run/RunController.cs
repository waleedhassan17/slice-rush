using SliceRush.Core;
using SliceRush.Data;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Owns one run from start to end. <see cref="StartRun"/> begins it, <see cref="EndRun"/> ends it and
    /// <see cref="ResetRun"/> puts the whole play area back as it was, so a new run can follow without loading the
    /// scene again. During a run it counts what the result needs, hands bombs to the blast, and when Freshness runs
    /// out it plays the ending and then publishes <see cref="RunEnded"/> and moves the game to GameOver.
    /// <para>
    /// A <see cref="GameManager"/> is optional: with none, as in a test that loads only the Game scene, it only runs
    /// the run. With one it moves the game between Menu or GameOver and Playing, when that move is legal.
    /// </para>
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    [DisallowMultipleComponent]
    public sealed class RunController : MonoBehaviour
    {
        // After the clock (-200), before the spawner and everything that reads how long the run has gone on.
        private const int ExecutionOrder = -150;

        // With a menu in front, the run waits this long after the menu appears. Until there is a real Play button.
        private const float AutoStartDelaySeconds = 0.75f;

        [SerializeField] private SurvivalRules _rules;
        [SerializeField] private GameplayClock _clock;
        [SerializeField] private PoolRegistry _pools;
        [SerializeField] private TemporarySpawner _spawner;
        [SerializeField] private SliceDetector _detector;
        [SerializeField] private FreshnessPresenter _freshness;
        [SerializeField] private BombBlastPlayer _blast;
        [SerializeField] private BladeStun _stun;

        [Tooltip("Start a run by itself when the game is ready. A stand-in for a Play button, which comes with the menus.")]
        [SerializeField] private bool _autoStart = true;

        private float _menuSeenAt = -1f;
        private bool _bombInProgress;
        private Vector2 _lastBombPosition;
        private RunEndCause _cause;
        private bool _waitingToAutoStart;

        /// <summary>The mode being played. Only Survival has rules so far.</summary>
        public GameMode Mode { get; private set; } = GameMode.Survival;

        /// <summary>Where the run is.</summary>
        public RunState State { get; private set; }

        /// <summary>True while the run is going.</summary>
        public bool IsRunning => State == RunState.Running;

        /// <summary>Seconds of gameplay time since the run started. Stops when it ends.</summary>
        public float RunSeconds { get; private set; }

        /// <summary>Whole fruit cut in this run.</summary>
        public int FruitsSliced { get; private set; }

        /// <summary>Fruit that fell off the screen uncut in this run.</summary>
        public int FruitsMissed { get; private set; }

        /// <summary>Bombs cut in this run.</summary>
        public int BombsHit { get; private set; }

        /// <summary>The result of the run that ended last. Meaningful once <see cref="State"/> is Ended.</summary>
        public RunResult LastResult { get; private set; }

        /// <summary>The rules the run plays by.</summary>
        public SurvivalRules Rules => _rules;

        /// <summary>The freshness meter the run uses.</summary>
        public FreshnessPresenter Freshness => _freshness;

        /// <summary>The blast the run uses.</summary>
        public BombBlastPlayer Blast => _blast;

        /// <summary>
        /// Begins a new run: puts everything back as <see cref="ResetRun"/> does, moves the game to Playing and starts
        /// the spawner. Safe to call at any time, including in the middle of a run: it starts over.
        /// </summary>
        public void StartRun()
        {
            _waitingToAutoStart = false;
            ResetRun();

            GameManager manager = GameManager.Instance;
            if (manager != null && (manager.State == GameState.Menu || manager.State == GameState.GameOver))
            {
                manager.TryTransition(GameState.Playing);
            }

            State = RunState.Running;
            _spawner.Restart();
            EventBus.Publish(new RunStarted(Mode));
        }

        // Handy while there is no menu: right-click the component in the Inspector while playing.
        [ContextMenu("Start Run")]
        private void StartRunFromMenu()
        {
            StartRun();
        }

        [ContextMenu("Reset Run")]
        private void ResetRunFromMenu()
        {
            ResetRun();
        }

        [ContextMenu("End Run (Quit)")]
        private void EndRunFromMenu()
        {
            EndRun(RunEndCause.Quit);
        }

        /// <summary>Stops the run from starting by itself. A test that wants a quiet scene calls it before <see cref="ResetRun"/>.</summary>
        public void CancelAutoStart()
        {
            _waitingToAutoStart = false;
        }

        /// <summary>
        /// Puts the whole play area back as it was before a run: stops the spawner, returns every pooled object
        /// (fruit, halves, bombs, juice, stains, puddles, explosions), forgets the blade, clears slow motion, freeze
        /// and stun, hides the ring, the shake and the sepia, refills Freshness and zeroes the counts. The scene is not
        /// reloaded. Afterwards the run is Idle.
        /// </summary>
        public void ResetRun()
        {
            _spawner.StopSpawning();
            _blast.CancelAll();
            _pools.ReleaseAll();
            _detector.ClearState();
            _stun.Clear();
            _clock.ResetEffects();
            _freshness.ResetFreshness();

            RunSeconds = 0f;
            FruitsSliced = 0;
            FruitsMissed = 0;
            BombsHit = 0;
            _bombInProgress = false;
            State = RunState.Idle;
            EventBus.Publish(new RunReset());
        }

        /// <summary>
        /// Ends the run for the given reason. Spawning stops at once. A bomb or empty Freshness plays its ending, and
        /// the run is over when that has played. Does nothing unless the run is going.
        /// </summary>
        /// <param name="cause">Why it ended.</param>
        public void EndRun(RunEndCause cause)
        {
            if (State != RunState.Running)
            {
                return;
            }

            State = RunState.Ending;
            _cause = cause;
            _spawner.StopSpawning();
            if (cause == RunEndCause.Quit)
            {
                Finish();
                return;
            }

            _blast.PlayGameOver(cause == RunEndCause.Bomb, _lastBombPosition);
        }

        private void Awake()
        {
            if (_rules == null || _clock == null || _pools == null || _spawner == null || _detector == null
                || _freshness == null || _blast == null || _stun == null)
            {
                GameLog.Error(LogCategory.Gameplay, "The run controller is missing a reference. Run Slice Rush > Setup > Day 6.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<FruitMissed>(OnMissed);
            EventBus.Subscribe<FruitSliced>(OnSliced);
            EventBus.Subscribe<BombHit>(OnBombHit);
            EventBus.Subscribe<FreshnessEmpty>(OnFreshnessEmpty);
            _blast.SequenceFinished += OnSequenceFinished;
            _waitingToAutoStart = _autoStart;
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<FruitMissed>(OnMissed);
            EventBus.Unsubscribe<FruitSliced>(OnSliced);
            EventBus.Unsubscribe<BombHit>(OnBombHit);
            EventBus.Unsubscribe<FreshnessEmpty>(OnFreshnessEmpty);
            if (_blast != null)
            {
                _blast.SequenceFinished -= OnSequenceFinished;
            }
        }

        private void Update()
        {
            if (State == RunState.Running)
            {
                RunSeconds += _clock.DeltaTime;
            }

            if (_waitingToAutoStart)
            {
                TryAutoStart();
            }
        }

        // With no game manager the run starts at once. With one it starts a moment after the menu is up, so the menu
        // is seen first.
        private void TryAutoStart()
        {
            GameManager manager = GameManager.Instance;
            if (manager == null)
            {
                _waitingToAutoStart = false;
                if (State == RunState.Idle)
                {
                    StartRun();
                }

                return;
            }

            if (manager.State != GameState.Menu)
            {
                return;
            }

            if (_menuSeenAt < 0f)
            {
                _menuSeenAt = FrameTime.UnscaledNow;
            }

            if (FrameTime.UnscaledNow - _menuSeenAt >= AutoStartDelaySeconds)
            {
                _waitingToAutoStart = false;
                StartRun();
            }
        }

        private void OnMissed(FruitMissed missed)
        {
            if (State == RunState.Running)
            {
                FruitsMissed++;
            }
        }

        private void OnSliced(FruitSliced sliced)
        {
            if (State == RunState.Running)
            {
                FruitsSliced++;
            }
        }

        private void OnBombHit(BombHit hit)
        {
            if (State != RunState.Running)
            {
                return;
            }

            BombsHit++;
            _lastBombPosition = hit.Position;

            // The blast takes its Freshness first. If that was the last of it, the run ends with the bomb as the cause.
            _bombInProgress = true;
            bool emptied = _freshness.ApplyBomb();
            _bombInProgress = false;
            if (!emptied)
            {
                _blast.PlayBlast(hit.Position);
            }
        }

        private void OnFreshnessEmpty(FreshnessEmpty empty)
        {
            if (State == RunState.Running)
            {
                EndRun(_bombInProgress ? RunEndCause.Bomb : RunEndCause.FreshnessEmpty);
            }
        }

        private void OnSequenceFinished(BlastKind kind)
        {
            if (kind != BlastKind.Survivable && State == RunState.Ending)
            {
                Finish();
            }
        }

        private void Finish()
        {
            State = RunState.Ended;
            LastResult = new RunResult(Mode, 0, RunSeconds, FruitsSliced, FruitsMissed, BombsHit, _cause);

            GameManager manager = GameManager.Instance;
            if (manager != null && manager.State == GameState.Playing)
            {
                manager.TryTransition(GameState.GameOver);
            }

            EventBus.Publish(new RunEnded(LastResult));
        }
    }
}
