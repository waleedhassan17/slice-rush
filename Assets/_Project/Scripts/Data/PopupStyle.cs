using SliceRush.Gameplay;
using TMPro;
using UnityEngine;

namespace SliceRush.Data
{
    /// <summary>
    /// How one kind of score popup looks and moves: its font, the two colours of its gradient, how big it is, how hard it
    /// pops in, how far it rises and how long it lasts. There is one for each kind of popup (points, Clean Cut, PERFECT
    /// EDGE, Slice Chain, streak), so each can be tuned alone.
    /// </summary>
    [CreateAssetMenu(fileName = "PopupStyle", menuName = "Slice Rush/Popup Style")]
    public sealed class PopupStyle : ScriptableObject
    {
        [Tooltip("The font. Leave empty to use TextMeshPro's default font.")]
        [SerializeField] private TMP_FontAsset _font;

        [Tooltip("The colour at the top of each letter.")]
        [SerializeField] private Color _topColor = Color.white;

        [Tooltip("The colour at the bottom of each letter.")]
        [SerializeField] private Color _bottomColor = new Color(1f, 0.9f, 0.5f, 1f);

        [Tooltip("The size of the text. In the world, 10 is about one unit tall.")]
        [SerializeField, Min(0.5f)] private float _fontSize = 5f;

        [Tooltip("How far past full size the popup swells as it pops in, as a fraction. 0.35 swells to 135%.")]
        [SerializeField, Min(0f)] private float _punchScale = 0.35f;

        [Tooltip("How long the pop-in takes, in seconds.")]
        [SerializeField, Min(0.02f)] private float _punchSeconds = 0.2f;

        [Tooltip("How far the popup rises over its life, in world units.")]
        [SerializeField, Min(0f)] private float _riseDistance = 0.8f;

        [Tooltip("How long the popup lasts, in seconds.")]
        [SerializeField, Min(0.1f)] private float _lifetime = 0.9f;

        [Tooltip("The last fraction of its life, when it shrinks away. 0.25 is the last quarter.")]
        [SerializeField, Range(0f, 0.9f)] private float _exitFraction = 0.25f;

        [Tooltip("Whether the text is bold.")]
        [SerializeField] private bool _bold = true;

        /// <summary>The font, or null for TextMeshPro's default.</summary>
        public TMP_FontAsset Font => _font;

        /// <summary>The colour at the top of each letter.</summary>
        public Color TopColor => _topColor;

        /// <summary>The colour at the bottom of each letter.</summary>
        public Color BottomColor => _bottomColor;

        /// <summary>The text's size.</summary>
        public float FontSize => _fontSize;

        /// <summary>How far past full size the popup swells, as a fraction.</summary>
        public float PunchScale => _punchScale;

        /// <summary>How long the pop-in takes.</summary>
        public float PunchSeconds => _punchSeconds;

        /// <summary>How far the popup rises, in world units.</summary>
        public float RiseDistance => _riseDistance;

        /// <summary>How long the popup lasts.</summary>
        public float Lifetime => _lifetime;

        /// <summary>The last fraction of the popup's life, when it shrinks away.</summary>
        public float ExitFraction => _exitFraction;

        /// <summary>Whether the text is bold.</summary>
        public bool Bold => _bold;

        /// <summary>How the popup moves, as plain numbers for the layout.</summary>
        public PopupSpec Spec => new PopupSpec(_lifetime, _riseDistance, _punchScale, _punchSeconds, _exitFraction);

        /// <summary>The two colours as a TextMeshPro gradient.</summary>
        public VertexGradient Gradient => new VertexGradient(_topColor, _topColor, _bottomColor, _bottomColor);

        private void OnValidate()
        {
            _punchSeconds = Mathf.Min(_punchSeconds, _lifetime);
        }
    }
}
