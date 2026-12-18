using System;
using System.Collections.Generic;
using SliceRush.Core;
using SliceRush.Data;
using UnityEngine;
using Random = System.Random;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// A stand-in spawner: every so often it launches one fruit, now and then two or three, from random
    /// places below the screen. The wave designer replaces it. It runs on the gameplay clock, and with a
    /// fixed seed it launches the same fruit every time.
    /// <para>
    /// While a run is going it also launches bombs, by the <see cref="BombSpawnRules"/>: never in the first seconds,
    /// never two in a burst early on, otherwise a small chance for each launch. Bombs have their own seeded random
    /// numbers and their own pool, listed for cutting through <see cref="BombLane"/>.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TemporarySpawner : MonoBehaviour, ISpawner
    {
        // A very long frame must not launch hundreds of fruit at once to catch up.
        private const int MaxGroupsPerFrame = 4;

        // Mixed into the seed so the bombs' dice are not the fruit's dice.
        private const int BombSeedMix = 0x5BD1E995;

        [SerializeField] private PoolRegistry _pools;
        [SerializeField] private GameplayClock _clock;
        [SerializeField] private CameraBounds _bounds;
        [SerializeField] private LaunchSettings _launchSettings;
        [SerializeField] private TemporarySpawnerSettings _settings;
        [SerializeField] private Fruit _fruitPrefab;

        [Tooltip("The kinds of fruit to launch, picked by their weights. Leave empty to launch the prefab as it is.")]
        [SerializeField] private FruitCatalog _catalog;

        [Tooltip("Start launching as soon as the scene loads. Off when a RunController starts the runs.")]
        [SerializeField] private bool _startOnLoad = true;

        [Header("Bombs (optional)")]
        [Tooltip("The bomb prefab. Leave empty for a spawner that never launches bombs.")]
        [SerializeField] private Bomb _bombPrefab;

        [Tooltip("The bomb's data: its mesh, material and size. Its behaviour must be Bomb.")]
        [SerializeField] private FruitData _bombData;

        [Tooltip("When bombs may appear and how often.")]
        [SerializeField] private SurvivalRules _survivalRules;

        [Tooltip("Bombs only launch while this run is going, and the rules count the run's seconds from it.")]
        [SerializeField] private RunController _run;

        private ObjectPool<Fruit> _pool;
        private ObjectPool<Bomb> _bombPool;
        private BombSpawnRules _bombRules;
        private Random _bombRandom;
        private int _burstId;
        private WeightedRandom<FruitData> _picker;
        private Random _random;
        private float _timer;
        private int _nextSpawnId;
        private bool _warnedAboutNoSolution;

        /// <inheritdoc />
        public bool IsSpawning { get; private set; }

        /// <inheritdoc />
        public int ActiveCount => _pool != null ? _pool.ActiveCount : 0;

        /// <inheritdoc />
        public IReadOnlyList<Launchable> Active => _pool != null ? _pool.Active : Array.Empty<Launchable>();

        /// <summary>The fruit pool, for checking how it is doing.</summary>
        public ObjectPool<Fruit> Pool => _pool;

        /// <summary>The bomb pool, for checking how it is doing. Null if this spawner has no bombs.</summary>
        public ObjectPool<Bomb> BombPool => _bombPool;

        /// <summary>The data bombs are set up from. Null if this spawner has no bombs.</summary>
        public FruitData BombData => _bombData;

        /// <summary>The bomb rules in use. Null if this spawner has no bombs.</summary>
        public BombSpawnRules BombRules => _bombRules;

        /// <summary>The settings the launches follow.</summary>
        public LaunchSettings LaunchSettings => _launchSettings;

        /// <summary>The kinds of fruit it launches. Null if it launches the prefab as it is.</summary>
        public FruitCatalog Catalog => _catalog;

        /// <inheritdoc />
        public void StartSpawning()
        {
            if (IsSpawning)
            {
                return;
            }

            _timer = _settings.FirstDelay;
            IsSpawning = true;
        }

        /// <inheritdoc />
        public void StopSpawning()
        {
            IsSpawning = false;
        }

        /// <inheritdoc />
        public void ClearAll()
        {
            _pool?.ReleaseAll();
            _bombPool?.ReleaseAll();
        }

        /// <summary>Replaces the bomb rules, for example to make a test launch a bomb every time.</summary>
        public void UseBombRules(BombSpawnRules rules)
        {
            _bombRules = rules;
        }

        /// <summary>
        /// Starts again from scratch, with the seed in the spawner's settings, or a new one if that is 0. What a run
        /// calls to begin.
        /// </summary>
        public void Restart()
        {
            Restart(_settings.Seed != 0 ? _settings.Seed : Environment.TickCount);
        }

        /// <summary>
        /// Starts again from scratch with a new random seed: stops, clears the play area and starts. The same
        /// seed then gives the same launches, which tests rely on.
        /// </summary>
        public void Restart(int seed)
        {
            StopSpawning();
            ClearAll();
            _random = new Random(seed);
            _bombRandom = new Random(seed ^ BombSeedMix);
            _nextSpawnId = 0;
            _burstId = 0;
            StartSpawning();
        }

        private void Awake()
        {
            if (_pools == null || _clock == null || _bounds == null || _launchSettings == null
                || _settings == null || _fruitPrefab == null)
            {
                GameLog.Error(LogCategory.Gameplay, "The spawner is missing a reference. Run Slice Rush > Setup > Day 3.", this);
                enabled = false;
                return;
            }

            if (_catalog != null && !TryMakePicker())
            {
                enabled = false;
                return;
            }

            // Asking for the pool here makes the pool's prewarm happen while the scene loads.
            _pool = _pools.GetPool(_fruitPrefab);
            int seed = _settings.Seed != 0 ? _settings.Seed : Environment.TickCount;
            _random = new Random(seed);
            _bombRandom = new Random(seed ^ BombSeedMix);
            SetUpBombs();
        }

        // Bombs are optional: a spawner with all four parts launches them, one without launches none.
        private void SetUpBombs()
        {
            if (_bombPrefab == null || _bombData == null || _survivalRules == null)
            {
                return;
            }

            if (_bombData.Behaviour != FruitBehaviour.Bomb)
            {
                GameLog.Error(LogCategory.Gameplay, $"'{_bombData.name}' is set as the bomb data but its behaviour is not Bomb, so no bombs will launch.", this);
                return;
            }

            _bombPool = _pools.GetPool(_bombPrefab);
            _bombRules = _survivalRules.CreateBombRules();
        }

        // A catalog with a problem would launch broken fruit, so it is refused, with every problem listed.
        private bool TryMakePicker()
        {
            var problems = new List<string>();
            if (!_catalog.Validate(problems))
            {
                GameLog.Error(
                    LogCategory.Gameplay,
                    $"The fruit catalog '{_catalog.name}' has problems, so nothing will launch:\n{string.Join("\n", problems)}",
                    this);
                return false;
            }

            _picker = _catalog.CreatePicker();
            return true;
        }

        private void Start()
        {
            if (_startOnLoad)
            {
                StartSpawning();
            }
        }

        private void OnDisable()
        {
            IsSpawning = false;
        }

        private void Update()
        {
            if (!IsSpawning)
            {
                return;
            }

            _timer -= _clock.DeltaTime;
            for (int groups = 0; _timer <= 0f && groups < MaxGroupsPerFrame; groups++)
            {
                LaunchGroup();
                _timer += _settings.Interval;
            }

            if (_timer <= 0f)
            {
                // Only possible when the cap stopped the loop. The backlog is dropped, not saved up.
                _timer = _settings.Interval;
            }
        }

        private void LaunchGroup()
        {
            double roll = _random.NextDouble();
            int count = roll < _settings.TripleChance ? 3
                : roll < _settings.TripleChance + _settings.DoubleChance ? 2
                : 1;
            int burst = ++_burstId;
            int bombs = 0;
            for (int i = 0; i < count; i++)
            {
                bool isBomb = ShouldLaunchBomb(bombs);
                if (isBomb)
                {
                    bombs++;
                }

                LaunchOne(isBomb, burst);
            }
        }

        // Only while a run is going. The dice are rolled every time, so what the rules refuse doesn't change the
        // dice that come after.
        private bool ShouldLaunchBomb(int bombsInBurst)
        {
            if (_bombPool == null || _bombRules == null || _run == null)
            {
                return false;
            }

            double roll = _bombRandom.NextDouble();
            return _run.State == RunState.Running && _bombRules.ShouldLaunch(_run.RunSeconds, bombsInBurst, roll);
        }

        private void LaunchOne(bool isBomb, int burstId)
        {
            Fruit fruit = null;
            Bomb bomb = null;
            Launchable thing;
            FruitData data;
            if (isBomb)
            {
                bomb = _bombPool.Get();
                if (bomb == null)
                {
                    return;
                }

                data = _bombData;
                bomb.Configure(data);
                thing = bomb;
            }
            else
            {
                fruit = _pool.Get();
                if (fruit == null)
                {
                    return;
                }

                // Which kind it is comes first, because its size decides where it can start.
                data = _picker != null ? _picker.Pick(_random) : null;
                if (data != null)
                {
                    fruit.Configure(data);
                }

                thing = fruit;
            }

            LaunchTuning tuning = _launchSettings.Tuning;
            float minScale = data != null ? data.ScaleRange.x : _launchSettings.MinScale;
            float maxScale = data != null ? data.ScaleRange.y : _launchSettings.MaxScale;
            float scale = Mathf.Lerp(minScale, maxScale, (float)_random.NextDouble());
            float radius = thing.BaseRadius * scale;

            Rect safe = _bounds.Safe;
            Rect visible = _bounds.Visible;
            var bounds = new LaunchBounds(safe.xMin, safe.xMax, visible.yMin, visible.yMax);
            float startX = Mathf.Lerp(safe.xMin + radius, safe.xMax - radius, (float)_random.NextDouble());

            if (!LaunchSolver.TrySolve(_random, bounds, tuning, startX, radius, out LaunchResult launch))
            {
                if (!_warnedAboutNoSolution)
                {
                    _warnedAboutNoSolution = true;
                    GameLog.Error(LogCategory.Gameplay, "No launch fits the screen and the launch settings. Check the Launch Settings asset.", this);
                }

                if (isBomb)
                {
                    _bombPool.Release(bomb);
                }
                else
                {
                    _pool.Release(fruit);
                }

                return;
            }

            float minSpin = data != null ? data.SpinRange.x : _launchSettings.MinSpin;
            float maxSpin = data != null ? data.SpinRange.y : _launchSettings.MaxSpin;
            float spin = Mathf.Lerp(minSpin, maxSpin, (float)_random.NextDouble());
            if (_random.Next(2) == 0)
            {
                spin = -spin;
            }

            // Speed times m and gravity times m squared is the same arc, gone through m times as fast, so it
            // still has the same peak and still fits the screen.
            float speed = data != null ? data.LaunchSpeedMultiplier : 1f;
            var position = new Vector2(launch.StartX, launch.StartY);
            var velocity = new Vector2(launch.VelocityX, launch.VelocityY) * speed;
            if (isBomb)
            {
                bomb.Bind(_clock, _bounds, _bombPool);
            }
            else
            {
                fruit.Bind(_clock, _bounds, _pool);
            }

            thing.Launch(position, velocity, tuning.Gravity * speed * speed, spin, scale, ++_nextSpawnId);
            EventBus.Publish(new FruitLaunched(thing.SpawnId, position, velocity, isBomb ? Bomb.BombId : fruit.FruitId, burstId));
        }
    }
}
