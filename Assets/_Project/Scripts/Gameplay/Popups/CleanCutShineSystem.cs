using System.Collections.Generic;
using SliceRush.Core;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Makes the bright shine of a Clean Cut. It listens for cuts that were clean and plays a pooled
    /// <see cref="CleanCutShine"/> along the cut, as big as the fruit. One loop moves the glints on, in gameplay time, so a
    /// hit-stop holds them still with the fruit and a pause freezes them.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CleanCutShineSystem : MonoBehaviour
    {
        // The glint is drawn this far in front of the play area and this much longer than the fruit is wide.
        private const float PlaneZ = -0.4f;
        private const float DefaultLengthPerRadius = 2.8f;
        private const float DefaultLifetime = 0.35f;

        [SerializeField] private PoolRegistry _pools;
        [SerializeField] private CleanCutShine _prefab;
        [SerializeField] private GameplayClock _clock;

        [Tooltip("How long the streak is, as a multiple of the fruit's radius.")]
        [SerializeField, Min(0.5f)] private float _lengthPerRadius = DefaultLengthPerRadius;

        [Tooltip("How long a glint lasts, in seconds.")]
        [SerializeField, Min(0.05f)] private float _lifetime = DefaultLifetime;

        private ObjectPool<CleanCutShine> _pool;
        private int _nextOrder;
        private int _shown;

        /// <summary>The pool the glints come from, for checking how it is doing.</summary>
        public ObjectPool<CleanCutShine> Pool => _pool;

        /// <summary>How many glints have been shown since the scene loaded.</summary>
        public int ShownCount => _shown;

        private void Awake()
        {
            if (_pools == null || _prefab == null || _clock == null)
            {
                GameLog.Error(LogCategory.Gameplay, "The shine system is missing a reference. Run Slice Rush > Setup > Day 8.", this);
                enabled = false;
                return;
            }

            _pool = _pools.GetPool(_prefab);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<SliceScored>(OnSliceScored);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SliceScored>(OnSliceScored);
        }

        private void Update()
        {
            float delta = _clock.DeltaTime;
            IReadOnlyList<CleanCutShine> active = _pool.Active;

            // Backwards, because giving one back moves the last into its place.
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (!active[i].Advance(delta))
                {
                    _pool.Release(active[i]);
                }
            }
        }

        private void OnSliceScored(SliceScored scored)
        {
            if (!scored.IsCleanCut)
            {
                return;
            }

            // When every glint is in use the oldest is played again. Asking an empty pool would log an error each time.
            CleanCutShine shine = IsExhausted ? Oldest() : _pool.Get();
            if (shine == null)
            {
                return;
            }

            float angle = Mathf.Atan2(scored.Direction.y, scored.Direction.x) * Mathf.Rad2Deg;
            shine.Play(
                scored.Position, angle, scored.Radius * _lengthPerRadius, scored.Velocity, scored.Gravity, _lifetime, PlaneZ, ++_nextOrder);
            _shown++;
        }

        private bool IsExhausted => _pool.FreeCount == 0 && _pool.TotalCount >= _pool.Max;

        private CleanCutShine Oldest()
        {
            IReadOnlyList<CleanCutShine> active = _pool.Active;
            CleanCutShine oldest = null;
            for (int i = 0; i < active.Count; i++)
            {
                if (oldest == null || active[i].Order < oldest.Order)
                {
                    oldest = active[i];
                }
            }

            return oldest;
        }
    }
}
