using SliceRush.Core;
using SliceRush.Data;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Splashes juice where a fruit is cut. Listens to <see cref="FruitSliced"/> and plays a pooled
    /// <see cref="JuiceBurst"/> in the fruit's colour. Bigger fruit and juicier fruit make more.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class JuiceSystem : MonoBehaviour
    {
        [SerializeField] private PoolRegistry _pools;
        [SerializeField] private JuiceBurst _burstPrefab;
        [SerializeField] private SliceSettings _settings;

        private ObjectPool<JuiceBurst> _pool;

        /// <summary>The pool the bursts come from, for checking how it is doing.</summary>
        public ObjectPool<JuiceBurst> Pool => _pool;

        private void Awake()
        {
            if (_pools == null || _burstPrefab == null || _settings == null)
            {
                GameLog.Error(LogCategory.Gameplay, "The juice system is missing a reference. Run Slice Rush > Setup > Day 4.", this);
                enabled = false;
                return;
            }

            _pool = _pools.GetPool(_burstPrefab);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<FruitSliced>(OnSliced);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<FruitSliced>(OnSliced);
        }

        private void OnSliced(FruitSliced sliced)
        {
            JuiceBurst burst = _pool.Get();
            if (burst == null)
            {
                return;
            }

            float amount = sliced.JuiceAmount * (sliced.Radius / _settings.JuiceReferenceRadius);
            burst.Bind(_pool);
            burst.Play(
                sliced.Position,
                sliced.Direction,
                sliced.JuiceColor,
                Scaled(_settings.BurstParticles, amount),
                Scaled(_settings.SprayParticles, amount),
                Scaled(_settings.DropletParticles, amount));
        }

        // A system that is set to make some juice always makes at least one particle.
        private static int Scaled(int count, float amount)
        {
            return count <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(count * amount));
        }
    }
}
