using System;
using System.Collections.Generic;
using SliceRush.Core;
using SliceRush.Data;
using UnityEngine;
using Random = System.Random;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Leaves a stain of juice on the background where a fruit is cut. It listens to <see cref="FruitSliced"/> and takes a
    /// pooled <see cref="Splatter"/>, turned along the swipe, at a random size and tinted with the fruit's juice colour.
    /// A stain fades away over a few seconds. There is a cap on how many there can be, and the oldest goes first.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SplatterSystem : MonoBehaviour
    {
        // In front of the background, so the stain doesn't flicker against it, and behind everything else.
        private const float PlaneGap = 0.05f;

        [SerializeField] private PoolRegistry _pools;
        [SerializeField] private Splatter _prefab;
        [SerializeField] private SliceSettings _settings;

        [Tooltip("The camera, which decides where on the background a cut at Z = 0 shows up.")]
        [SerializeField] private Camera _camera;

        [Tooltip("The background. Stains go just in front of it.")]
        [SerializeField] private Transform _background;

        private ObjectPool<Splatter> _pool;
        private Random _random;
        private int _nextOrder;

        /// <summary>The pool the stains come from, for checking how it is doing.</summary>
        public ObjectPool<Splatter> Pool => _pool;

        /// <summary>How many stains there are now.</summary>
        public int ActiveCount => _pool != null ? _pool.ActiveCount : 0;

        /// <summary>The most stains there can be: the setting, or the pool's size if that is smaller.</summary>
        public int Cap => _pool != null ? Mathf.Min(_settings.SplatterCap, _pool.Max) : 0;

        /// <summary>Replaces the random numbers that decide each stain's size, so a test can repeat a run.</summary>
        public void Reseed(int seed)
        {
            _random = new Random(seed);
        }

        private void Awake()
        {
            if (_pools == null || _prefab == null || _settings == null || _camera == null || _background == null)
            {
                GameLog.Error(LogCategory.Gameplay, "The splatter system is missing a reference. Run Slice Rush > Setup > Day 5.", this);
                enabled = false;
                return;
            }

            _pool = _pools.GetPool(_prefab);
            _random = new Random(Environment.TickCount);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<FruitSliced>(OnSliced);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<FruitSliced>(OnSliced);
        }

        private void Update()
        {
            float fade = _settings.SplatterFadeSeconds;
            float delta = Time.deltaTime;
            IReadOnlyList<Splatter> active = _pool.Active;

            // Backwards, because giving one back moves the last into its place.
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (!active[i].Advance(delta, fade))
                {
                    _pool.Release(active[i]);
                }
            }
        }

        private void OnSliced(FruitSliced sliced)
        {
            if (sliced.Splatter == null)
            {
                return;
            }

            // Make room first: at the cap, the oldest stain is the one to go.
            int cap = Cap;
            while (_pool.ActiveCount >= cap && _pool.ActiveCount > 0)
            {
                ReleaseOldest();
            }

            Splatter splatter = _pool.Get();
            if (splatter == null)
            {
                return;
            }

            // Where the line from the camera through the cut meets the background, so it shows up behind the cut.
            Vector3 cameraPosition = _camera.transform.position;
            float planeZ = _background.position.z - PlaneGap;
            float stretch = (planeZ - cameraPosition.z) / (0f - cameraPosition.z);
            var position = new Vector3(
                cameraPosition.x + (stretch * (sliced.Position.x - cameraPosition.x)),
                cameraPosition.y + (stretch * (sliced.Position.y - cameraPosition.y)),
                planeZ);

            // Further away looks smaller, so it is made bigger by the same stretch to look the size it was meant to.
            float size = Mathf.Lerp(_settings.SplatterMinScale, _settings.SplatterMaxScale, (float)_random.NextDouble());
            size *= sliced.Radius / _settings.JuiceReferenceRadius;
            float angle = Mathf.Atan2(sliced.Direction.y, sliced.Direction.x) * Mathf.Rad2Deg;
            splatter.Show(sliced.Splatter, position, angle, size * stretch, sliced.JuiceColor, _settings.SplatterStartAlpha, ++_nextOrder);
        }

        private void ReleaseOldest()
        {
            IReadOnlyList<Splatter> active = _pool.Active;
            int oldest = 0;
            for (int i = 1; i < active.Count; i++)
            {
                if (active[i].Order < active[oldest].Order)
                {
                    oldest = i;
                }
            }

            _pool.Release(active[oldest]);
        }
    }
}
