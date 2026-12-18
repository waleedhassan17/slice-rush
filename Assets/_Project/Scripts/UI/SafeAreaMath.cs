using UnityEngine;

namespace SliceRush.UI
{
    /// <summary>Works out where a screen's safe area is, for fitting UI inside notches and rounded corners. Pure.</summary>
    public static class SafeAreaMath
    {
        /// <summary>
        /// Turns a safe area in pixels into anchors from 0 to 1, for a RectTransform that stretches over its parent.
        /// A screen with no size, or a safe area with none, gives the whole screen.
        /// </summary>
        /// <param name="safeArea">The safe area in pixels, from <c>Screen.safeArea</c>.</param>
        /// <param name="screenWidth">The screen's width in pixels.</param>
        /// <param name="screenHeight">The screen's height in pixels.</param>
        /// <param name="anchorMin">The lower left anchor.</param>
        /// <param name="anchorMax">The upper right anchor.</param>
        public static void ToAnchors(Rect safeArea, float screenWidth, float screenHeight, out Vector2 anchorMin, out Vector2 anchorMax)
        {
            if (screenWidth <= 0f || screenHeight <= 0f || safeArea.width <= 0f || safeArea.height <= 0f)
            {
                anchorMin = Vector2.zero;
                anchorMax = Vector2.one;
                return;
            }

            anchorMin = new Vector2(Mathf.Clamp01(safeArea.xMin / screenWidth), Mathf.Clamp01(safeArea.yMin / screenHeight));
            anchorMax = new Vector2(Mathf.Clamp01(safeArea.xMax / screenWidth), Mathf.Clamp01(safeArea.yMax / screenHeight));
        }
    }
}
