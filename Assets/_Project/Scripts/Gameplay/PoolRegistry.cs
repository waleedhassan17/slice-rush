using System;
using System.Collections.Generic;
using SliceRush.Core;
using SliceRush.Data;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Owns the object pools of a scene, one per prefab, sized from a <see cref="PoolConfig"/>. A pool is
    /// made the first time it is asked for, so ask during start-up and the prewarm cost is paid while the
    /// scene loads. Every pool's objects live under the Pools root.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    [DisallowMultipleComponent]
    public sealed class PoolRegistry : MonoBehaviour
    {
        // Before the scripts that ask for pools in their own Awake.
        private const int ExecutionOrder = -90;

        // For a prefab that is missing from the config: enough to work, small enough to notice and fix.
        private const int FallbackPrewarm = 4;
        private const int FallbackMax = 32;

        [SerializeField] private PoolConfig _config;

        [Tooltip("Parent of every pool's objects. Falls back to this object if empty.")]
        [SerializeField] private Transform _poolsRoot;

        private readonly Dictionary<GameObject, IObjectPool> _pools = new Dictionary<GameObject, IObjectPool>();
        private readonly List<IObjectPool> _all = new List<IObjectPool>();

        /// <summary>How many pools exist.</summary>
        public int PoolCount => _all.Count;

        /// <summary>How many pooled objects are in use across all pools.</summary>
        public int TotalActive
        {
            get
            {
                int total = 0;
                for (int i = 0; i < _all.Count; i++)
                {
                    total += _all[i].ActiveCount;
                }

                return total;
            }
        }

        /// <summary>How many pooled objects exist across all pools, in use or not. Growing run after run means a leak.</summary>
        public int TotalObjects
        {
            get
            {
                int total = 0;
                for (int i = 0; i < _all.Count; i++)
                {
                    total += _all[i].TotalCount;
                }

                return total;
            }
        }

        /// <summary>
        /// Gets the pool for a prefab, making and prewarming it on the first call. Keep the result: this is
        /// meant for start-up, not for every frame.
        /// </summary>
        /// <exception cref="InvalidOperationException">The prefab already has a pool of a different component type.</exception>
        public ObjectPool<T> GetPool<T>(T prefab) where T : Component
        {
            if (prefab == null)
            {
                throw new ArgumentNullException(nameof(prefab));
            }

            GameObject key = prefab.gameObject;
            if (_pools.TryGetValue(key, out IObjectPool existing))
            {
                return existing as ObjectPool<T> ?? throw new InvalidOperationException(
                    $"'{key.name}' is already pooled as another component type. Ask for the same type everywhere.");
            }

            PoolEntry entry = FindEntry(key);
            Transform container = new GameObject($"Pool {key.name}").transform;
            container.SetParent(_poolsRoot != null ? _poolsRoot : transform, false);

            var pool = new ObjectPool<T>(prefab, container, entry.Prewarm, entry.Max, key.name);
            _pools.Add(key, pool);
            _all.Add(pool);
            return pool;
        }

        /// <summary>Returns every object in every pool.</summary>
        public void ReleaseAll()
        {
            for (int i = 0; i < _all.Count; i++)
            {
                _all[i].ReleaseAll();
            }
        }

        private void Awake()
        {
            ServiceLocator.Register(this);
        }

        private void OnDestroy()
        {
            ServiceLocator.Unregister(this);
            for (int i = 0; i < _all.Count; i++)
            {
                _all[i].Dispose();
            }

            _all.Clear();
            _pools.Clear();
        }

        private PoolEntry FindEntry(GameObject prefab)
        {
            if (_config != null && _config.TryGetEntry(prefab, out PoolEntry entry))
            {
                return entry;
            }

            GameLog.Warning(
                LogCategory.Gameplay,
                $"'{prefab.name}' is not in the PoolConfig. Using {FallbackPrewarm} to {FallbackMax} instances. Add it to the config.",
                this);
            return new PoolEntry(prefab, FallbackPrewarm, FallbackMax);
        }
    }
}
