using UnityEngine;

namespace SliceRush.Data
{
    /// <summary>How things fly: gravity, how high they peak, and how they spin and vary in size.</summary>
    [CreateAssetMenu(menuName = "Slice Rush/Launch Settings", fileName = "LaunchSettings")]
    public sealed class LaunchSettings : ScriptableObject
    {
        [Header("Arc")]
        [Tooltip("Downward acceleration in world units per second squared. Higher is snappier. The screen is about 7.3 units high.")]
        [SerializeField, Min(1f)] private float _gravity = 14f;

        [Tooltip("Lowest peak, as a fraction of the screen height measured from the bottom edge.")]
        [SerializeField, Range(0.1f, 1f)] private float _minApexFraction = 0.55f;

        [Tooltip("Highest peak, as a fraction of the screen height measured from the bottom edge.")]
        [SerializeField, Range(0.1f, 1f)] private float _maxApexFraction = 0.85f;

        [Tooltip("How far below the bottom edge a launch starts, beyond the object's own radius.")]
        [SerializeField, Min(0f)] private float _spawnOffset = 0.3f;

        [Tooltip("The fastest sideways speed in world units per second. Lower keeps arcs more upright and readable.")]
        [SerializeField, Min(0f)] private float _maxHorizontalSpeed = 3.5f;

        [Header("Look")]
        [Tooltip("Smallest size multiplier.")]
        [SerializeField, Min(0.1f)] private float _minScale = 0.9f;

        [Tooltip("Largest size multiplier.")]
        [SerializeField, Min(0.1f)] private float _maxScale = 1.15f;

        [Tooltip("Slowest spin in degrees per second. The direction is random.")]
        [SerializeField, Min(0f)] private float _minSpin = 90f;

        [Tooltip("Fastest spin in degrees per second. The direction is random.")]
        [SerializeField, Min(0f)] private float _maxSpin = 360f;

        /// <summary>The arc rules.</summary>
        public LaunchTuning Tuning => new LaunchTuning(
            _gravity, _minApexFraction, _maxApexFraction, _spawnOffset, _maxHorizontalSpeed);

        /// <summary>Smallest size multiplier.</summary>
        public float MinScale => _minScale;

        /// <summary>Largest size multiplier.</summary>
        public float MaxScale => _maxScale;

        /// <summary>Slowest spin in degrees per second.</summary>
        public float MinSpin => _minSpin;

        /// <summary>Fastest spin in degrees per second.</summary>
        public float MaxSpin => _maxSpin;

        private void OnValidate()
        {
            _maxApexFraction = Mathf.Max(_maxApexFraction, _minApexFraction);
            _maxScale = Mathf.Max(_maxScale, _minScale);
            _maxSpin = Mathf.Max(_maxSpin, _minSpin);
        }
    }
}
