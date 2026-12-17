using SliceRush.Core;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// One splash of juice: a round puff, a spray along the swipe and a few droplets that fall. Pooled. It gives
    /// itself back once its particles are gone.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class JuiceBurst : MonoBehaviour, IPoolable
    {
        // A particle system that never finishes must not keep a pooled burst for ever.
        private const float MaxSeconds = 3f;

        // The first frame, a system that was just told to emit may not report itself alive yet.
        private const float MinimumSeconds = 0.1f;

        [Tooltip("The round puff, in every direction.")]
        [SerializeField] private ParticleSystem _burst;

        [Tooltip("The cone along the swipe. It must shoot along its own +X axis.")]
        [SerializeField] private ParticleSystem _spray;

        [Tooltip("The few drops that fall with gravity.")]
        [SerializeField] private ParticleSystem _droplets;

        // The first time a script asks for its transform the engine makes a small object to hand back. Asking in Awake,
        // when the pool makes the burst, spends that once there and not in the middle of a game.
        private Transform _transform;
        private ObjectPool<JuiceBurst> _pool;
        private float _age;
        private bool _isPlaying;

        /// <summary>Whether the burst is still showing.</summary>
        public bool IsPlaying => _isPlaying;

        /// <summary>The colour the burst was last played with.</summary>
        public Color Color { get; private set; }

        private void Awake()
        {
            _transform = transform;
        }

        /// <summary>Says which pool to return to.</summary>
        public void Bind(ObjectPool<JuiceBurst> pool)
        {
            _pool = pool;
        }

        /// <summary>Plays the burst.</summary>
        /// <param name="position">Where the fruit was, on the Z = 0 plane.</param>
        /// <param name="direction">The blade's direction, as a unit vector. The spray goes this way.</param>
        /// <param name="color">The juice's colour.</param>
        /// <param name="burstCount">Particles in the puff.</param>
        /// <param name="sprayCount">Particles in the spray.</param>
        /// <param name="dropletCount">Falling droplets.</param>
        public void Play(Vector2 position, Vector2 direction, Color color, int burstCount, int sprayCount, int dropletCount)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            _transform.SetPositionAndRotation(new Vector3(position.x, position.y, 0f), Quaternion.Euler(0f, 0f, angle));
            Color = color;
            _age = 0f;
            _isPlaying = true;

            Emit(_burst, color, burstCount);
            Emit(_spray, color, sprayCount);
            Emit(_droplets, color, dropletCount);
        }

        /// <inheritdoc />
        public void OnGet()
        {
            _age = 0f;
            _isPlaying = false;
        }

        /// <inheritdoc />
        public void OnRelease()
        {
            _isPlaying = false;
            StopAndClear(_burst);
            StopAndClear(_spray);
            StopAndClear(_droplets);
        }

        private void Update()
        {
            if (!_isPlaying)
            {
                return;
            }

            _age += Time.deltaTime;
            bool finished = _age >= MinimumSeconds && !_burst.IsAlive(false) && !_spray.IsAlive(false) && !_droplets.IsAlive(false);
            if ((finished || _age >= MaxSeconds) && _pool != null)
            {
                _pool.Release(this);
            }
        }

        // The colour and the number are set on the system's own start values, and Emit uses them.
        private static void Emit(ParticleSystem system, Color color, int count)
        {
            if (count <= 0)
            {
                return;
            }

            ParticleSystem.MainModule main = system.main;
            main.startColor = color;
            system.Play(false);
            system.Emit(count);
        }

        private static void StopAndClear(ParticleSystem system)
        {
            if (system != null)
            {
                system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }
}
