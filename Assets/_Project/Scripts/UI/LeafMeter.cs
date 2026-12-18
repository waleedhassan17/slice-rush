using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SliceRush.UI
{
    /// <summary>
    /// The Freshness meter as a leaf. A full leaf is green and upright; as Freshness drains the leaf empties from the
    /// top, leans over and turns dry brown, so it looks like it is wilting. When Freshness is low the whole meter
    /// swells and shrinks, and the number stays on it. The lean, the swelling and the number say the same thing as the
    /// colour, so the warning doesn't depend on seeing colour. <see cref="Gameplay.FreshnessPresenter"/> drives it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LeafMeter : MonoBehaviour
    {
        // The most the leaf leans, in degrees, when Freshness is empty.
        private const float DefaultMaxDroopDegrees = 35f;

        // The meter swells by this much of its size at the top of a pulse.
        private const float DefaultPulseSwell = 0.07f;

        [Tooltip("The whole meter. It swells while Freshness is low.")]
        [SerializeField] private RectTransform _root;

        [Tooltip("The leaf. It leans around its base as Freshness drains.")]
        [SerializeField] private RectTransform _leaf;

        [Tooltip("The part of the leaf that is filled. Must be a filled image, filling from the bottom.")]
        [SerializeField] private Image _fill;

        [Tooltip("The number shown on the meter.")]
        [SerializeField] private TMP_Text _label;

        [SerializeField] private Color _freshColor = new Color(0.45f, 0.82f, 0.28f, 1f);
        [SerializeField] private Color _wiltedColor = new Color(0.62f, 0.4f, 0.16f, 1f);
        [SerializeField] private float _maxDroopDegrees = DefaultMaxDroopDegrees;
        [SerializeField] private float _pulseSwell = DefaultPulseSwell;

        // The number as characters, three is enough for 0 to 100.
        private readonly char[] _digits = new char[DigitBuffer.Capacity];

        private int _number = -1;
        private bool _pulsing;

        /// <summary>How much of the leaf is filled, from 0 to 1, as drawn.</summary>
        public float FillFraction { get; private set; } = 1f;

        /// <summary>How far the leaf leans, in degrees. 0 when full.</summary>
        public float DroopDegrees => _leaf != null ? _leaf.localEulerAngles.z > 180f ? _leaf.localEulerAngles.z - 360f : _leaf.localEulerAngles.z : 0f;

        /// <summary>The size the meter has now, 1 at rest and larger at the top of a pulse.</summary>
        public float Scale => _root != null ? _root.localScale.x : 1f;

        /// <summary>The number on the meter.</summary>
        public int Number => _number;

        /// <summary>The colour the leaf has now.</summary>
        public Color LeafColor => _fill != null ? _fill.color : _freshColor;

        /// <summary>How far a leaf with this much Freshness leans: nothing when full, the most when empty.</summary>
        /// <param name="fraction">Freshness from 0 to 1.</param>
        /// <param name="maxDegrees">The lean of an empty leaf.</param>
        public static float DroopFor(float fraction, float maxDegrees)
        {
            return (1f - Mathf.Clamp01(fraction)) * maxDegrees;
        }

        /// <summary>Shows how fresh it is: fills the leaf, leans it, tints it and writes the number.</summary>
        /// <param name="fraction">Freshness from 0 to 1.</param>
        /// <param name="number">The number to write.</param>
        public void Show(float fraction, int number)
        {
            FillFraction = Mathf.Clamp01(fraction);
            if (_fill != null)
            {
                _fill.fillAmount = FillFraction;
                _fill.color = Color.Lerp(_wiltedColor, _freshColor, FillFraction);
            }

            if (_leaf != null)
            {
                // Leans to the left, away from the pause button.
                _leaf.localRotation = Quaternion.Euler(0f, 0f, DroopFor(FillFraction, _maxDroopDegrees));
            }

            if (number != _number)
            {
                _number = number;
                RenderNumber();
            }
        }

        /// <summary>Swells and shrinks the meter while it is low, and puts it back when it isn't. Called every frame.</summary>
        /// <param name="low">Whether Freshness is low.</param>
        /// <param name="hertz">How many pulses a second.</param>
        /// <param name="time">The time to take the wave from, in seconds.</param>
        public void Pulse(bool low, float hertz, float time)
        {
            if (_root == null)
            {
                return;
            }

            if (low)
            {
                _pulsing = true;
                float wave = 0.5f + (0.5f * Mathf.Sin(time * hertz * Mathf.PI * 2f));
                float scale = 1f + (_pulseSwell * wave);
                _root.localScale = new Vector3(scale, scale, 1f);
            }
            else if (_pulsing)
            {
                StopPulse();
            }
        }

        /// <summary>Puts the meter back to its size at once.</summary>
        public void StopPulse()
        {
            _pulsing = false;
            if (_root != null)
            {
                _root.localScale = Vector3.one;
            }
        }

        private void OnEnable()
        {
            // The number isn't written while the meter is hidden, so it is caught up when it comes back.
            RenderNumber();
        }

        // A hidden label isn't worth updating: TextMeshPro makes a little garbage on every change of text.
        private void RenderNumber()
        {
            if (_label == null || !_label.isActiveAndEnabled || _number < 0)
            {
                return;
            }

            int length = DigitBuffer.Write(_number, _digits);
            _label.SetCharArray(_digits, 0, length);
        }
    }
}
