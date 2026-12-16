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
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TemporarySpawner : MonoBehaviour, ISpawner
    {
        // A very long frame must not launch hundreds of fruit at once to catch up.
        private const int MaxGroupsPerFrame = 4;

        [SerializeField] private PoolRegistry _pools;
        [SerializeField] private GameplayClock _clock;
        [SerializeField] private CameraBounds _bounds;
        [SerializeField] private LaunchSettings _launchSettings;
        [SerializeField] private TemporarySpawnerSettings _settings;
        [SerializeField] private Fruit _fruitPrefab;

        [Tooltip("Start launching as soon as the scene loads. There is no menu to start it yet.")]
        [SerializeField] private bool _startOnLoad = true;

        private ObjectPool<Fruit> _pool;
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

        /// <summary>The settings the launches follow.</summary>
        public LaunchSettings LaunchSettings => _launchSettings;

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
            _nextSpawnId = 0;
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

            // Asking for the pool here makes the pool's prewarm happen while the scene loads.
            _pool = _pools.GetPool(_fruitPrefab);
            _random = new Random(_settings.Seed != 0 ? _settings.Seed : Environment.TickCount);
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
            for (int i = 0; i < count; i++)
            {
                LaunchOne();
            }
        }

        private void LaunchOne()
        {
            Fruit fruit = _pool.Get();
            if (fruit == null)
            {
                return;
            }

            LaunchTuning tuning = _launchSettings.Tuning;
            float scale = Mathf.Lerp(_launchSettings.MinScale, _launchSettings.MaxScale, (float)_random.NextDouble());
            float radius = fruit.BaseRadius * scale;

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

                _pool.Release(fruit);
                return;
            }

            float spin = Mathf.Lerp(_launchSettings.MinSpin, _launchSettings.MaxSpin, (float)_random.NextDouble());
            if (_random.Next(2) == 0)
            {
                spin = -spin;
            }

            var position = new Vector2(launch.StartX, launch.StartY);
            var velocity = new Vector2(launch.VelocityX, launch.VelocityY);
            fruit.Bind(_clock, _bounds, _pool);
            fruit.Launch(position, velocity, tuning.Gravity, spin, scale, ++_nextSpawnId);
            EventBus.Publish(new FruitLaunched(fruit.SpawnId, position, velocity));
        }
    }
}
