using UnityEngine;

namespace SliceRush.Data
{
    /// <summary>Timing for the temporary spawner. Goes away when the wave designer replaces it.</summary>
    [CreateAssetMenu(menuName = "Slice Rush/Temporary Spawner Settings", fileName = "TemporarySpawnerSettings")]
    public sealed class TemporarySpawnerSettings : ScriptableObject
    {
        [Tooltip("Seconds of gameplay time between launches.")]
        [SerializeField, Min(0.05f)] private float _interval = 0.8f;

        [Tooltip("Seconds before the first launch after spawning starts.")]
        [SerializeField, Min(0f)] private float _firstDelay = 0.4f;

        [Tooltip("Chance that a launch is two fruit at once.")]
        [SerializeField, Range(0f, 1f)] private float _doubleChance = 0.18f;

        [Tooltip("Chance that a launch is three fruit at once. Together with the double chance it can't pass 1.")]
        [SerializeField, Range(0f, 1f)] private float _tripleChance = 0.07f;

        [Tooltip("Random seed. 0 picks a new one every time, so every round differs.")]
        [SerializeField] private int _seed;

        /// <summary>Seconds of gameplay time between launches.</summary>
        public float Interval => _interval;

        /// <summary>Seconds before the first launch.</summary>
        public float FirstDelay => _firstDelay;

        /// <summary>Chance of two fruit at once.</summary>
        public float DoubleChance => _doubleChance;

        /// <summary>Chance of three fruit at once.</summary>
        public float TripleChance => _tripleChance;

        /// <summary>The random seed. 0 means pick one.</summary>
        public int Seed => _seed;

        private void OnValidate()
        {
            _tripleChance = Mathf.Min(_tripleChance, 1f - _doubleChance);
        }
    }
}
