using System;
using System.Collections.Generic;
using UnityEngine;

namespace SliceRush.Data
{
    /// <summary>How one prefab is pooled.</summary>
    [Serializable]
    public struct PoolEntry
    {
        [Tooltip("The prefab to pool. Its root must carry the component the game asks the pool for.")]
        [SerializeField] private GameObject _prefab;

        [Tooltip("How many instances are made when the pool is created. Set it to the most that are ever in use at once, so nothing is made mid-game.")]
        [SerializeField, Min(0)] private int _prewarm;

        [Tooltip("The most instances the pool will ever make. When all are in use, asking for another gets nothing.")]
        [SerializeField, Min(1)] private int _max;

        /// <summary>Creates an entry. The maximum is raised to the prewarm count if it is lower.</summary>
        public PoolEntry(GameObject prefab, int prewarm, int max)
        {
            _prefab = prefab;
            _prewarm = Mathf.Max(0, prewarm);
            _max = Mathf.Max(1, Mathf.Max(max, _prewarm));
        }

        /// <summary>The prefab to pool.</summary>
        public GameObject Prefab => _prefab;

        /// <summary>How many instances are made up front.</summary>
        public int Prewarm => _prewarm;

        /// <summary>The most instances the pool will make.</summary>
        public int Max => _max;
    }

    /// <summary>Which prefabs are pooled, and how many instances of each.</summary>
    [CreateAssetMenu(menuName = "Slice Rush/Pool Config", fileName = "PoolConfig")]
    public sealed class PoolConfig : ScriptableObject
    {
        [SerializeField] private PoolEntry[] _entries = Array.Empty<PoolEntry>();

        /// <summary>Every pooled prefab.</summary>
        public IReadOnlyList<PoolEntry> Entries => _entries;

        /// <summary>Finds the entry for a prefab. Returns false if the prefab isn't listed.</summary>
        public bool TryGetEntry(GameObject prefab, out PoolEntry entry)
        {
            for (int i = 0; i < _entries.Length; i++)
            {
                if (_entries[i].Prefab == prefab)
                {
                    entry = _entries[i];
                    return true;
                }
            }

            entry = default;
            return false;
        }

        private void OnValidate()
        {
            // The inspector's Min attributes keep each number valid, but not the two against each other.
            for (int i = 0; i < _entries.Length; i++)
            {
                _entries[i] = new PoolEntry(_entries[i].Prefab, _entries[i].Prewarm, _entries[i].Max);
            }
        }
    }
}
