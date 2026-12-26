using SliceRush.Core;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// The bright glint of a Clean Cut: a white streak along the cut, with a short crosswise one, that swells and fades in a
    /// third of a second while it flies along with the fruit it came from. A sprite, pooled.
    /// <see cref="CleanCutShineSystem"/> moves every glint on in one loop, so it has no <c>Update</c> of its own.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CleanCutShine : MonoBehaviour, IPoolable
    {
        // It starts at this share of its full size and swells to a little over it.
        private const float StartScale = 0.5f;
        private const float EndScale = 1.15f;

        [SerializeField] private SpriteRenderer _renderer;

        // Asking for the transform the first time makes a small object, so it is asked for once, when the pool makes the glint.
        private Transform _transform;
        private Vector2 _position;
        private Vector2 _velocity;
        private float _gravity;
        private float _lifetime = 0.35f;
        private float _size = 1f;
        private float _z;

        /// <summary>Counts up from 1 for each glint shown, so the oldest has the lowest number.</summary>
        public int Order { get; private set; }

        /// <summary>Seconds since it appeared.</summary>
        public float Age { get; private set; }

        /// <summary>Where it is.</summary>
        public Vector2 Position => _position;

        /// <summary>The turn of the streak, in degrees.</summary>
        public float AngleDegrees { get; private set; }

        /// <summary>How solid it is now, from 0 to 1.</summary>
        public float Alpha => _renderer != null ? _renderer.color.a : 0f;

        /// <summary>How big it is now, in world units across.</summary>
        public float CurrentSize { get; private set; }

        /// <summary>True from <see cref="Play"/> until its life is over.</summary>
        public bool IsAlive => Age < _lifetime;

        /// <summary>Shows the glint at the start of its life.</summary>
        /// <param name="position">Where the fruit was cut.</param>
        /// <param name="angleDegrees">The turn of the cut, anticlockwise from the +X axis.</param>
        /// <param name="size">How long the streak is, in world units.</param>
        /// <param name="velocity">How fast the fruit was moving. The glint goes along with it.</param>
        /// <param name="gravity">The fruit's downward acceleration.</param>
        /// <param name="lifetime">How long the glint lasts, in seconds.</param>
        /// <param name="z">How far in front of the play area it is drawn.</param>
        /// <param name="order">Which glint this is, from <see cref="CleanCutShineSystem"/>.</param>
        public void Play(Vector2 position, float angleDegrees, float size, Vector2 velocity, float gravity, float lifetime, float z, int order)
        {
            _position = position;
            _velocity = velocity;
            _gravity = gravity;
            _lifetime = Mathf.Max(0.01f, lifetime);
            _size = size;
            _z = z;
            Order = order;
            Age = 0f;
            AngleDegrees = angleDegrees;
            _renderer.sortingOrder = order % short.MaxValue;
            _transform.rotation = Quaternion.Euler(0f, 0f, angleDegrees);
            Apply();
        }

        /// <summary>Moves it on in time. Returns false once its life is over.</summary>
        /// <param name="deltaSeconds">The gameplay time that has passed.</param>
        public bool Advance(float deltaSeconds)
        {
            if (deltaSeconds > 0f)
            {
                Age += deltaSeconds;
                _position += _velocity * deltaSeconds;
                _velocity.y -= _gravity * deltaSeconds;
            }

            if (!IsAlive)
            {
                return false;
            }

            Apply();
            return true;
        }

        /// <inheritdoc />
        public void OnGet()
        {
            Age = _lifetime;
        }

        /// <inheritdoc />
        public void OnRelease()
        {
            Age = _lifetime;
        }

        private void Awake()
        {
            _transform = transform;
        }

        private void Apply()
        {
            float t = Mathf.Clamp01(Age / _lifetime);
            float swell = 1f - ((1f - t) * (1f - t));
            CurrentSize = _size * Mathf.Lerp(StartScale, EndScale, swell);
            _transform.position = new Vector3(_position.x, _position.y, _z);
            _transform.localScale = new Vector3(CurrentSize, CurrentSize, 1f);
            Color color = _renderer.color;
            color.a = (1f - t) * (1f - t);
            _renderer.color = color;
        }
    }
}
