using UnityEngine;

namespace SliceRush.Data
{
    /// <summary>How the blade feels and looks. Changes made while playing take effect at once.</summary>
    [CreateAssetMenu(menuName = "Slice Rush/Blade Settings", fileName = "BladeSettings")]
    public sealed class BladeSettings : ScriptableObject
    {
        private const float LowestSensitivity = 0.5f;
        private const float HighestSensitivity = 2f;

        [Header("Cutting")]
        [Tooltip("World units per second the blade must exceed to cut. The screen is about 7.3 units high.")]
        [SerializeField, Min(0.1f)] private float _minCutSpeed = 10f;

        [Tooltip("Cutting stops below this share of the speed that starts it, so it can't flicker on and off.")]
        [SerializeField, Range(0.1f, 1f)] private float _stopCutRatio = 0.7f;

        [Tooltip("Seconds over which the speed is averaged. Higher is steadier, lower reacts sooner.")]
        [SerializeField, Range(0f, 0.2f)] private float _smoothingTime = 0.025f;

        [Tooltip("Seconds without a new sample before the finger counts as still.")]
        [SerializeField, Range(0.02f, 0.5f)] private float _stillTime = 0.05f;

        [Tooltip("Higher means slower swipes cut. The Settings screen will change this.")]
        [SerializeField, Range(LowestSensitivity, HighestSensitivity)] private float _sensitivity = 1f;

        [Header("Trail")]
        [Tooltip("Seconds until a point of the trail has faded away.")]
        [SerializeField, Range(0.02f, 1f)] private float _trailLifetime = 0.16f;

        [Tooltip("Width at the finger, in world units.")]
        [SerializeField, Min(0f)] private float _maxWidth = 0.34f;

        [Tooltip("Width at the tail, in world units.")]
        [SerializeField, Min(0f)] private float _minWidth = 0.03f;

        [Tooltip("Colour from the finger (left) to the tail (right). The trail also fades out by itself.")]
        [SerializeField] private Gradient _color = CitrusGradient();

        /// <summary>Multiplies how easily the blade cuts. 1 is normal; 2 needs half the speed.</summary>
        public float Sensitivity
        {
            get => _sensitivity;
            set => _sensitivity = Mathf.Clamp(value, LowestSensitivity, HighestSensitivity);
        }

        /// <summary>The speed rules, with the sensitivity already applied.</summary>
        public BladeTuning Tuning => new BladeTuning(
            _minCutSpeed / _sensitivity,
            _minCutSpeed / _sensitivity * _stopCutRatio,
            _smoothingTime,
            _stillTime);

        /// <summary>Seconds until a point of the trail has faded away.</summary>
        public float TrailLifetime => _trailLifetime;

        /// <summary>Trail width at the finger, in world units.</summary>
        public float MaxWidth => _maxWidth;

        /// <summary>Trail width at the tail, in world units.</summary>
        public float MinWidth => _minWidth;

        /// <summary>Trail colour from the finger (0) to the tail (1).</summary>
        public Gradient Color => _color;

        private static Gradient CitrusGradient()
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.86f, 0.35f), 0f),
                    new GradientColorKey(new Color(1f, 0.45f, 0.12f), 0.45f),
                    new GradientColorKey(new Color(0.9f, 0.12f, 0.45f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 1f)
                });
            return gradient;
        }
    }
}
