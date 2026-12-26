using SliceRush.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SliceRush.UI
{
    /// <summary>
    /// The No-Drop Streak on the HUD: a small leaf that fills up as the next multiplier step comes closer, with the
    /// multiplier written on it ("x1.5"). It goes gold as the steps rise. A miss or a bomb drops a step and the leaf
    /// empties. It is hidden in a mode that has no streak. It polls the score's streak each frame and only touches the
    /// picture or the text when what they show has changed, so it costs nothing while play goes on.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StreakGauge : MonoBehaviour
    {
        // The fill moves only when it has changed by more than this, so a slow climb is not redrawn every frame.
        private const float FillStep = 1f / 128f;

        [SerializeField] private ScorePresenter _score;

        [Tooltip("The whole gauge. It is hidden in a mode that has no streak.")]
        [SerializeField] private GameObject _root;

        [Tooltip("The part of the leaf that fills. Must be a filled image, filling from the bottom.")]
        [SerializeField] private Image _fill;

        [Tooltip("The multiplier written next to the leaf.")]
        [SerializeField] private TMP_Text _label;

        [SerializeField] private Color _lowColor = new Color(0.55f, 0.8f, 0.3f, 1f);
        [SerializeField] private Color _highColor = new Color(1f, 0.78f, 0.2f, 1f);

        private float _drawnFill = -1f;
        private int _drawnStep = -1;
        private bool _drawnVisible;
        private bool _hasDrawn;

        /// <summary>How much of the leaf is filled, from 0 to 1, as drawn.</summary>
        public float FillFraction => _drawnFill < 0f ? 0f : _drawnFill;

        /// <summary>The multiplier step on show, 0 for the first.</summary>
        public int Step => _drawnStep;

        /// <summary>True when the gauge is on show.</summary>
        public bool Visible => _root != null && _root.activeSelf;

        /// <summary>What the gauge says, such as "x1.5".</summary>
        public string Label => _label != null ? _label.text : string.Empty;

        /// <summary>The colour of the filled leaf.</summary>
        public Color FillColor => _fill != null ? _fill.color : _lowColor;

        /// <summary>The label for a multiplier: "x1", "x1.5", "x2". The point is shown only when needed.</summary>
        /// <param name="multiplier">The multiplier.</param>
        public static string LabelFor(float multiplier)
        {
            return "x" + multiplier.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        }

        private void OnEnable()
        {
            _hasDrawn = false;
            Refresh();
        }

        private void Update()
        {
            Refresh();
        }

        private void Refresh()
        {
            StreakMultiplier streak = _score != null ? _score.Streak : null;
            bool visible = streak != null && streak.Enabled;
            if (!_hasDrawn || visible != _drawnVisible)
            {
                _drawnVisible = visible;
                if (_root != null && _root.activeSelf != visible)
                {
                    _root.SetActive(visible);
                }
            }

            if (!visible)
            {
                _hasDrawn = true;
                return;
            }

            if (!_hasDrawn || streak.Step != _drawnStep)
            {
                _drawnStep = streak.Step;
                if (_label != null)
                {
                    _label.text = LabelFor(streak.Value);
                }

                if (_fill != null)
                {
                    float tint = streak.MaxStep > 0 ? (float)streak.Step / streak.MaxStep : 0f;
                    _fill.color = Color.Lerp(_lowColor, _highColor, tint);
                }

                // The fill is redrawn with the new step, whatever it was before.
                _drawnFill = -1f;
            }

            float progress = streak.IsMaxed ? 1f : streak.Progress;
            if (Mathf.Abs(progress - _drawnFill) > FillStep || (_drawnFill < 0f))
            {
                _drawnFill = progress;
                if (_fill != null)
                {
                    _fill.fillAmount = progress;
                }
            }

            _hasDrawn = true;
        }
    }
}
