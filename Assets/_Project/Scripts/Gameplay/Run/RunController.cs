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

        [SerializeField] private SurvivalRules _rules;
        [SerializeField] private GameplayClock _clock;
        [SerializeField] private PoolRegistry _pools;
        [SerializeField] private TemporarySpawner _spawner;
        [SerializeField] private SliceDetector _detector;
        [SerializeField] private FreshnessPresenter _freshness;
        [SerializeField] private BombBlastPlayer _blast;
        [SerializeField] private BladeStun _stun;

        [Tooltip("Switched off while the run is paused, so nothing is cut. Optional.")]
        [SerializeField] private Blade _blade;

        [Tooltip("The score of the run. Optional: without it the score is always 0.")]
        [SerializeField] private ScorePresenter _score;

        private float _resumeScale = 1f;
        private bool _bombInProgress;
        private Vector2 _lastBombPosition;
        private RunEndCause _cause;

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

        /// <summary>The score of the run. Null if the scene has none.</summary>
        public ScorePresenter Score => _score;

        /// <summary>
        /// Begins a new run: puts everything back as <see cref="ResetRun"/> does, moves the game to Playing and starts
        /// the spawner. Safe to call at any time, including in the middle of a run: it starts over.
        /// </summary>
        public void StartRun()
        {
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

        /// <summary>
        /// Pauses a run that is going: gameplay time stops, so nothing flies and nothing spawns, the blade is switched off so
        /// nothing is cut, and with a game manager the game moves to Paused. Does nothing unless the run is going.
        /// </summary>
        public void Pause()
        {
            if (State != RunState.Running)
            {
                return;
            }

            State = RunState.Paused;
            _resumeScale = _clock.Scale;
            _clock.Scale = 0f;
            if (_blade != null)
            {
                _blade.enabled = false;
            }

            GameManager manager = GameManager.Instance;
            if (manager != null && manager.State == GameState.Playing)
            {
                manager.TryTransition(GameState.Paused);
            }

            EventBus.Publish(new RunPaused());
        }

        /// <summary>Carries on a paused run, with gameplay at the speed it had. Does nothing unless the run is paused.</summary>
        public void Resume()
        {
            if (State != RunState.Paused)
            {
                return;
            }

            State = RunState.Running;
            _clock.Scale = _resumeScale;
            if (_blade != null)
            {
                _blade.enabled = true;
            }

            GameManager manager = GameManager.Instance;
            if (manager != null && manager.State == GameState.Paused)
            {
                manager.TryTransition(GameState.Playing);
            }

            EventBus.Publish(new RunResumed());
        }

        /// <summary>
        /// Leaves the run for the menu: puts the play area back as <see cref="ResetRun"/> does and, with a game manager,
        /// moves the game from GameOver or Paused to the Menu. A run that is still going is ended first, as a quit.
        /// </summary>
        public void ReturnToMenu()
        {
            if (State == RunState.Paused)
            {
                Resume();
            }

            if (State == RunState.Running)
            {
                EndRun(RunEndCause.Quit);
            }

            ResetRun();
            GameManager manager = GameManager.Instance;
            if (manager != null && GameStateMachine.IsLegal(manager.State, GameState.Menu))
            {
                manager.TryTransition(GameState.Menu);
            }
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
            if (_blade != null)
            {
                _blade.enabled = true;
            }

            _freshness.ResetFreshness();
            if (_score != null)
            {
                _score.ResetScore();
            }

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
        }

        // Called by Unity when the app goes to the background (a call, the home button, the screen locking). A run that is
        // going is paused, so the player comes back to the pause card and not to a game that kept on without them. It never
        // resumes by itself: coming back is the player's choice. Focus events are not used, since the Editor loses focus often.
        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                Pause();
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

            // The best score is settled before anyone hears the run is over, so the game-over screen can say "new best".
            int score = _score != null ? _score.Total : 0;
            ScoreCommit commit = _score != null ? _score.CommitBest(Mode) : default;
            ScoreBreakdown breakdown = _score != null ? _score.Breakdown : default;
            LastResult = new RunResult(
                Mode, score, RunSeconds, FruitsSliced, FruitsMissed, BombsHit, _cause, commit.Best, commit.IsNewBest, breakdown);

            GameManager manager = GameManager.Instance;
            if (manager != null && manager.State == GameState.Playing)
            {
                manager.TryTransition(GameState.GameOver);
            }

            EventBus.Publish(new RunEnded(LastResult));
        }
    }
}
