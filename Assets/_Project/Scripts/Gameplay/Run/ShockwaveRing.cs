using SliceRush.Core;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// The ring that spreads from a bomb when it goes off. One sprite in the scene, reused: it grows from nothing to
    /// full size while it fades out, on real time so a freeze doesn't hold it. It sits in front of everything.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShockwaveRing : MonoBehaviour
    {
        // In front of the fruit, which are on Z = 0 and up to about half a unit deep.
        private const float FrontZ = -1.5f;

        // The ring picture is this many world units across at scale 1. The builder makes it so.
        private const float PictureWorldSize = 2f;

        [SerializeField] private SpriteRenderer _renderer;

        private Transform _transform;
        private Color _tint = new Color(1f, 0.85f, 0.5f, 1f);
        private float _age;
        private float _seconds;
        private float _fullSize;

        /// <summary>True while the ring is showing.</summary>
        public bool IsPlaying { get; private set; }

        /// <summary>How far through it is, from 0 to 1.</summary>
        public float Progress => _seconds > 0f ? Mathf.Clamp01(_age / _seconds) : 1f;

        /// <summary>How wide it is now, in world units.</summary>
        public float CurrentSize => _transform != null ? _transform.localScale.x * PictureWorldSize : 0f;

        /// <summary>The opacity it has now.</summary>
        public float CurrentAlpha => _renderer != null ? _renderer.color.a : 0f;

        /// <summary>Starts a ring.</summary>
        /// <param name="position">Where it starts, on the Z = 0 plane.</param>
        /// <param name="fullSize">How wide it ends up, in world units.</param>
        /// <param name="seconds">How long it takes.</param>
        public void Play(Vector2 position, float fullSize, float seconds)
        {
            if (_renderer == null || !(seconds > 0f))
            {
                return;
            }

            _transform.position = new Vector3(position.x, position.y, FrontZ);
            _fullSize = fullSize;
            _seconds = seconds;
            _age = 0f;
            IsPlaying = true;
            Apply();
            _renderer.enabled = true;
        }

        /// <summary>Hides the ring at once.</summary>
        public void Hide()
        {
            IsPlaying = false;
            _age = 0f;
            if (_renderer != null)
            {
                _renderer.enabled = false;
            }
        }

        private void Awake()
        {
            _transform = transform;
            Hide();
        }

        private void Update()
        {
            if (!IsPlaying)
            {
                return;
            }

            _age += FrameTime.UnscaledDelta;
            if (_age >= _seconds)
            {
                Hide();
                return;
            }

            Apply();
        }

        // Fast at first, slowing as it spreads, and fading all the way.
        private void Apply()
        {
            float t = Progress;
            float spread = 1f - ((1f - t) * (1f - t));
            float scale = Mathf.Max(0.001f, spread * _fullSize / PictureWorldSize);
            _transform.localScale = new Vector3(scale, scale, 1f);
            _renderer.color = new Color(_tint.r, _tint.g, _tint.b, 1f - t);
        }
    }
}
