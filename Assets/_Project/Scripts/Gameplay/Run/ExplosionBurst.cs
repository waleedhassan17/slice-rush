using SliceRush.Core;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// The explosion of a bomb: a flash of fire, a spray of sparks and a puff of smoke. Pooled. It gives itself back
    /// once its particles are gone, like <see cref="JuiceBurst"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ExplosionBurst : MonoBehaviour, IPoolable
    {
        // A particle system that never finishes must not keep a pooled burst for ever.
        private const float MaxSeconds = 4f;
        private const float MinimumSeconds = 0.1f;

        // How many particles each part makes. A starting look.
        private const int FireParticles = 22;
        private const int SparkParticles = 36;
        private const int SmokeParticles = 12;

        [SerializeField] private ParticleSystem _fire;
        [SerializeField] private ParticleSystem _sparks;
        [SerializeField] private ParticleSystem _smoke;

        private Transform _transform;
        private ObjectPool<ExplosionBurst> _pool;
        private float _age;
        private bool _isPlaying;

        /// <summary>Whether the explosion is still showing.</summary>
        public bool IsPlaying => _isPlaying;

        /// <summary>Says which pool to return to.</summary>
        public void Bind(ObjectPool<ExplosionBurst> pool)
        {
            _pool = pool;
        }

        /// <summary>Plays the explosion.</summary>
        /// <param name="position">Where the bomb was, on the Z = 0 plane.</param>
        /// <param name="scale">How big it is, 1 for a bomb of the usual size.</param>
        public void Play(Vector2 position, float scale)
        {
            _transform.SetPositionAndRotation(new Vector3(position.x, position.y, 0f), Quaternion.identity);
            _transform.localScale = new Vector3(scale, scale, scale);
            _age = 0f;
            _isPlaying = true;
            Emit(_fire, FireParticles);
            Emit(_sparks, SparkParticles);
            Emit(_smoke, SmokeParticles);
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
            StopAndClear(_fire);
            StopAndClear(_sparks);
            StopAndClear(_smoke);
        }

        private void Awake()
        {
            _transform = transform;
        }

        private void Update()
        {
            if (!_isPlaying)
            {
                return;
            }

            _age += FrameTime.UnscaledDelta;
            bool finished = _age >= MinimumSeconds && !_fire.IsAlive(false) && !_sparks.IsAlive(false) && !_smoke.IsAlive(false);
            if ((finished || _age >= MaxSeconds) && _pool != null)
            {
                _pool.Release(this);
            }
        }

        private static void Emit(ParticleSystem system, int count)
        {
            if (system == null)
            {
                return;
            }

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
