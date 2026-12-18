using SliceRush.Core;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// The bruise-coloured puddle that rises from the bottom edge of the screen where a fruit was missed, then fades.
    /// It is a sprite tinted with the bruise colour. <see cref="MissPuddleSystem"/> moves every puddle on in one
    /// loop, so it has no <c>Update</c> of its own. Pooled.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MissPuddle : MonoBehaviour, IPoolable
    {
        [SerializeField] private SpriteRenderer _renderer;

        // The first time a script asks for its transform the engine makes a small object to hand back. Asking in Awake,
        // when the pool makes the puddle, spends that once there and not in the middle of a game.
        private Transform _transform;
        private Color _tint;
        private float _startAlpha;
        private float _width;
        private float _height;
        private float _bottomY;
        private float _age;
        private float _pictureWidth = 1f;
        private float _pictureHeight = 1f;

        /// <summary>Counts up from 1 for each puddle made, so the oldest is the one with the lowest number.</summary>
        public int Order { get; private set; }

        /// <summary>Seconds since it appeared.</summary>
        public float Age => _age;

        /// <summary>How tall it is now, as a fraction of its full height: it rises from 0 to 1.</summary>
        public float Rise { get; private set; }

        /// <summary>The colour it is drawn in now.</summary>
        public Color CurrentColor => _renderer.color;

        /// <summary>The y of its bottom edge.</summary>
        public float BottomY => _bottomY;

        /// <summary>Its centre's x.</summary>
        public float CenterX => _transform != null ? _transform.position.x : 0f;

        /// <summary>Shows the puddle, at the start of its rise.</summary>
        /// <param name="sprite">The picture, which should be white so the tint shows.</param>
        /// <param name="centerX">Where it is across.</param>
        /// <param name="bottomY">The y of its bottom edge: the bottom of the screen.</param>
        /// <param name="z">How far from the camera's side of the play area it sits.</param>
        /// <param name="width">How wide it is, in world units.</param>
        /// <param name="height">How tall it gets, in world units.</param>
        /// <param name="tint">The bruise colour. Its alpha is ignored.</param>
        /// <param name="startAlpha">How solid it starts.</param>
        /// <param name="order">Which puddle this is, from <see cref="MissPuddleSystem"/>.</param>
        public void Show(Sprite sprite, float centerX, float bottomY, float z, float width, float height, Color tint, float startAlpha, int order)
        {
            _tint = new Color(tint.r, tint.g, tint.b, 1f);
            _startAlpha = startAlpha;
            _width = width;
            _height = height;
            _bottomY = bottomY;
            _age = 0f;
            Order = order;
            Rise = 0f;
            _renderer.sprite = sprite;
            _renderer.sortingOrder = order % short.MaxValue;
            Bounds picture = sprite.bounds;
            _pictureWidth = Mathf.Max(0.01f, picture.size.x);
            _pictureHeight = Mathf.Max(0.01f, picture.size.y);
            _transform.position = new Vector3(centerX, bottomY, z);
            Apply(0f, startAlpha);
        }

        /// <summary>
        /// Moves it on in time. It rises over <paramref name="riseSeconds"/> and fades over the whole of
        /// <paramref name="fadeSeconds"/>. Returns false once it has faded away completely.
        /// </summary>
        /// <param name="deltaSeconds">The time that has passed.</param>
        /// <param name="riseSeconds">How long the rise takes.</param>
        /// <param name="fadeSeconds">How long from appearing to gone.</param>
        public bool Advance(float deltaSeconds, float riseSeconds, float fadeSeconds)
        {
            _age += deltaSeconds;
            float fade = _age / fadeSeconds;
            if (fade >= 1f)
            {
                return false;
            }

            float t = Mathf.Clamp01(_age / riseSeconds);
            float rise = 1f - ((1f - t) * (1f - t));
            Apply(rise, _startAlpha * (1f - fade));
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
            Rise = 0f;
        }

        /// <inheritdoc />
        public void OnRelease()
        {
            _renderer.sprite = null;
        }

        // Grows upwards from the bottom edge: the picture is scaled about its centre, so the centre rises with it.
        private void Apply(float rise, float alpha)
        {
            Rise = rise;
            float scaleX = _width / _pictureWidth;
            float scaleY = (_height / _pictureHeight) * rise;
            Vector3 position = _transform.position;
            position.y = _bottomY + (0.5f * _height * rise);
            _transform.position = position;
            _transform.localScale = new Vector3(scaleX, Mathf.Max(0.0001f, scaleY), 1f);
            _renderer.color = new Color(_tint.r, _tint.g, _tint.b, alpha);
        }
    }
}
