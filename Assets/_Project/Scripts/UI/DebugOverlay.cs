using SliceRush.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SliceRush.UI
{
    /// <summary>
    /// A small frame-rate readout for testing on a phone: average frames a second, the slowest frame and the 1% low.
    /// A tap with three fingers shows or hides it (F3 does too, on a keyboard). While it is hidden it measures nothing
    /// and only looks for the tap.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DebugOverlay : MonoBehaviour
    {
        // The readout is rewritten this often, in seconds. Rewriting text every frame would only add garbage.
        private const float RefreshSeconds = 0.25f;

        [Tooltip("What is shown and hidden. It must be a child, so this component keeps running while it is hidden.")]
        [SerializeField] private GameObject _panel;

        [SerializeField] private TMP_Text _label;

        private readonly FpsCounter _fps = new FpsCounter();
        private readonly ThreeFingerTapDetector _tap = new ThreeFingerTapDetector();
        private float _sinceRefresh;

        /// <summary>True while the readout is on show.</summary>
        public bool IsVisible => _panel != null && _panel.activeSelf;

        /// <summary>The frame counter behind the readout.</summary>
        public FpsCounter Counter => _fps;

        /// <summary>Shows or hides the readout.</summary>
        public void Toggle()
        {
            SetVisible(!IsVisible);
        }

        /// <summary>Shows or hides the readout. Showing it starts the measuring afresh.</summary>
        /// <param name="visible">Whether to show it.</param>
        public void SetVisible(bool visible)
        {
            if (_panel == null)
            {
                return;
            }

            _fps.Clear();
            _sinceRefresh = RefreshSeconds;
            _panel.SetActive(visible);
        }

        private void Awake()
        {
            if (_panel != null)
            {
                _panel.SetActive(false);
            }
        }

        private void Update()
        {
            float now = FrameTime.UnscaledNow;
            if (WasTapped(now) || WasKeyPressed())
            {
                Toggle();
            }

            if (!IsVisible)
            {
                return;
            }

            float delta = FrameTime.UnscaledDelta;
            _fps.Record(delta);
            _sinceRefresh += delta;
            if (_sinceRefresh >= RefreshSeconds && _label != null)
            {
                _sinceRefresh = 0f;
                _label.SetText(
                    "{0:0} FPS   worst {1:0.0} ms   1% low {2:0}",
                    _fps.Fps, _fps.WorstFrameSeconds * 1000f, _fps.OnePercentLowFps);
            }
        }

        private bool WasTapped(float now)
        {
            Touchscreen screen = Touchscreen.current;
            if (screen == null)
            {
                return false;
            }

            bool tapped = false;
            var touches = screen.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                var touch = touches[i];
                int id = touch.touchId.ReadValue();
                if (touch.press.wasPressedThisFrame)
                {
                    _tap.TouchDown(id, touch.position.ReadValue(), now);
                }
                else if (touch.press.wasReleasedThisFrame)
                {
                    tapped |= _tap.TouchUp(id, now);
                }
                else if (touch.press.isPressed)
                {
                    _tap.TouchMove(id, touch.position.ReadValue());
                }
            }

            return tapped;
        }

        private static bool WasKeyPressed()
        {
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard.f3Key.wasPressedThisFrame;
        }
    }
}
