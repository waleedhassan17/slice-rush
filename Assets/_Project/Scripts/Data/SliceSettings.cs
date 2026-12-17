using UnityEngine;

namespace SliceRush.Data
{
    /// <summary>How a cut looks and feels: how the halves fly, the juice, and the optional pause on a hit.</summary>
    [CreateAssetMenu(menuName = "Slice Rush/Slice Settings", fileName = "SliceSettings")]
    public sealed class SliceSettings : ScriptableObject
    {
        [Header("Halves")]
        [Tooltip("How fast the two halves move apart, sideways to the swipe, in world units per second. They keep the whole fruit's own speed as well.")]
        [SerializeField, Min(0f)] private float _halfSeparationSpeed = 1.8f;

        [Tooltip("Slowest flat spin of a half, in degrees per second. The two halves spin in opposite directions.")]
        [SerializeField, Min(0f)] private float _minHalfSpin = 60f;

        [Tooltip("Fastest flat spin of a half, in degrees per second.")]
        [SerializeField, Min(0f)] private float _maxHalfSpin = 240f;

        [Tooltip("How far each half is turned toward the camera at the moment of the cut, in degrees, so the flesh shows. 0 hides the cut face edge on.")]
        [SerializeField, Range(0f, 90f)] private float _halfTilt = 55f;

        [Tooltip("How fast each half keeps tumbling about the swipe line afterwards, in degrees per second.")]
        [SerializeField, Min(0f)] private float _halfTumbleSpeed = 140f;

        [Header("Hit stop")]
        [Tooltip("Freeze gameplay for a moment when a fruit is cut. Off until it is tuned.")]
        [SerializeField] private bool _hitStopEnabled;

        [Tooltip("How long gameplay freezes, in real seconds. The blade and the interface keep running.")]
        [SerializeField, Range(0f, HitStopMaxSeconds)] private float _hitStopSeconds = 0.03f;

        [Header("Juice")]
        [Tooltip("Particles in the round puff, for a fruit of the reference size and a juice amount of 1.")]
        [SerializeField, Min(0)] private int _burstParticles = 14;

        [Tooltip("Particles in the spray along the swipe.")]
        [SerializeField, Min(0)] private int _sprayParticles = 10;

        [Tooltip("Droplets that fall with gravity.")]
        [SerializeField, Min(0)] private int _dropletParticles = 8;

        [Tooltip("The radius that counts as a normal size. Bigger fruit make proportionally more juice.")]
        [SerializeField, Min(0.05f)] private float _juiceReferenceRadius = 0.5f;

        [Header("Splatters")]
        [Tooltip("The most stains on the background at once. When another is made, the oldest goes at once.")]
        [SerializeField, Range(1, 64)] private int _splatterCap = 24;

        [Tooltip("How long a stain takes to fade away, in seconds.")]
        [SerializeField, Min(0.1f)] private float _splatterFadeSeconds = 3f;

        [Tooltip("How solid a new stain is, from 0 (invisible) to 1.")]
        [SerializeField, Range(0f, 1f)] private float _splatterStartAlpha = 0.85f;

        [Tooltip("The smallest size of a stain, for a fruit of the reference size.")]
        [SerializeField, Min(0.05f)] private float _splatterMinScale = 0.8f;

        [Tooltip("The largest size of a stain, for a fruit of the reference size.")]
        [SerializeField, Min(0.05f)] private float _splatterMaxScale = 1.4f;

        private const float HitStopMaxSeconds = 0.25f;

        /// <summary>Sideways speed of each half away from the cut, in world units per second.</summary>
        public float HalfSeparationSpeed => _halfSeparationSpeed;

        /// <summary>Slowest flat spin of a half, in degrees per second.</summary>
        public float MinHalfSpin => _minHalfSpin;

        /// <summary>Fastest flat spin of a half, in degrees per second.</summary>
        public float MaxHalfSpin => _maxHalfSpin;

        /// <summary>The turn of a half toward the camera at the cut, in degrees.</summary>
        public float HalfTilt => _halfTilt;

        /// <summary>How fast a half keeps tumbling, in degrees per second.</summary>
        public float HalfTumbleSpeed => _halfTumbleSpeed;

        /// <summary>Whether a cut freezes gameplay for a moment.</summary>
        public bool HitStopEnabled => _hitStopEnabled;

        /// <summary>How long that freeze is, in real seconds.</summary>
        public float HitStopSeconds => _hitStopSeconds;

        /// <summary>Particles in the round puff of juice.</summary>
        public int BurstParticles => _burstParticles;

        /// <summary>Particles in the spray along the swipe.</summary>
        public int SprayParticles => _sprayParticles;

        /// <summary>Falling droplets.</summary>
        public int DropletParticles => _dropletParticles;

        /// <summary>The radius that gets the base amounts of juice.</summary>
        public float JuiceReferenceRadius => _juiceReferenceRadius;

        /// <summary>The most stains on the background at once.</summary>
        public int SplatterCap => _splatterCap;

        /// <summary>How long a stain takes to fade away, in seconds.</summary>
        public float SplatterFadeSeconds => _splatterFadeSeconds;

        /// <summary>How solid a new stain is.</summary>
        public float SplatterStartAlpha => _splatterStartAlpha;

        /// <summary>The smallest stain size multiple.</summary>
        public float SplatterMinScale => _splatterMinScale;

        /// <summary>The largest stain size multiple.</summary>
        public float SplatterMaxScale => _splatterMaxScale;

        private void OnValidate()
        {
            _maxHalfSpin = Mathf.Max(_maxHalfSpin, _minHalfSpin);
            _splatterMaxScale = Mathf.Max(_splatterMaxScale, _splatterMinScale);
        }
    }
}
