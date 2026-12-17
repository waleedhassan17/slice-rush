using SliceRush.Core;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// One stain of juice on the background. It is a sprite tinted with the juice's colour that fades away. It has no
    /// <c>Update</c> of its own: <see cref="SplatterSystem"/> moves every stain on in one loop. Pooled.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Splatter : MonoBehaviour, IPoolable
    {
        [SerializeField] private SpriteRenderer _renderer;

        // The first time a script asks for its transform the engine makes a small object to hand back. Asking in Awake,
        // when the pool makes the stain, spends that once there and not in the middle of a game.
        private Transform _transform;
        private Color _tint;
        private float _startAlpha;
        private float _age;

        /// <summary>Counts up from 1 for each stain made, so the oldest is the one with the lowest number.</summary>
        public int Order { get; private set; }

        /// <summary>Seconds since it appeared.</summary>
        public float Age => _age;

        /// <summary>The sprite it shows.</summary>
        public Sprite Sprite => _renderer.sprite;

        /// <summary>The juice colour it was given, at full strength.</summary>
        public Color Tint => _tint;

        /// <summary>The colour it is drawn in now, which is the tint with the alpha it has faded to.</summary>
        public Color CurrentColor => _renderer.color;

        /// <summary>Shows the stain.</summary>
        /// <param name="sprite">The picture, which should be white so the tint shows.</param>
        /// <param name="position">Where it goes, on the background plane.</param>
        /// <param name="angleDegrees">Its turn about the Z axis, which is the swipe's direction.</param>
        /// <param name="scale">How much it is scaled.</param>
        /// <param name="tint">The juice colour. Its alpha is ignored.</param>
        /// <param name="startAlpha">How solid it starts.</param>
        /// <param name="order">Which stain this is, from <see cref="SplatterSystem"/>.</param>
        public void Show(Sprite sprite, Vector3 position, float angleDegrees, float scale, Color tint, float startAlpha, int order)
        {
            _tint = new Color(tint.r, tint.g, tint.b, 1f);
            _startAlpha = startAlpha;
            _age = 0f;
            Order = order;
            _renderer.sprite = sprite;
            _renderer.sortingOrder = order % short.MaxValue;
            _renderer.color = new Color(tint.r, tint.g, tint.b, startAlpha);
            _transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angleDegrees));
            _transform.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>Moves it on in time and fades it. Returns false once it has faded away completely.</summary>
        /// <param name="deltaSeconds">The time that has passed.</param>
        /// <param name="fadeSeconds">How long it takes to fade from its starting alpha to nothing.</param>
        public bool Advance(float deltaSeconds, float fadeSeconds)
        {
            _age += deltaSeconds;
            float progress = _age / fadeSeconds;
            if (progress >= 1f)
            {
                return false;
            }

            _renderer.color = new Color(_tint.r, _tint.g, _tint.b, _startAlpha * (1f - progress));
            return true;
        }

        private void Awake()
        {
            _transform = transform;
        }

        /// <inheritdoc />
        public void OnGet()
        {
            _age = 0f;
        }

        /// <inheritdoc />
        public void OnRelease()
        {
            _renderer.sprite = null;
        }
    }
}
