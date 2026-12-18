using System;
using System.Collections.Generic;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Lets the slice detector see the bombs of a <see cref="TemporarySpawner"/>. The spawner's own list is its fruit,
    /// so bombs get a second list that forwards to the bomb pool. It has nothing of its own: starting and stopping go
    /// to the spawner, and clearing empties the bomb pool.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BombLane : MonoBehaviour, ISpawner
    {
        [SerializeField] private TemporarySpawner _spawner;

        /// <inheritdoc />
        public bool IsSpawning => _spawner != null && _spawner.IsSpawning;

        /// <inheritdoc />
        public int ActiveCount => _spawner != null && _spawner.BombPool != null ? _spawner.BombPool.ActiveCount : 0;

        /// <inheritdoc />
        public IReadOnlyList<Launchable> Active =>
            _spawner != null && _spawner.BombPool != null ? _spawner.BombPool.Active : Array.Empty<Launchable>();

        /// <inheritdoc />
        public void StartSpawning()
        {
            _spawner?.StartSpawning();
        }

        /// <inheritdoc />
        public void StopSpawning()
        {
            _spawner?.StopSpawning();
        }

        /// <inheritdoc />
        public void ClearAll()
        {
            _spawner?.BombPool?.ReleaseAll();
        }
    }
}
