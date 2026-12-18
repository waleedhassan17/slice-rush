using SliceRush.Core;
using SliceRush.Data;
using SliceRush.Services;
using System.Collections.Generic;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// What a missed fruit looks like: it lands off the bottom of the screen with a squelch, and a bruise-coloured
    /// puddle rises from the bottom edge where it fell and fades over a second. There are no marks to count: the
    /// puddle is only feedback, and the loss shows on the Freshness meter. Listens to <see cref="FruitMissed"/> and
    /// takes a pooled <see cref="MissPuddle"/>. There is a cap on how many there can be, and the oldest goes first.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MissPuddleSystem : MonoBehaviour
    {
        // In front of the background and behind the fruit, which sit on Z = 0.
        private const float PlaneZ = 0.4f;

        // How solid a puddle starts.
        private const float StartAlpha = 0.85f;

        // The most puddles at once.
        private const int MaxPuddles = 8;

        // The sound a missed fruit makes. The audio system will know it by this name.
        private const string SquelchKey = "sfx_squelch";

        [SerializeField] private PoolRegistry _pools;
        [SerializeField] private MissPuddle _prefab;
        [SerializeField] private Sprite _sprite;
        [SerializeField] private SurvivalRules _rules;
        [SerializeField] private CameraBounds _bounds;

        [Tooltip("Puddles only appear while this run is going. Optional: without it every miss makes one.")]
        [SerializeField] private RunController _run;

        private ObjectPool<MissPuddle> _pool;
        private int _nextOrder;

        /// <summary>The pool the puddles come from, for checking how it is doing.</summary>
        public ObjectPool<MissPuddle> Pool => _pool;

        /// <summary>How many puddles there are now.</summary>
        public int ActiveCount => _pool != null ? _pool.ActiveCount : 0;

        /// <summary>The most puddles there can be: the cap, or the pool's size if that is smaller.</summary>
        public int Cap => _pool != null ? Mathf.Min(MaxPuddles, _pool.Max) : 0;

        private void Awake()
        {
            if (_pools == null || _prefab == null || _sprite == null || _rules == null || _bounds == null)
            {
                GameLog.Error(LogCategory.Gameplay, "The miss puddle system is missing a reference. Run Slice Rush > Setup > Day 6.", this);
                enabled = false;
                return;
            }

            _pool = _pools.GetPool(_prefab);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<FruitMissed>(OnMissed);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<FruitMissed>(OnMissed);
        }

        private void Update()
        {
            float rise = _rules.PuddleRiseSeconds;
            float fade = _rules.PuddleFadeSeconds;
            float delta = FrameTime.UnscaledDelta;
            IReadOnlyList<MissPuddle> active = _pool.Active;

            // Backwards, because giving one back moves the last into its place.
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (!active[i].Advance(delta, rise, fade))
                {
                    _pool.Release(active[i]);
                }
            }
        }

        private void OnMissed(FruitMissed missed)
        {
            if (_run != null && _run.State != RunState.Running)
            {
                return;
            }

            // Make room first: at the cap, the oldest puddle is the one to go.
            int cap = Cap;
            while (_pool.ActiveCount >= cap && _pool.ActiveCount > 0)
            {
                ReleaseOldest();
            }

            MissPuddle puddle = _pool.Get();
            if (puddle == null)
            {
                return;
            }

            Rect visible = _bounds.Visible;
            float half = _rules.PuddleWidth * 0.5f;
            float x = Mathf.Clamp(missed.Position.x, visible.xMin + (half * 0.5f), visible.xMax - (half * 0.5f));
            puddle.Show(
                _sprite, x, visible.yMin, PlaneZ, _rules.PuddleWidth, _rules.PuddleHeight, _rules.PuddleColor,
                StartAlpha, ++_nextOrder);

            if (ServiceLocator.TryGet(out IAudioService audio))
            {
                audio.PlaySfx(SquelchKey);
            }
        }

        private void ReleaseOldest()
        {
            IReadOnlyList<MissPuddle> active = _pool.Active;
            int oldest = 0;
            for (int i = 1; i < active.Count; i++)
            {
                if (active[i].Order < active[oldest].Order)
                {
                    oldest = i;
                }
            }

            _pool.Release(active[oldest]);
        }
    }
}
