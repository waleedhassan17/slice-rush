using SliceRush.Core;
using SliceRush.Data;
using TMPro;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// One score popup: a word or a number in the world that pops in, rises and shrinks away. It is a TextMeshPro text in
    /// the world, pooled. <see cref="PopupSystem"/> moves every popup on in one loop, so it has no <c>Update</c> of its own.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Popup : MonoBehaviour, IPoolable
    {
        [SerializeField] private TextMeshPro _text;

        // Asking for the transform the first time makes a small object, so it is asked for once, when the pool makes the popup.
        private Transform _transform;
        private PopupStyle _style;
        private Vector2 _start;
        private Vector2 _size;
        private float _z;

        /// <summary>Counts up from 1 for each popup shown, so the oldest has the lowest number.</summary>
        public int Order { get; private set; }

        /// <summary>Seconds since it appeared.</summary>
        public float Age { get; private set; }

        /// <summary>The style it was shown with.</summary>
        public PopupStyle Style => _style;

        /// <summary>Where the middle of the popup started.</summary>
        public Vector2 StartPosition => _start;

        /// <summary>A guess at how big the popup is, in world units. See <see cref="PopupLayout.EstimateSize"/>.</summary>
        public Vector2 EstimatedSize => _size;

        /// <summary>How far above its start it is now.</summary>
        public float CurrentRise { get; private set; }

        /// <summary>The size it is drawn at now, 1 at rest.</summary>
        public float CurrentScale { get; private set; }

        /// <summary>True from <see cref="Show"/> until it has run its life.</summary>
        public bool IsAlive => _style != null && Age < _style.Lifetime;

        /// <summary>The text it is showing, for tests. Allocates.</summary>
        public string Text => _text != null ? _text.text : string.Empty;

        /// <summary>Where this popup is and will be, for the layout. Only meaningful while it is up.</summary>
        public PopupTrack Track => new PopupTrack(_start, _size, Age, _style.Spec);

        /// <summary>The text's renderer, whose bounds are where the words really are.</summary>
        public Renderer TextRenderer => _text != null ? _text.GetComponent<Renderer>() : null;

        /// <summary>Shows the popup at the start of its life.</summary>
        /// <param name="style">How it looks and moves.</param>
        /// <param name="text">The words.</param>
        /// <param name="center">Where the middle of the popup starts.</param>
        /// <param name="z">How far in front of the play area it is drawn.</param>
        /// <param name="order">Which popup this is, from <see cref="PopupSystem"/>.</param>
        public void Show(PopupStyle style, PopupText text, Vector2 center, float z, int order)
        {
            if (_style != style)
            {
                _style = style;
                if (style.Font != null)
                {
                    _text.font = style.Font;
                }

                _text.fontSize = style.FontSize;
                _text.fontStyle = style.Bold ? FontStyles.Bold : FontStyles.Normal;
                _text.enableVertexGradient = true;
                _text.colorGradient = style.Gradient;
            }

            _text.SetCharArray(text.Buffer, 0, text.Length);
            _size = PopupLayout.EstimateSize(text.Length, style.FontSize);
            _start = center;
            _z = z;
            Order = order;
            Age = 0f;
            Apply();
        }

        /// <summary>
        /// Moves it on in time. Returns false once its life is over.
        /// </summary>
        /// <param name="deltaSeconds">The time that has passed.</param>
        public bool Advance(float deltaSeconds)
        {
            Age += deltaSeconds;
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
            Age = 0f;
            _style = null;
        }

        /// <inheritdoc />
        public void OnRelease()
        {
            _style = null;
        }

        private void Awake()
        {
            _transform = transform;
        }

        private void Apply()
        {
            CurrentRise = PopupMotion.Rise(Age, _style.Lifetime, _style.RiseDistance);
            CurrentScale = PopupMotion.Scale(Age, _style.Lifetime, _style.PunchScale, _style.PunchSeconds, _style.ExitFraction);
            _transform.position = new Vector3(_start.x, _start.y + CurrentRise, _z);
            _transform.localScale = new Vector3(CurrentScale, CurrentScale, 1f);
        }
    }
}
