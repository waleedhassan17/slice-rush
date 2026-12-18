using UnityEngine;
using UnityEngine.UI;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// The sepia wash over the whole screen when a run ends. It is a full-screen tinted image whose opacity goes up
    /// as the fade plays. This is a tint over the picture, not a true drain of colour: a colour grade can replace it
    /// later without changing anything that uses it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SepiaFade : MonoBehaviour
    {
        [Tooltip("The full-screen image. It should not block touches.")]
        [SerializeField] private Image _image;

        [Tooltip("The wash's colour. Its alpha is ignored: the fade sets it.")]
        [SerializeField] private Color _tint = new Color(0.45f, 0.3f, 0.16f, 1f);

        private float _amount;

        /// <summary>How far the fade is, from 0 (clear) to 1 (fully faded).</summary>
        public float Amount => _amount;

        /// <summary>The opacity the image has now.</summary>
        public float Alpha => _image != null ? _image.color.a : 0f;

        /// <summary>Sets the fade. Does nothing if it is already there.</summary>
        /// <param name="amount">0 for clear, 1 for fully faded.</param>
        /// <param name="maxAlpha">The opacity at 1.</param>
        public void SetAmount(float amount, float maxAlpha)
        {
            amount = Mathf.Clamp01(amount);
            if (_image == null || Mathf.Approximately(amount, _amount))
            {
                return;
            }

            _amount = amount;
            _image.color = new Color(_tint.r, _tint.g, _tint.b, amount * maxAlpha);
            _image.enabled = amount > 0f;
        }

        /// <summary>Clears the fade at once.</summary>
        public void Clear()
        {
            _amount = 0f;
            if (_image != null)
            {
                _image.color = new Color(_tint.r, _tint.g, _tint.b, 0f);
                _image.enabled = false;
            }
        }

        private void Awake()
        {
            Clear();
        }
    }
}
