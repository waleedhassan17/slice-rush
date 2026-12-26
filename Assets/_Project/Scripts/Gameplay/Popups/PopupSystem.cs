using System.Collections.Generic;
using SliceRush.Core;
using SliceRush.Data;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Shows the score popups. It listens to what the score does and puts a pooled <see cref="Popup"/> where it happened:
    /// the points of a cut, CLEAN CUT, PERFECT EDGE, SLICE CHAIN and the streak stepping up. Before a popup is shown the
    /// <see cref="PopupLayout"/> nudges it clear of the popups that are up, so words never lie on top of each other. If
    /// every popup is in use, the oldest is reused. One loop moves them all on, in real time, so a hit-stop doesn't freeze them.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PopupSystem : MonoBehaviour
    {
        // Popups are drawn this far in front of the play area, so fruit and halves never hide them.
        private const float PlaneZ = -0.5f;

        // The gap kept clear between two popups, in world units, and the margin kept from the screen's edge.
        private const float DefaultPadding = 0.08f;
        private const float EdgeMargin = 0.25f;

        [SerializeField] private PoolRegistry _pools;
        [SerializeField] private Popup _prefab;
        [SerializeField] private CameraBounds _bounds;

        [Tooltip("Only shows popups while this run is going. Optional.")]
        [SerializeField] private RunController _run;

        [SerializeField] private PopupStyle _points;
        [SerializeField] private PopupStyle _cleanCut;
        [SerializeField] private PopupStyle _perfectEdge;
        [SerializeField] private PopupStyle _chain;
        [SerializeField] private PopupStyle _streak;

        [Tooltip("The gap kept clear between two popups, in world units.")]
        [SerializeField, Min(0f)] private float _padding = DefaultPadding;

        private readonly PopupText _text = new PopupText();
        private ObjectPool<Popup> _pool;
        private PopupTrack[] _tracks = System.Array.Empty<PopupTrack>();
        private int _nextOrder;
        private int _shown;

        /// <summary>The pool the popups come from, for checking how it is doing.</summary>
        public ObjectPool<Popup> Pool => _pool;

        /// <summary>How many popups have been shown since the scene loaded.</summary>
        public int ShownCount => _shown;

        /// <summary>The popups that are up now.</summary>
        public IReadOnlyList<Popup> Active => _pool != null ? _pool.Active : (IReadOnlyList<Popup>)System.Array.Empty<Popup>();

        /// <summary>
        /// Shows a popup with the given words at a place, moved clear of the others if it has to be. Returns the popup, or
        /// null if there is none to show.
        /// </summary>
        public Popup Show(PopupStyle style, PopupText text, Vector2 where)
        {
            if (_pool == null || style == null)
            {
                return null;
            }

            // When every popup is up the oldest is shown again. Asking an empty pool would log an error each time.
            Popup popup = IsExhausted ? Oldest() : _pool.Get();
            if (popup == null)
            {
                return null;
            }

            Vector2 size = PopupLayout.EstimateSize(text.Length, style.FontSize);
            int count = FillTracks(popup);
            Vector2 center = PopupLayout.Place(
                where, size, style.Spec, _tracks, count, PopupRect.From(Inset(_bounds.Visible)), _padding);
            popup.Show(style, text, center, PlaneZ, ++_nextOrder);
            _shown++;
            return popup;
        }

        private static Rect Inset(Rect rect)
        {
            rect.xMin += EdgeMargin;
            rect.xMax -= EdgeMargin;
            rect.yMin += EdgeMargin;
            rect.yMax -= EdgeMargin;
            return rect;
        }

        private void Awake()
        {
            if (_pools == null || _prefab == null || _bounds == null || _points == null || _cleanCut == null
                || _perfectEdge == null || _chain == null || _streak == null)
            {
                GameLog.Error(LogCategory.Gameplay, "The popup system is missing a reference. Run Slice Rush > Setup > Day 8.", this);
                enabled = false;
                return;
            }

            _pool = _pools.GetPool(_prefab);
            _tracks = new PopupTrack[_pool.Max];
        }

        private void OnEnable()
        {
            EventBus.Subscribe<SliceScored>(OnSliceScored);
            EventBus.Subscribe<ChainCompleted>(OnChainCompleted);
            EventBus.Subscribe<StreakChanged>(OnStreakChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SliceScored>(OnSliceScored);
            EventBus.Unsubscribe<ChainCompleted>(OnChainCompleted);
            EventBus.Unsubscribe<StreakChanged>(OnStreakChanged);
        }

        private void Update()
        {
            // The words wait with the game: they would otherwise rise and fade over the pause card.
            if (_run != null && _run.State == RunState.Paused)
            {
                return;
            }

            float delta = FrameTime.UnscaledDelta;
            IReadOnlyList<Popup> active = _pool.Active;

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
            if (!IsShowing)
            {
                return;
            }

            if (scored.Points > 0)
            {
                Show(_points, _text.Points(scored.Points), scored.Position);
            }

            if (scored.IsCleanCut)
            {
                Show(_cleanCut, _text.CleanCut(), scored.Position + new Vector2(0f, scored.Radius));
            }

            if (scored.IsPerfectEdge)
            {
                Show(_perfectEdge, _text.PerfectEdge(), scored.Position + new Vector2(0f, scored.Radius * 2f));
            }
        }

        private void OnChainCompleted(ChainCompleted chain)
        {
            if (IsShowing)
            {
                Show(_chain, _text.Chain(chain.Count, chain.Bonus), chain.Centroid + new Vector2(0f, 1f));
            }
        }

        private void OnStreakChanged(StreakChanged changed)
        {
            if (IsShowing && changed.IsUp)
            {
                Rect visible = _bounds.Visible;
                Show(_streak, _text.Streak(changed.Multiplier), new Vector2(visible.center.x, visible.yMax - 1.6f));
            }
        }

        private bool IsShowing => _run == null || _run.State == RunState.Running || _run.State == RunState.Ending;

        private bool IsExhausted => _pool.FreeCount == 0 && _pool.TotalCount >= _pool.Max;

        private Popup Oldest()
        {
            IReadOnlyList<Popup> active = _pool.Active;
            Popup oldest = null;
            for (int i = 0; i < active.Count; i++)
            {
                if (oldest == null || active[i].Order < oldest.Order)
                {
                    oldest = active[i];
                }
            }

            return oldest;
        }

        // The tracks of every popup that is up, except the one that is being shown again.
        private int FillTracks(Popup except)
        {
            IReadOnlyList<Popup> active = _pool.Active;
            int count = 0;
            for (int i = 0; i < active.Count && count < _tracks.Length; i++)
            {
                Popup other = active[i];
                if (ReferenceEquals(other, except) || other.Style == null)
                {
                    continue;
                }

                _tracks[count++] = other.Track;
            }

            return count;
        }
    }
}
