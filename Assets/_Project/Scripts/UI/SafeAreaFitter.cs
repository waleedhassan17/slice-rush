using UnityEngine;

namespace SliceRush.UI
{
    /// <summary>
    /// Keeps a panel inside the part of the screen that is safe to draw on, away from a notch, rounded corners and the
    /// gesture bar. It looks at the safe area every frame but only changes the anchors when it has changed, so it makes
    /// no garbage.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [DisallowMultipleComponent]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rect;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreen;

        /// <summary>Fits the panel to the safe area now.</summary>
        public void Fit()
        {
            if (_rect == null)
            {
                _rect = (RectTransform)transform;
            }

            Rect safe = Screen.safeArea;
            var screen = new Vector2Int(Screen.width, Screen.height);
            if (safe == _lastSafeArea && screen == _lastScreen)
            {
                return;
            }

            _lastSafeArea = safe;
            _lastScreen = screen;
            SafeAreaMath.ToAnchors(safe, screen.x, screen.y, out Vector2 min, out Vector2 max);
            _rect.anchorMin = min;
            _rect.anchorMax = max;
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
        }

        private void OnEnable()
        {
            _lastScreen = Vector2Int.zero;
            Fit();
        }

        private void Update()
        {
            Fit();
        }
    }
}
